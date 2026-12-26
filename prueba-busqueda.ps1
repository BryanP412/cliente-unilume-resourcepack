$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFile("$pwd\unilume-resourcepack.exe")
$root=Join-Path $env:TEMP ([guid]::NewGuid())
foreach ($folder in '.alternativo\resourcepacks','.minecraft','.otro','normal\resourcepacks','normal\.oculto\resourcepacks','.otro\.anidado\resourcepacks') {
    [void][IO.Directory]::CreateDirectory((Join-Path $root $folder))
}
$results=@([Pack]::Search($root))
if ($results.Count -ne 3 -or $results[0] -ne "$root\.minecraft\resourcepacks" -or
    $results -notcontains "$root\.alternativo\resourcepacks" -or $results -notcontains "$root\.otro\resourcepacks") { throw 'Filtro incorrecto' }
if ([Pack]::IsGame("$root\.otro\resourcepacks") -or ![Pack]::IsGame("$root\.alternativo\resourcepacks")) { throw 'Prioridad incorrecta' }
$elapsed=Measure-Command {foreach ($path in [Pack]::Search($env:APPDATA)) { [void][Pack]::IsGame($path) }}
$elapsed.TotalMilliseconds
[Pack]::Search($env:APPDATA)
