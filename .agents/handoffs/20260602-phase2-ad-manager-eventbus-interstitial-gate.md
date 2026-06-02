# Agent Handoff: ads-tests / phase2-ad-manager-eventbus-interstitial-gate

Lane: ads-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Ads/AdManager.cs`
- `Assets/_Project/Scripts/Core/Events/NodeCompletedEvent.cs`
- `Assets/_Project/Scripts/UI/GameFlowController.cs`
- `Assets/Tests/PlayMode/AdManagerTests.cs`
- `.agents/tasks/phase2-ad-manager-eventbus-interstitial-gate.json`
- `.agents/evidence/20260602-174952-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-ad-manager-eventbus-interstitial-gate.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added SDK-free `AdManager` with injectable `IInterstitialAdGateway`, `IAdEntitlementProvider`, and `IAdClock`.
- Added `BattleReturnedToMapEvent` in the existing Core node-completion event file to avoid relying on broad `NodeCompletedEvent` semantics.
- `GameFlowController.OnRelicAcquired` emits `BattleReturnedToMapEvent` for completed combat, elite, and boss nodes after reward completion and before loading `MapScreen`.
- `RunEndEvent(IsVictory=true)` is ignored by `AdManager`, preventing ordinary battle victory from showing an interstitial before reward flow.
- `BattleReturnedToMapEvent` increments battle count and asks `InterstitialAdPolicy` whether to show.
- `RunEndEvent(IsVictory=false)` can request a run-ended interstitial through the same policy gate.
- Gateway readiness and successful `Show()` are required before counters and last-show time reset.
- Ad-removal state suppresses display through `InterstitialAdPolicy`.

Verification:
- [x] `dotnet build Match3.Core.csproj --no-restore`
- [x] `dotnet build Match3.UI.csproj --no-restore`
- [x] `dotnet build Match3.Ads.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Targeted banned API scan for Ads and ad tests returned no matches.
- [ ] Unity MCP PlayMode `AdManagerTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-174952-unity-mcp-stdio.md`).

Known risks:
- No AdMob package, IAP package, scene object, prefab, or ProjectSettings wiring was added in this lane.
- Final run-victory interstitial still needs an explicit run-complete signal if product wants a separate run-ended ad after Act 3 victory; current `RunEndEvent(IsVictory=true)` is also used for ordinary battle victory.
