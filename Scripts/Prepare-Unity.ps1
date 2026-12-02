param([string]$EditorPath)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (-not $EditorPath) {
    $editorRoot = Join-Path $env:ProgramFiles 'Unity\Hub\Editor'
    $candidates = @()
    if (Test-Path -LiteralPath $editorRoot) {
        $candidates = @(Get-ChildItem -LiteralPath $editorRoot -Directory |
            ForEach-Object { Join-Path $_.FullName 'Editor\Unity.exe' } |
            Where-Object { Test-Path -LiteralPath $_ } |
            Where-Object { (Get-Item -LiteralPath $_).VersionInfo.ProductVersion -match '6000\.\d+\.\d+[abfp]\d+' })
    }
    if ($candidates.Count -ne 1) {
        throw "Found $($candidates.Count) Unity 6 editors. Specify one explicitly: .\Scripts\Prepare-Unity.ps1 -EditorPath 'C:\Program Files\Unity\Hub\Editor\<installed-version>\Editor\Unity.exe'"
    }
    $EditorPath = $candidates[0]
}
$editor = Get-Item -LiteralPath $EditorPath
if ($editor.Name -ne 'Unity.exe') { throw 'EditorPath must point to Unity.exe.' }
$productVersion = $editor.VersionInfo.ProductVersion
if ($productVersion -notmatch '(6000\.\d+\.\d+[abfp]\d+)') {
    throw "Could not verify a Unity 6 editor version from: $productVersion"
}
$verifiedVersion = $Matches[1]
$editorFolder = Split-Path -Parent $editor.FullName
$dependencies = [ordered]@{}
foreach ($moduleName in @('com.unity.modules.imgui', 'com.unity.modules.audio', 'com.unity.modules.screencapture')) {
    $descriptorPath = Join-Path $editorFolder "Data\Resources\PackageManager\BuiltInPackages\$moduleName\package.json"
    if (-not (Test-Path -LiteralPath $descriptorPath)) { throw "Cannot find installed module descriptor: $descriptorPath" }
    $module = Get-Content -LiteralPath $descriptorPath -Raw | ConvertFrom-Json
    if ($module.name -ne $moduleName -or -not $module.version) { throw "Invalid installed module descriptor: $moduleName" }
    $dependencies[$moduleName] = $module.version
}
$projectSettings = Join-Path $projectRoot 'ProjectSettings'
$packages = Join-Path $projectRoot 'Packages'
$versionPath = Join-Path $projectSettings 'ProjectVersion.txt'
$manifestPath = Join-Path $packages 'manifest.json'
if ((Test-Path -LiteralPath $versionPath) -or (Test-Path -LiteralPath $manifestPath)) {
    throw 'Project configuration already exists. Open it in Unity Hub; this script does not overwrite editor or package choices.'
}
# Resolve all values before writing. No guessed editor or package versions.
New-Item -ItemType Directory -Path $projectSettings, $packages -Force | Out-Null
Set-Content -LiteralPath $versionPath -Value "m_EditorVersion: $verifiedVersion" -Encoding utf8
@{ dependencies = $dependencies } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $manifestPath -Encoding utf8
Write-Output "Prepared $projectRoot for installed Unity $verifiedVersion. Verified bundled modules: IMGUI, audio, and screen capture."
Write-Output 'Unity Hub > Projects > Add > Add project from disk > select this folder.'
Write-Output 'Then Tools > Match3 Workshop > Open Playable Scene, and press Play.'
