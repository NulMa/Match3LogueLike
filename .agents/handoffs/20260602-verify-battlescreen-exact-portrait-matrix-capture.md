# Agent Handoff: verify / verify-battlescreen-exact-portrait-matrix-capture

Lane: verify
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `.agents/tasks/verify-battlescreen-exact-portrait-matrix-capture.json`
- `.agents/handoffs/20260602-verify-battlescreen-exact-portrait-matrix-capture.md`
- `.agents/evidence/20260602-130240-unity-mcp-stdio.md`
- `.agents/evidence/screenshots/battle-gemview-exact-720x1280-overlay-free-20260602.png`
- `.agents/evidence/screenshots/battle-gemview-exact-1080x1920-overlay-free-auxtoolbarless-20260602.png`
- `.agents/evidence/screenshots/battle-gemview-exact-720x1280-overlay-visible-20260602.png`
- `.agents/evidence/screenshots/battle-gemview-exact-1080x1920-overlay-visible-20260602.png`
- `documents/dev/portrait-layout-qa.md`
- `documents/dev/orpad-agent-board.md`
- `documents/dev/todo.md`

Behavior changed:
- No gameplay, UI production, scene, prefab, ScriptableObject, package, or project setting behavior was intentionally changed.
- Unity Editor state was used for verification only: `BattleScreen` was opened, PlayMode entered, auxiliary floating GameViews were opened for capture, then PlayMode was stopped.

Capture method:
- Docked GameView capture was not reliable for exact target dimensions.
- Working path:
  - Create an auxiliary floating `UnityEditor.GameView`.
  - Set `showToolbar=false`.
  - Set `minSize`, `maxSize`, and `position` to the target size.
  - Call `SetPlayModeViewSize` and `SetMainPlayModeViewSize`.
  - Verify `Screen.width`/`Screen.height` and `targetRenderSize`.
  - Capture with MCP `manage_camera` using `capture_source=game_view`.

Evidence:
- `battle-gemview-exact-720x1280-overlay-free-20260602.png`
  - Dimension check: 720x1280.
  - Visual result: overlay-free, gems readable by color and silhouette.
- `battle-gemview-exact-1080x1920-overlay-free-auxtoolbarless-20260602.png`
  - Dimension check: 1080x1920.
  - MCP state before capture: `Screen.width=1080`, `Screen.height=1920`, `targetRenderSize=(1080, 1920)`.
  - Visual result: overlay-free, gems readable by color and silhouette.
- Overlay-visible reference captures were retained with explicit filenames for comparison.

Cleanup:
- `tutorial.first_combat.completed` was deleted after capture.
- Verification GameView windows with `M3LL`/`Capture GameView` titles were closed.
- PlayMode was stopped.
- Console was cleared and MCP `read_console` returned 0 error/warning entries after cleanup.

Findings:
- Exact direct BattleScreen capture for 720x1280 and 1080x1920 is now complete.
- At 720x1280, the bottom gem row is readable but sits very close to the bottom screen edge. Treat this as a Board/UI layout follow-up before broader portrait checklist closure.
- This does not verify MapScreen, reward overlay, game-over overlay, real map-to-combat transition, tall Android ratios, or notched safe-area behavior.
