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

Open questions:
- None.
