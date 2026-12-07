# UE-52, primera fase: controles estaticos del repositorio, sin Unity ni licencia. Corre en PowerShell 5.1 y 7 (tambien en Linux).
# Uso: powershell -ExecutionPolicy Bypass -File tools\windows\check_project.ps1 [-Base origin/main]
# -Base agrega el control de espacios y marcas de conflicto de lo que cambia respecto de esa referencia.
# Codigo de salida: 0 = PASS; 1 = algun control fallo (el mensaje dice cual).
[CmdletBinding()]
param([string]$Base = '')

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$project = Join-Path $repo 'UnityProject'

$versionFile = Get-Content (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -Raw
$editor = [regex]::Match($versionFile, '(?m)^m_EditorVersion: (\d+\.\d+\.\d+f\d+)\s*$').Groups[1].Value
if (!$editor -or $versionFile -notmatch "(?m)^m_EditorVersionWithRevision: $([regex]::Escape($editor)) \([a-f0-9]+\)\s*$") {
    throw 'ProjectVersion.txt debe fijar la misma versión en ambas entradas y declarar una revisión.'
}

$gameVersion = Get-Content (Join-Path $project 'Assets/Game/Scripts/Core/GameVersion.cs') -Raw
$number = [regex]::Match($gameVersion, 'const string Number = "(\d+\.\d+\.\d+)";').Groups[1].Value
$protocol = [regex]::Match($gameVersion, 'const ushort Protocol = ([1-9]\d*);').Groups[1].Value
if (!$number -or !$protocol -or [long]$protocol -gt [uint16]::MaxValue) {
    throw 'GameVersion.cs debe fijar una versión y un protocolo válidos.'
}

$manifest = (Get-Content (Join-Path $project 'Packages/manifest.json') -Raw | ConvertFrom-Json).dependencies
$locked = (Get-Content (Join-Path $project 'Packages/packages-lock.json') -Raw | ConvertFrom-Json).dependencies
if (!$manifest -or !$locked) { throw 'Faltan las dependencias del proyecto o el lock de Unity.' }
foreach ($dep in $manifest.PSObject.Properties) {
    $lock = $locked.PSObject.Properties[$dep.Name]
    if (!$lock -or $lock.Value.depth -ne 0 -or $lock.Value.version -ne $dep.Value) {
        throw "Dependencia directa fuera de sincronía: $($dep.Name)"
    }
}

$buildSettings = Get-Content (Join-Path $project 'ProjectSettings/EditorBuildSettings.asset') -Raw
$enabledScenes = [regex]::Matches($buildSettings, '(?m)^\s*- enabled: 1\r?\n\s+path: ([^\r\n]+)') |
    ForEach-Object { $_.Groups[1].Value.Trim() }
foreach ($required in @('Assets/Game/Scenes/Frontend.unity', 'Assets/Game/Scenes/Bar_LastRound.unity')) {
    if ($required -notin $enabledScenes) { throw "Escena obligatoria deshabilitada o ausente: $required" }
}
foreach ($scene in $enabledScenes) {
    $file = Join-Path $project $scene
    if (!(Test-Path -LiteralPath $file -PathType Leaf) -or !(Test-Path -LiteralPath "$file.meta" -PathType Leaf)) {
        throw "Escena habilitada sin archivo o meta: $scene"
    }
}

# Cada archivo y carpeta versionado de Assets lleva su .meta, ningun .meta queda huerfano y ningun GUID se repite.
# Unity ignora lo que empieza con punto o termina en ~.
$tracked = @(git -C $repo -c core.quotepath=off ls-files -- UnityProject/Assets)
if ($LASTEXITCODE -ne 0 -or !$tracked.Count) { throw 'No se pudo listar UnityProject/Assets.' }
$metas = New-Object 'System.Collections.Generic.HashSet[string]'
$items = New-Object 'System.Collections.Generic.HashSet[string]'
foreach ($f in $tracked) {
    if ($f -match '/\.|~(/|$)') { continue }
    if ($f.EndsWith('.meta')) { [void]$metas.Add($f.Substring(0, $f.Length - 5)) } else { [void]$items.Add($f) }
    $dir = $f.Substring(0, $f.LastIndexOf('/'))
    while ($dir -ne 'UnityProject/Assets') { [void]$items.Add($dir); $dir = $dir.Substring(0, $dir.LastIndexOf('/')) }
}
$missing = @($items | Where-Object { !$metas.Contains($_) })
if ($missing.Count) { throw "Sin .meta versionado ($($missing.Count)): $(($missing | Select-Object -First 5) -join ', ')" }
# El .meta de una carpeta vacia solo avisa: git no guarda carpetas vacias y Unity las recrea al compilar (Assets/Resources).
$orphans = @()
foreach ($m in $metas) {
    if ($items.Contains($m)) { continue }
    if ([IO.File]::ReadAllText((Join-Path $repo "$m.meta")) -match '(?m)^folderAsset: yes') { "AVISO carpeta vacia con .meta: $m" } else { $orphans += $m }
}
if ($orphans.Count) { throw ".meta sin su archivo versionado ($($orphans.Count)): $(($orphans | Select-Object -First 5) -join ', ')" }
$guids = @{}
foreach ($m in $metas) {
    $file = Join-Path $repo "$m.meta"
    $guid = [regex]::Match([IO.File]::ReadAllText($file), '(?m)^guid: ([0-9a-f]{32})\s*$').Groups[1].Value
    if (!$guid) { throw "Meta sin GUID: $m.meta" }
    if ($guids.ContainsKey($guid)) { throw "GUID repetido: $m.meta y $($guids[$guid]).meta" }
    $guids[$guid] = $m
}

# Unity escribe espacios al final de linea en sus archivos serializados, y preproduction conserva sus bytes originales.
if ($Base) {
    $generated = @('meta', 'unity', 'prefab', 'asset', 'mat', 'anim', 'controller', 'physicMaterial') | ForEach-Object { ":(exclude)*.$_" }
    $bad = @(git -C $repo diff --check "$Base...HEAD" -- . ':(exclude)preproduction' $generated)
    if ($LASTEXITCODE -ne 0) { throw "Espacios o marcas de conflicto en el cambio:`n$(($bad | Select-Object -First 10) -join "`n")" }
}

$sha = git -C $repo rev-parse HEAD
if ($LASTEXITCODE -ne 0) { throw 'No se pudo identificar el commit.' }
"PASS archivo y configuración | SHA=$sha | Unity=$editor | juego=$number | protocolo=$protocol | metas=$($metas.Count)"
