# Validation record

Date: 2026-12-02 (Europe/Istanbul).

## Environment

Windows desktop; Unity **6000.3.29f1 (96d2fe17529c)**. Project version metadata and the module lock file are committed. Built-in IMGUI, audio, and screen-capture modules are `1.0.0`, verified from the installed editor; image conversion is transitive. PowerShell 7.6.9 compiles the independent rules via `Add-Type`. Python/Pillow are optional artwork tooling.

## Passed checks

- `pwsh -NoProfile -File ./Scripts/Test-Core.ps1`: **31 checks passed**, exit code 0.
- The same 31 checks passed inside Unity during `PortfolioCapture.BuildCapturePlayer`.
- Unity compiled and built a Windows x64 development player, then exited with code 0. Generated executables remain ignored under `Builds/`; no binary is distributed in Git.
- A native player run exercised startup, three legal moves submitted through the view's selection methods, one move charged per accepted swap, stable settlement, and pause freezing active resolution. It generated the compact [`capture-report.txt`](Screenshots/capture-report.txt) and exited with code 0.
- Three **unaltered 1100×920 PNGs** were captured through Unity's `ScreenCapture` API and opened for visual review: initial board, pause/help during resolution, and the board after three moves. The final state is 19 moves, 3/18 collected, 1,740 points, with a striped special. The development-build watermark is retained.

The rule harness covers matching, unique intersections, gravity/refill, rollback, bounds/adjacency, budgets, objectives, final-move win priority, terminal input, snapshot isolation, seeded replay, cascades, free deadlock refresh, hints, row/column specials, deduplicated chained blasts, scoring, win bonus, stars, and animation destination identity. Stress coverage includes 100 starting seeds, 600 ordinary game moves, 400 small-board animation moves, and 90 campaign games.

The build/capture job used a copy of `Assets`, `Packages`, and `ProjectSettings` under ignored `.portfolio-project/` to preserve the open editing session. Runtime sources were identical. The capture copy enabled background execution; the runner also explicitly enables it. Development-only reflection submits the view selections. This does not constitute OS pointer/keyboard testing.

## Remaining manual checks and limits

- Full campaign interaction, drag/keyboard input at different sizes, hover/pressed states, and human difficulty assessment.
- Audio listening, volume comfort, device variations, and preference/record persistence across independent sessions.
- Complete reduced-motion interaction, every win/loss UI path, release builds, and other operating systems.
- The optional editor-menu capture path did not finish while its Game view was not rendering in the background. The verified screenshots came from the standalone development player instead; no editor-menu capture success is claimed.

The native captures are in `Docs/Screenshots/`. `Docs/Preview/ArtPreview.png` remains a historical separately rendered reference and is not used as the gameplay image in the README. This prototype is not claimed release-ready. Diagnostic Unity logs are ignored because they can contain machine/account details; this record and the compact smoke report document the reproducible results.
