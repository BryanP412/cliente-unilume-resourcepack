$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:winexe /out:unilume-resourcepack.exe /win32icon:coop.ico /resource:coop.png /resource:coop2.png /resource:Panel.xaml /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Web.Extensions.dll /r:System.Xaml.dll /r:"$fx\WPF\PresentationCore.dll" /r:"$fx\WPF\PresentationFramework.dll" /r:"$fx\WPF\WindowsBase.dll" Pack.cs Panel.cs Launcher.cs
if ($LASTEXITCODE) { throw 'Error de compilacion' }
Compress-Archive -LiteralPath unilume-resourcepack.exe -DestinationPath unilume-resourcepack.zip -CompressionLevel Optimal -Force
