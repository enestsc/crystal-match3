# Milestone 1 manual play checklist

Status: pending a Unity installation. These checks must be performed in the actual editor/player.

1. On a fresh local profile, open the generated scene, press Play, and verify an 8×8 board with five colors/shapes, the greenhouse background, and gold navigation. Level 1 begins at 22 moves and 0/18 emeralds. There should be no initial automatic match. Check Turkish characters and typography. Returning profiles open their highest unlocked level.
2. Hover a gem to highlight its socket. Click one: its border pulses mint and the gem gently bobs. Click it again to deselect. Click a distant gem to move the selection without spending a move.
3. Make an adjacent swap that does not form a line of three. Observe the swap and rollback; the move counter and objective stay unchanged.
4. Make a valid horizontal or vertical match. The counter drops by exactly one. Matched gems shrink with particles, survivors fall smoothly, and new gems enter from above. Check that no gem jumps to an incorrect destination or draws outside the board.
5. Clear green octagonal gems in level 1. Only target gems advance the objective bar. Verify chain clears increase score with no extra move cost. After completion, levels 2 and 3 target amber and blue respectively.
6. Click rapidly during resolution. No second swap should start. Press **Yeniden** during a cascade: the board resets and no old animation should alter the new game. The **İpucu** button is unavailable during resolution.
7. Complete the target: verify the win card, score, star count, confetti, and blocked board input. Use **Sonraki bahçeye geç** to unlock the next level. Reach the final level and verify replay. Test a loss and same-level restart; **Yeniden** restores that level's original budget and zero progress. Remaining moves turn warm orange at five or fewer.
8. Resize the Game window and test a standalone desktop build after editor checks pass. The board, HUD, and buttons should remain visible and clickable. Very wide/narrow windows may have unused margins.
9. Check the Console for red errors during initial import, Play, restart, leaving Play, and re-entering Play. Run **Tools → Match3 Workshop → Run Core Rule Checks** as a separate editor-side check.
10. Press **İpucu**: two adjacent sockets should pulse for three seconds, and their swap should create a match. The hint itself should spend no moves. Wait nine seconds without interacting to see an automatic hint; clicking a gem should dismiss it.

## Campaign and polish checks

11. Make a horizontal four-or-longer match. A row-striped special should remain, preferably where the moved gem landed. Vertical fours create column stripes. Swap a striped gem with any neighbour; a beam should clear the indicated entire line even without a normal color match. Verify blasts trigger other specials they reach.
12. Drag a gem left/right/up/down. It should move one adjacent cell; a diagonal drag chooses its dominant axis. Drag off an edge to cancel. Arrow keys move the gold focus; Enter/Space select and swap; H requests a hint.
13. Open **Mola / Ayar** or press Esc during a cascade. Resolution should pause. Resume and verify that it finishes normally without duplicate score or input. Toggle sound and hear short, modest-volume cues. Toggle reduced motion: no gem travel, bobbing, particles, beams, ambient motes, or confetti; board-state steps and immediate progress updates remain.
14. Complete a level, quit Play, and re-enter. Unlocked levels, best score, best stars, sound, and motion preferences should persist locally. Replaying with a lower result must not lower an existing record. A partially played board should restart rather than resume. Check two-/three-star criteria against the rules displayed in the pause panel and README.

Hints may now recommend activating a special rather than making a normal color match. This is a legal move and spends one move only when played.

For a report, include the first Console error (if any), the action that triggered the issue, expected versus observed behavior, and the installed Unity version. Final-move win priority and deadlock refresh are covered by automated core checks because they are inconvenient to reproduce manually.
