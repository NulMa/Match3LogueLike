# Agent Handoff: tests / ui-board-polish-qa

Lane: tests/docs
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- Assets/Tests/PlayMode/MapScreenEventSystemTests.cs
- Assets/Tests/PlayMode/MapScreenEventSystemTests.cs.meta
- documents/planning/playtest-ui-board-polish.md
- .agents/handoffs/20260531-tests-ui-board-polish-qa.md

Behavior changed:
- Added focused PlayMode coverage for MapScreen EventSystem behavior:
  - MapScreen creates one scene-scoped `MapEventSystem` when none exists.
  - MapScreen does not create a duplicate EventSystem when the scene already owns one.
- Added a concise QA/test checklist for the UI + board visual polish pass:
  - Current-screen desktop capture policy.
  - Portrait viewport matrix.
  - EventSystem duplicate checks.
  - Gem shine and special tile readability checks.
  - Exact static/build/PlayMode commands.

Verification:
- [x] git status checked
  - Other active lane changes were already present in `Assets/_Project/Scripts/Board/Gem.cs`, `Assets/_Project/Scripts/UI/Battle/EnemyHUDUI.cs`, `Assets/_Project/Scripts/UI/Battle/PlayerHUDUI.cs`, and `Assets/_Project/Scripts/UI/Battle/SkillBarUI.cs`.
- [x] path guard run: `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-agent-paths.ps1 -Task tests-ui-board-polish-qa`
  - Result: failed because of the unrelated active production-code changes listed above. This worker's new files are within the allowed `Assets/Tests/**`, `documents/**`, and `.agents/**` paths.
- [x] architecture scan run: `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
  - Result: no new failure; scanner reported existing `Update` method locations.
- [x] banned API scan run: `rg -n "FindObjectOfType|\.Find\(" Assets/_Project/Scripts Assets/Tests`
  - Result: only existing test `Transform.Find` usage in `PlayerStatusPanelTests.cs`.
- [x] EventSystem scan run: `rg -n "DontDestroyOnLoad|EventSystem|InputSystemUIInputModule" Assets/_Project/Scripts/UI Assets/Tests`
- [x] test assembly build run: `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
  - Result: passed, 0 errors, existing warnings.
- [ ] PlayMode test run: `powershell -ExecutionPolicy Bypass -File .agents/scripts/run-unity-playmode-tests.ps1 -TestFilter Match3.Tests.MapScreenEventSystemTests`
  - Skipped/blocked: Unity Editor is already open for this project, and the script refuses to launch batchmode without `-ForceWhenEditorOpen`.

Known risks:
- The new PlayMode fixture constructs `MapScreenUI` directly to avoid scene/prefab edits.
- The checklist requires manual desktop screenshots for visual closure; automated tests do not validate actual gem readability or portrait composition.

Required follow-up:
- UI worker should run the checklist after polish changes land.
- Verify worker should collect desktop `CopyFromScreen` evidence for the listed portrait cases.

2026-06-01 verify follow-up:
- Added `.agents/scripts/run-mcp-playmode-tests.ps1` for running PlayMode tests through the currently open Unity Editor via MCP `run_tests`.
- Added `.agents/scripts/invoke-unity-mcp-tool.ps1` for small read-only/utility MCP tool calls such as `read_console` and `execute_menu_item`.
- Fixed `MapScreenEventSystemTests` cleanup so it is isolated when run through the open Editor MCP test job.
- Verified through MCP:
  - `Match3.Tests.MapScreenEventSystemTests`: 3/3 passed.
  - Combined UI/board smoke subset: `MapScreenEventSystemTests`, `BoardInputRecoverySmokeTests`, `SkillSlotUiSmokeTests`, `NodeOverlaySmokeTests`, `RewardOverlayTests`, `OverlayInteractionRegressionSmokeTests`, `GameOverButtonActionSmokeTests`: 23/23 passed.
- Evidence:
  - `.agents/evidence/20260601-150951-unity-mcp-playmode.md`
  - `.agents/evidence/20260601-151003-unity-mcp-playmode.md`
- Current desktop capture:
  - `.agents/evidence/screenshots/desktop-current-20260601-151239.png`
  - Result: Unity Editor and Simulator were visible, but the Simulator showed an empty blue screen rather than Map/Battle/Reward/GameOver flow. Visual portrait QA remains open.

2026-06-01 visual QA closure:
- Fixed BattleScreen visibility:
  - `Assets/_Project/Scenes/BattleScreen.unity`: `Canvas - BattleUI` and `Canvas - Overlay` root `RectTransform.localScale` restored from `(0,0,0)` to `(1,1,1)`.
  - Runtime check after Map -> Battle transition: active scene `BattleScreen`, both root canvases active with nonzero scale, 42 gems spawned.
- Fixed reward overlay visibility:
  - `RelicRewardUI` now creates `RelicRewardCanvas` at scene root so parent `RectTransform` size cannot clamp the overlay to 100x100.
  - `RelicRewardUI` and `GameOverUI` canvas sorting order raised above `FirstCombatGuideCanvas`.
  - Added/updated PlayMode assertions for scene-scoped reward canvas and overlay sorting.
- Verified through MCP:
  - `Match3.Tests.MapScreenEventSystemTests`, `Match3.Tests.RewardOverlayTests`, `Match3.Tests.GeneratedBattleUiSmokeTests`: 14/14 passed.
  - Evidence: `.agents/evidence/20260601-154514-unity-mcp-playmode.md`.
- Desktop `CopyFromScreen` evidence:
  - Map: `.agents/evidence/screenshots/playtest-map-after-fix-20260601-153223.png`
  - Battle: `.agents/evidence/screenshots/playtest-battle-after-fix-20260601-153329.png`
  - Relic reward: `.agents/evidence/screenshots/playtest-relic-reward-sorted-20260601-154051.png`
  - GameOver: `.agents/evidence/screenshots/playtest-gameover-20260601-154216.png`
  - Modifier reward: `.agents/evidence/screenshots/playtest-modifier-reward-20260601-154338.png`
- Remaining console notes:
  - No gameplay/runtime errors observed after the final PlayMode test run.
  - Existing warnings remain for missing audio listener in some test scenes and TMP Korean glyph fallback in `NameText`.

Open questions:
- None.
