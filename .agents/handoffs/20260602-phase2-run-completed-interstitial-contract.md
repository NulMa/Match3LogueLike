# Agent Handoff: roguelike-ads-tests / phase2-run-completed-interstitial-contract

Lane: roguelike-ads-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Core/Events/RunEndEvent.cs`
- `Assets/_Project/Scripts/Roguelike/RunManager.cs`
- `Assets/_Project/Scripts/Ads/AdManager.cs`
- `Assets/Tests/PlayMode/AdManagerTests.cs`
- `.agents/tasks/phase2-run-completed-interstitial-contract.json`
- `.agents/evidence/20260602-180635-unity-mcp-stdio.md`
- `.agents/evidence/20260602-181128-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-run-completed-interstitial-contract.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added `RunCompletedEvent` as a precise final run completion EventBus contract.
- `RunManager.CompleteCurrentNode` now emits `RunCompletedEvent(IsVictory = true)` when the final boss completes the run.
- `AdManager` subscribes to `RunCompletedEvent` and routes victory run completion through the existing run-ended interstitial policy gate.
- `AdManager` still ignores `RunEndEvent(IsVictory = true)` so ordinary battle victory does not show an interstitial before reward flow.
- `AdManager` now suppresses same-flow `BattleReturnedToMapEvent` after `RunCompletedEvent`, preventing a terminal boss victory from producing both run-ended and battle-return interstitial attempts.
- `RunStartedEvent` resets the run-completed suppression flag and battle-return counter for the next run.
- Added `AdManagerTests.RunCompletedVictory_RequestsRunEndedInterstitial`.
- Added `AdManagerTests.RunCompletedVictorySuppressesSameFlowBattleReturnInterstitial`.
- Added `AdManagerTests.RunStartedResetsRunCompletedBattleReturnSuppression`.

Verification:
- [x] `dotnet build Match3.Core.csproj --no-restore`
- [x] `dotnet build Match3.Roguelike.csproj --no-restore`
- [x] `dotnet build Match3.Ads.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Targeted scan for `RunStartedEvent`, `RunCompletedEvent`, `OnRunCompleted`, `BattleReturnedToMapEvent`, and banned API patterns completed.
- [ ] Unity MCP PlayMode `AdManagerTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-181128-unity-mcp-stdio.md`).

Known risks:
- This is still code-only event and policy wiring. Final placement against a dedicated victory-summary UI should be reviewed when scene/UI ownership is assigned.
- Unity runner evidence is pending until MCP stdio initialization recovers.
