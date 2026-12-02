# Crystal Match-3 · Prizma Bahçesi

A desktop match-3 prototype built with **Unity 6.3 LTS and C#**. Three short levels combine collection objectives, cascading matches, and chain-reacting line crystals in an original moonlit greenhouse setting. The in-game interface is Turkish; this repository's technical documentation is English.

![Actual Unity gameplay](Docs/Screenshots/02-special-crystal.png)

## Gameplay

- An 8×8 board with five gem colors and distinct silhouettes.
- Adjacent swaps by click, directional mouse drag, or keyboard. Ordinary swaps without a match roll back without consuming a move.
- Horizontal/vertical matches, gravity, refill, and cascades; a whole cascade costs one move.
- Matches of four or more leave a striped crystal. Swap it with any neighbour to clear its row or column. Blasts can trigger other striped crystals.
- Three progressively unlocked collection levels: **18 emeralds / 22 moves**, **24 amber gems / 22 moves**, and **30 blue gems / 24 moves**.
- Free hints and free board regeneration when no legal move remains.
- Cascade scoring, unused-move bonuses, and up to three stars per level. Completed-game records, unlocks, and preferences are stored locally; unfinished boards are not saved.
- Synthesized musical feedback, pause/help, and reduced-motion mode.

Points are `cleared gems × 60 × cascade depth`, with the multiplier capped at ×5. A win adds 100 points per unused move. Stars reward winning, leaving at least three moves, and reaching `target count × 200` points. The objective is checked before the move budget, so the last move can still win.

## Screenshots

These PNGs come directly from Unity's **ScreenCapture API in a Windows development player**, not from the separate Python layout renderer. The reproducible capture session starts level 1 at seed 42 and plays three legal moves through the view's selection methods. The original development-build watermark is retained.

| Starting board | Pause and preferences |
| --- | --- |
| ![Starting board in Unity](Docs/Screenshots/01-gameplay.png) | ![Pause panel in Unity](Docs/Screenshots/03-pause-settings.png) |

## Run the project

1. Install **Unity Editor 6000.3.29f1 (Unity 6.3 LTS)** through Unity Hub.
2. Clone this repository:

   ```sh
   git clone https://github.com/enestsc/crystal-match3.git
   ```

3. In Unity Hub, select **Projects → Add → Add project from disk** and choose the cloned folder.
4. Wait for package resolution and compilation. Open **Tools → Match3 Workshop → Open Playable Scene**.
5. Press **Play** and select the **Game** tab. Hover the Game view and use **Shift + Space** to maximize it if desired.

The scene is included at `Assets/Match3/Scenes/Match3.unity`. Editor tooling can recreate it if missing. No Inspector wiring, paid assets, Python installation, or external gameplay package is needed to play. The committed manifest and lock file contain the built-in IMGUI, audio, screen-capture, and transitive image-conversion modules. `Prepare-Unity.ps1` is a bootstrap tool for an unconfigured folder; do not run it on this already configured clone.

## Controls

| Action | Input |
| --- | --- |
| Select / swap | Click one gem, then an adjacent gem |
| Directional swap | Drag a gem left, right, up, or down |
| Keyboard focus | Arrow keys |
| Select focused gem | Enter or Space |
| Free hint | H or **İpucu** |
| Pause / settings | Esc or **Mola / Ayar** |
| Restart current level | **Yeniden** |
| Next unlocked level | **Sonraki bahçeye geç** after winning |

## Technical design

| Layer | Responsibility |
| --- | --- |
| `Runtime/Core` | Unity-independent board rules, move resolution, scoring, objectives, and level definitions |
| `Runtime/Presentation` | Procedural gem pixels and snapshot-to-motion mapping; also independent of Unity |
| `Runtime/Unity` | IMGUI rendering, input, animation playback, local preferences, and audio |
| `Editor` | Scene setup and reproducible Play Mode capture tooling |
| `Tests/Editor` | Dependency-free rule and animation-data checks, callable inside Unity or PowerShell |

The model resolves a move synchronously and returns copied board snapshots for swap, rollback, clear, drop, refill, and refresh stages. The view animates those snapshots with a coroutine and blocks further board input until settlement. Special blasts use a queue and a deduplicated cell set so intersecting lines do not collect the same gem twice. A seeded RNG makes a move sequence reproducible within the same runtime; identical randomness across .NET implementations is not promised.

IMGUI is a deliberate prototype tradeoff: it removes prefab, UI-package, and scene-reference setup, while keeping the model reusable for a future dedicated board renderer. The game uses neither a backend nor multiplayer services. Gem textures are generated in C#; the shipped greenhouse PNG has a reproducible procedural generator. Audio cues are synthesized at startup. No third-party art or font files are bundled.

Development used AI-assisted implementation and iteration from user feedback. [Architecture](Docs/ARCHITECTURE.md) and [art direction / design references](Docs/DESIGN_SYSTEM.md) explain the decisions and limitations.

## Validation

Run the engine-independent checks in a fresh PowerShell 7 process:

```powershell
pwsh -NoProfile -File ./Scripts/Test-Core.ps1
```

Inside Unity, use **Tools → Match3 Workshop → Run Core Rule Checks**. The 31 checks cover matching, unique intersections, gravity/refill, rollback, final-move win priority, deadlock refresh, hints, specials, scoring, deterministic replay, and animation destination identity. Stress checks include 100 starting seeds, 600 ordinary game moves, 400 small-board animation moves, and 90 campaign games.

The development-only capture runner exercises actual runtime startup, three legal moves, stable settlement, and pausing active resolution. It submits view selections via reflection; it does not constitute OS mouse/keyboard testing. Its compact report is included beside the PNGs in `Docs/Screenshots/capture-report.txt`.

To reproduce the verified Windows capture path, run the installed Unity executable with these arguments while the project is closed in the editor:

```text
-batchmode -quit -projectPath <absolute-clone-path> -executeMethod Match3Workshop.Editor.PortfolioCapture.BuildCapturePlayer -logFile <absolute-log-path>
```

Then launch `Builds/Portfolio/CrystalMatch3.exe --portfolio-output <absolute-screenshot-folder>`. This creates the screenshots, writes the smoke report, and exits. A Windows development-player build and all 31 rule checks passed using Unity 6000.3.29f1. The runner is excluded from release builds. An optional **Tools → Match3 Workshop → Capture Portfolio Screenshots** editor menu uses the same runner in Play Mode; it requires a saved scene and an actively rendering Game view and was not the successful capture path used here.

See [validation evidence and remaining checks](Docs/VALIDATION.md) and the [manual play checklist](Docs/MANUAL_TESTS.md). This is a source portfolio prototype, not a release-tested game. Full campaign playtesting, audio listening, cross-platform verification, and release-build testing remain separate work. The generated development executable is not committed to the repository.

## Optional artwork tooling

Python with Pillow is only needed to regenerate artwork or the historical layout reference:

```powershell
python ./Scripts/Build-Garden-Art.py
pwsh -NoProfile -File ./Scripts/Export-Preview.ps1
```

`Docs/Preview/ArtPreview.png` is a separately rendered reference, not an engine screenshot. It is intentionally not used as the gameplay image above. [Turkish setup notes](Docs/KURULUM_TR.md) are also available.
