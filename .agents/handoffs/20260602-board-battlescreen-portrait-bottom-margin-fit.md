# Agent Handoff: board/tests/verify / board-battlescreen-portrait-bottom-margin-fit

Lane: Board/tests/verify
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Board/BoardController.cs`
- `Assets/Tests/PlayMode/BoardInputRecoverySmokeTests.cs`
- `.agents/tasks/board-battlescreen-portrait-bottom-margin-fit.json`
- `.agents/handoffs/20260602-board-battlescreen-portrait-bottom-margin-fit.md`
- `.agents/evidence/20260602-132226-unity-mcp-playmode.md`
- `.agents/evidence/20260602-132311-unity-mcp-playmode.md`
- `.agents/evidence/20260602-132407-unity-mcp-playmode.md`
- `.agents/evidence/20260602-134928-unity-mcp-playmode.md`
- `.agents/evidence/screenshots/battle-gemview-boardfit-720-actual-720x1233-20260602.png`
- `.agents/evidence/screenshots/battle-gemview-boardfit-720-candidate-20260602.png`
- `.agents/evidence/screenshots/battle-gemview-boardfit-postfix-current-1440x3088-20260602.png`
- `documents/dev/portrait-layout-qa.md`
- `documents/dev/orpad-agent-board.md`
- `documents/dev/todo.md`

Behavior changed:
- `BoardController` now applies a portrait-only runtime bottom-margin clamp when the camera is orthographic.
- The clamp runs before `FillBoard()` in `Start()` and refreshes only when screen or camera dimensions change.
- No Board/Combat/UI reference was added. The logic uses only Board transform, camera, screen dimensions, cell size, and serialized margin fields.
- No scene, prefab, ScriptableObject, package, or project setting edits were made intentionally.

Implementation notes:
- Current BattleScreen authored values are `BoardController y=-4`, `_cellSize=0.85`, Main Camera orthographic size `6.6`.
- Default runtime fit fields:
  - `_fitPortraitViewport = true`
  - `_portraitBottomWorldMargin = 0.395`
  - `_gemVisualHalfExtent = 0.58`
- At portrait sizes with current scene values, the calculation raises the board to about `y=-3.500`.
- A larger `0.50` margin was visually tested and solved the bottom edge fully, but it pushed the top row into the `END TURN` button area. The final value is a smaller code-tested compromise.

Coverage:
- Added `BoardInputRecoverySmokeTests.PortraitViewportFitRaisesBoardOnlyWhenBottomMarginIsTooTight`.
- Added `BoardInputRecoverySmokeTests.PortraitViewportFitDoesNotMoveLandscapeBoard`.

Verification:
- [x] `dotnet build Match3.Board.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `rg -n 'FindObjectOfType|\.Find\(' Assets/_Project/Scripts/Board Assets/Tests/PlayMode/BoardInputRecoverySmokeTests.cs`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/scripts/run-mcp-playmode-tests.ps1 -TestNames Match3.Tests.BoardInputRecoverySmokeTests,Match3.Tests.GemVisualReadabilityTests,Match3.Tests.GeneratedBattleUiSmokeTests -TimeoutSeconds 900`
  - Final result: 15/15 passed.
  - Evidence: `.agents/evidence/20260602-134928-unity-mcp-playmode.md`.
- [!] Path guard for this task id fails in the shared workspace because earlier UI-lane changes are still dirty relative to `main`; the board/test/doc changes for this slice stayed in lane.

Visual check:
- Candidate capture: `.agents/evidence/screenshots/battle-gemview-boardfit-720-candidate-20260602.png`.
- Candidate capture with explicit actual size: `.agents/evidence/screenshots/battle-gemview-boardfit-720-actual-720x1233-20260602.png`.
- Current final-margin candidate: `.agents/evidence/screenshots/battle-gemview-boardfit-postfix-current-1440x3088-20260602.png`.
- Exact capture attempts became unstable after repeated GameView resolution changes. Earlier exact captures at the larger `0.50` margin confirmed the bottom could be cleared, but showed top-HUD contact; they should not be treated as final-margin closure evidence.

Cleanup:
- Verification `tutorial.first_combat.completed` PlayerPrefs key was deleted.
- PlayMode was stopped.
- Unity console was cleared and then returned 0 error/warning entries.

Residual risk:
- Exact post-fix 720x1280 and 1080x1920 captures should be repeated after stabilizing auxiliary GameView selection.
- This change improves direct BattleScreen board framing only; it does not close MapScreen, reward, game-over, real transition, tall Android, or notched safe-area QA.
