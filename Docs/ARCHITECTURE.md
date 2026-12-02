# Architecture

The rule model knows nothing about Unity. It uses C# arrays, enums, lists, and `System.Random`. The Unity view reads snapshots and submits coordinates; it does not detect matches or decide whether a move is valid.

## Move flow

1. Reject input if the game is finished or the coordinates are invalid/non-adjacent.
2. Swap the tiles. A swapped special activates even without a color match. If neither a match nor a swapped special exists, snapshot the tentative swap, undo it, and snapshot the rollback. No move is spent.
3. For a valid swap, spend one move and snapshot the swapped board.
4. Expand matched specials through a queue. Their beams can reach further specials; affected cells are deduplicated. When no special activated, each four-or-longer run preserves one striped gem, preferably at the moved destination. Horizontal runs create row specials; vertical runs create column specials. Collect cleared target gems once, score cleared cells, collapse columns, and refill holes. Snapshot each stage.
5. Repeat step 4 until stable. The entire cascade still costs one move.
6. Check the objective before checking the move budget, so the last move can win.
7. If still playing and stuck, regenerate a stable playable board without changing progress or moves.

`TryMove` resolves the entire move synchronously. The view then uses a coroutine to animate between snapshot copies and blocks further board input until playback ends. `BoardAnimation` maps each stage to gem source/destination coordinates without mutating the model. Gravity mapping preserves gem order even when multiple survivors share the same color. Refill gems begin above the clipped board area. Restart stops playback and creates a new game. This keeps model state deterministic for a given seed and move sequence within the same runtime; matching random sequences across different .NET/Unity runtime implementations is not promised.

`BoardFrame.Tiles` is a copy, so modifying a frame cannot mutate the model or another frame. Coordinates use `(0, 0)` at the bottom left; the view reverses the vertical axis for GUI coordinates. `Empty` is a transient tile state used only while resolving.

## Unity concepts for an OOP programmer

- `Match3Game` is a regular object, comparable to a Java domain/service class. It can be constructed and tested without an engine.
- `MonoBehaviour` is a Unity component attached to a `GameObject`. Unity calls `Awake` when it starts and `OnGUI` for drawing/input events. `Match3View` is that adapter.
- A scene stores GameObjects and their components. The editor setup generates the first scene rather than requiring manual Inspector wiring.
- A coroutine spreads the display sequence over multiple frames. It does not make the rules multithreaded.
- Files inside an `Editor` directory compile only for editor use. Scene setup and checks do not ship in the player.

## Deliberate milestone choices

- IMGUI keeps the first prototype independent of scene references, fonts, art assets, and input packages. It supports mouse clicks with no EventSystem. Later polish can replace it with a dedicated board view while reusing the rules.
- Five colors plus distinct silhouettes keep tile identity readable without relying only on color. `GemArt` generates anti-aliased RGBA pixels with facets and highlights; Unity converts them into cached textures once at startup and releases them on destruction.
- Presentation uses unscaled time for motion, progress, selection pulses, and hints. The free hint uses the same non-mutating legal move search as deadlock detection. Automatic hints appear after nine idle seconds and expire after three seconds.
- `TileKind` carries base color and optional line direction. `ColorOf` normalises color for matching and collection. Collapse preserves special identity. Crossed long runs can create one special per run (a shared anchor yields one column special). A blast cascade creates no new specials.
- `Campaign` supplies three levels. The view owns level selection/unlocking and local completed-game records. The default `LevelDefinition` remains 20 moves for rule fixtures; the displayed campaign uses 22/22/24.
- Scoring is model-owned: cleared cells × 60 × capped cascade depth, plus a one-time unused-move bonus on a win. Stars use final score and budget.
- `GardenAudio` synthesizes short musical cues once, plays them with modest cascade pitch rises, and releases clips on destruction. No background music is included.
- No pooling, service locator, backend, paid assets, or speculative event framework.
- Regeneration on deadlock is a fresh random arrangement; it does not preserve the prior gem inventory.

The setup script waits for a real installed editor before fixing version metadata. Commit the resulting manifest, lock file, project settings, generated scene, and `.meta` files once the Unity project has been imported and validated.

The optional PNG reference exporter compiles the real C# artwork generator and exports a seeded real board, then renders a layout reference with Pillow. It is useful for reviewing artwork without Unity. Font metrics, animation timing, engine color management, and actual click behavior still require Unity validation.
