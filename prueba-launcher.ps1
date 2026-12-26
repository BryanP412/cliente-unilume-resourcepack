$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$dir=Join-Path $env:TEMP ([guid]::NewGuid())
[void][IO.Directory]::CreateDirectory("$dir\new")
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
@"
using System;
using System.IO;
using System.Reflection;
[assembly: AssemblyVersion("0.2.0.0")]
class Next {
    static void Main() { File.WriteAllText("started.txt","ok"); }
}
"@ | Set-Content "$dir\Next.cs"
& $csc /nologo /out:"$dir\new\unilume-resourcepack.exe" "$dir\Next.cs"
if ($LASTEXITCODE) {throw 'fixture'}
@"
using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Reflection;

class Test {
    static void Main() {
        if (Launcher.Parse("v0.1") != Launcher.Current || Launcher.Parse("0.10.0") <= Launcher.Parse("0.9.0"))
            throw new Exception("version");
        string current = Assembly.GetExecutingAssembly().Location;
        string old = Pack.Hash(current);
        string file = @"new\unilume-resourcepack.exe";
        var update = new Launcher { tag_name = "v0.2.0" };
        var asset = new Pack.Asset { name = "unilume-resourcepack.exe", digest = "sha256:bad" };
        try {
            update.Prepare(asset,file,"ready.exe");
            throw new Exception("accepted invalid digest");
        } catch (InvalidDataException) {}
        ZipFile.CreateFromDirectory("new","new.zip");
        asset.digest = "sha256:" + Pack.Hash(file);
        update.Prepare(asset,file,"ready.exe");
        try {
            Launcher.Replace(current,"ready.exe",path => {throw new InvalidOperationException();});
            throw new Exception("expected restart failure");
        } catch (InvalidOperationException) {}
        if (Pack.Hash(current) != old) throw new Exception("rollback");
        asset.name = "unilume-resourcepack.zip";
        asset.digest = "sha256:" + Pack.Hash("new.zip");
        update.Prepare(asset,"new.zip","verified.exe");
        Launcher.Replace(current,"verified.exe",path => {
            using (var child = Process.Start(new ProcessStartInfo(path) {UseShellExecute=false})) {
                if (!child.WaitForExit(5000) || child.ExitCode != 0 || !File.Exists("started.txt"))
                    throw new Exception("restart");
            }
        });
        if (Pack.Hash(current + ".previous") != old) throw new Exception("backup");
        Console.WriteLine("OK: version, digest, EXE, rollback, ZIP, restart, backup");
    }
}
"@ | Set-Content "$dir\Test.cs"
& $csc /nologo /out:"$dir\unilume-resourcepack.exe" /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll Pack.cs Launcher.cs "$dir\Test.cs"
if ($LASTEXITCODE) {throw 'test build'}
Push-Location $dir
try {
    & .\unilume-resourcepack.exe
    if ($LASTEXITCODE) { throw 'test' }
} finally { Pop-Location }
