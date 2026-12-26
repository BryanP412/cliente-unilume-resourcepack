$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFile("$pwd\unilume-resourcepack.exe")
$root=Join-Path $env:TEMP ([guid]::NewGuid())
$expected=@('.minecraft\resourcepacks','.tlauncher\legacy\Minecraft\game\resourcepacks','.otro\instancia\resourcepack')
foreach ($folder in ($expected + @('.vacia','normal\resourcepacks','normal\.oculto\resourcepacks','.minecraft\resourcepacks\pack\resourcepacks'))) {
    [void][IO.Directory]::CreateDirectory((Join-Path $root $folder))
}
$results=@([Pack]::Search($root))
if ($results.Count -ne $expected.Count -or $results[0] -ne "$root\.minecraft\resourcepacks") { throw 'Filtro o prioridad incorrectos' }
foreach ($folder in $expected) {
    if ($results -notcontains (Join-Path $root $folder)) { throw "Falta $folder" }
}
$elapsed=Measure-Command { $found=@([Pack]::Search($env:APPDATA)) }
$elapsed.TotalMilliseconds
$found
