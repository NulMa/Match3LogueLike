# Agent Handoff: ui / phase2-reward-candidate-producer

Lane: ui
Branch/worktree: agent/phase2-reward-candidate-producer / C:/Unity/Match3LogueLike
Files changed:
- `Assets/_Project/Scripts/Roguelike/ItemDropSystem.cs`
- `Assets/_Project/Scripts/UI/GameFlowController.cs`
- `Assets/Tests/EditMode/ItemDropWeightTests.cs`
- `Assets/Tests/PlayMode/RewardOverlayTests.cs`
- `.agents/tasks/ui-phase2-reward-candidate-producer.json`
- `.agents/evidence/20260601-173315-unity-mcp-editmode.md`
- `.agents/evidence/20260601-173641-unity-mcp-playmode.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added deterministic `SkillRewardSystem.PickUnlockCandidatesSeeded` filtering for unlock rewards.
- `GameFlowController` now emits `ModifierRewardCandidatesEvent` from `SaveCatalog` before the modifier reward overlay consumes victory `RunEndEvent`.
- Owned, unlocked, null, and duplicate catalog skills are excluded from unlock reward candidates.

Verification:
- [x] git status checked
- [x] path guard passed: `ui-phase2-reward-candidate-producer`
- [x] architecture scan run
- [x] `dotnet build Match3.Roguelike.csproj --no-restore`
- [x] `dotnet build Match3.UI.csproj --no-restore`
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] Unity MCP EditMode: `Match3.Tests.ItemDropWeightTests` 5/5 succeeded
- [x] Unity MCP PlayMode: `Match3.Tests.RewardOverlayTests` 10/10 succeeded

Known risks:
- Runtime catalog depends on `Resources/SaveCatalog.asset`; tests inject a runtime catalog to avoid serialized asset edits.
- `GameFlowController` must remain subscribed before `ModifierRewardUI` for the pre-display candidate event; its `DefaultExecutionOrder(-100)` and test coverage assert this path.

Required follow-up:
- Scene/asset owner can assign `_saveCatalog` explicitly later; fallback `Resources.Load<SaveCatalog>("SaveCatalog")` keeps current scenes working without serialized edits.

Open questions:
- Whether unlock reward count should vary by node/act remains a balance/content decision.

Suggested next owner:
- Balance/content owner for reward count and catalog composition; verify owner for next PlayMode smoke.
