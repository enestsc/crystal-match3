$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$runtime = Join-Path $projectRoot 'Assets\Match3\Runtime'
Add-Type -Path @(
    (Join-Path $runtime 'Core\BoardRules.cs'),
    (Join-Path $runtime 'Core\Match3Game.cs'),
    (Join-Path $runtime 'Core\Campaign.cs'),
    (Join-Path $runtime 'Presentation\GemArt.cs')
)
$gems = @()
for ($kind = 0; $kind -lt 5; $kind++) {
    $gems += [Convert]::ToBase64String([Match3Workshop.Presentation.GemArt]::Render($kind, 96))
}
$game = [Match3Workshop.Core.Match3Game]::new(42, [Match3Workshop.Core.Campaign]::Level(0), $null)
for ($turn = 0; $turn -lt 3 -and $game.Status -eq 'Playing'; $turn++) {
    $from = [Match3Workshop.Core.Cell]::new(0, 0)
    $to = [Match3Workshop.Core.Cell]::new(0, 0)
    if (-not [Match3Workshop.Core.BoardRules]::TryFindLegalMove($game.Snapshot(), [ref]$from, [ref]$to)) { throw 'Preview board has no move.' }
    $null = $game.TryMove($from, $to)
}
$board = $game.Snapshot()
$tiles = @()
for ($y = 7; $y -ge 0; $y--) { for ($x = 0; $x -lt 8; $x++) { $tiles += [int]$board[$x, $y] } }
@{ gems = $gems; tiles = $tiles; collected = $game.Collected; score = $game.Score; moves = $game.MovesLeft; target = $game.Level.TargetCount } | ConvertTo-Json -Compress | python (Join-Path $PSScriptRoot 'Render-Preview.py')
if ($LASTEXITCODE -ne 0) { throw 'Artwork preview export failed.' }
