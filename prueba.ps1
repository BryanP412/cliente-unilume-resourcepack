$ErrorActionPreference='Stop'
$dir=Join-Path $env:TEMP ([guid]::NewGuid())
$packs="$dir\.minecraft\resourcepacks"
[void][IO.Directory]::CreateDirectory($packs)
[void][Reflection.Assembly]::LoadFile("$pwd\unilume-resourcepack.exe")
[Pack].GetField('Cache','Static,NonPublic').SetValue($null,"$dir\cache")
$r=[Pack]::Latest()
[IO.File]::WriteAllText("$packs\Unilume.zip","old")
[IO.File]::WriteAllText("$packs\otro.zip","preservar")
if ([Pack]::Version($packs) -ne '') { throw 'Version desconocida' }
$r.Install($packs)
if ([Pack]::Version($packs) -ne $r.tag_name) { throw 'Version incorrecta' }
if ([IO.File]::ReadAllText("$packs\otro.zip") -ne 'preservar') { throw 'Otro ZIP modificado' }
$zip=[IO.Compression.ZipFile]::OpenRead("$packs\Unilume.zip")
try {
 if (!$zip.GetEntry('pack.mcmeta')) { throw 'Metadatos ausentes' }
 "OK - $($r.tag_name) - $($zip.Entries.Count) entradas en $packs"
} finally { $zip.Dispose() }
