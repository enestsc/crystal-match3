# Native gameplay captures

Captured on 2026-12-02 from a Windows x64 development player built with Unity 6000.3.29f1. Each PNG is direct `ScreenCapture.CaptureScreenshot` output at 1100×920. No reconstruction, cropping, overlay editing, or removal of the development watermark was applied.

The job begins campaign level 1 at seed 42. It captures the initial board, opens pause during the first resolution and verifies that progress stops, then settles three legal view-submitted moves and captures the resulting striped crystal. The numerical result is in `capture-report.txt`.

See the root README for build and launch commands. Captures use development-only reflection to submit selections. They demonstrate native rendering and scripted runtime resolution, not manual input coverage or audio listening.
