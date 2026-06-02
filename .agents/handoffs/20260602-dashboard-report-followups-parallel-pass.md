# Agent Handoff: board-ui-tests-docs / dashboard-report-followups-parallel-pass

Lane: board-ui-tests-docs
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Board/Gem.cs`
- `Assets/_Project/Scripts/UI/Battle/DamageNumberUI.cs`
- `Assets/_Project/Scripts/UI/Battle/CombatSfxFeedback.cs`
- `Assets/_Project/Scripts/UI/Battle/FirstCombatGuideUI.cs`
- `Assets/_Project/Scripts/UI/Battle/RunBgmController.cs`
- `Assets/Tests/PlayMode/GeneratedBattleUiSmokeTests.cs`
- `documents/dev/dashboard-report-followups.md`
- `documents/dev/hooks-guide.md`
- `documents/dev/orpad-agent-board.md`
- `documents/dev/runtime-singleton-lifetime.md`
- `documents/dev/todo.md`
- `.agents/tasks/dashboard-report-followups-parallel-pass.json`
- Worker task manifests, handoffs, and PlayMode evidence for the UI/Board/docs slices.

Behavior changed:
- `DamageNumberUI` now only owns pooled floating damage/heal/shield text.
- Runtime SFX, BGM, and first-combat guide UI now live in focused classes with the same class names, bootstraps, execution orders, EventBus subscriptions, and generated audio behavior.
- Runtime feedback singletons clear stale static owner references on destroy.
- `Gem` keeps gameplay-facing pooled state while an internal `GemView` helper owns child renderer creation, shine/highlight updates, special markers, and tile overlay projection.
- Developer docs now record runtime singleton lifetime policy and repo-local hook onboarding.

Verification:
- [x] `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-agent-paths.ps1 -Task dashboard-report-followups-parallel-pass`
- [x] `dotnet build Match3.Board.csproj --no-restore`
- [x] `dotnet build Match3.UI.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] `git diff --check`
- [x] batchmode PlayMode: `damage-number-pooling`
- [x] batchmode PlayMode: `battle-generated-ui`
- [x] batchmode PlayMode: `board-input-recovery`
- [x] batchmode PlayMode: `board-special-combos`

Known risks:
- This was a shared-workspace parallel pass, so individual lane path guards see unrelated sibling-lane changes. The combined integration manifest passed.
- `GemView` remains internal in `Gem.cs`; moving it to a separate file or extracting sprite factories should wait for BattleScreen visual capture QA.
- Runtime singleton scene reload coverage is still narrow; current coverage verifies stale owner cleanup on destroy for the runtime feedback singletons.

Required follow-up:
- Run visual capture QA for BattleScreen gem readability after any further `GemView` extraction.
- Decide audio/visual ownership before splitting generated placeholder audio or first-combat guide construction further.

Open questions:
- Whether to promote runtime singleton duplicate/scene-reload coverage to a shared fixture for `GameManager`, `GameFlowController`, and overlay managers.

Suggested next owner:
- Verify lane for visual capture QA, or Content/Data lane for Act 2 content schema work.
