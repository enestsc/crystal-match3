$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$corePath = Join-Path $projectRoot 'Assets\Match3\Runtime\Core'
$testPath = Join-Path $projectRoot 'Assets\Match3\Tests\Editor\CoreRuleTests.cs'
$sources = @(
    (Join-Path $corePath 'BoardRules.cs'),
    (Join-Path $corePath 'Match3Game.cs'),
    (Join-Path $corePath 'Campaign.cs'),
    (Join-Path $projectRoot 'Assets\Match3\Runtime\Presentation\BoardAnimation.cs'),
    (Join-Path $projectRoot 'Assets\Match3\Runtime\Presentation\GemArt.cs'),
    $testPath
)
# Start a fresh PowerShell process per run: Add-Type types stay loaded in a session.
Add-Type -Path $sources
$results = [Match3Workshop.Tests.CoreRuleTests]::RunAll()
$results | ForEach-Object { Write-Output $_ }
Write-Output "Passed $($results.Count) core rule checks. Unity compilation and Play Mode are separate checks."
