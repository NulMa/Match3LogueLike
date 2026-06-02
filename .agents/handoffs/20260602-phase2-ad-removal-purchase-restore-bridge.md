# Agent Handoff: ads-tests / phase2-ad-removal-purchase-restore-bridge

Lane: ads-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Ads/AdManager.cs`
- `Assets/Tests/PlayMode/AdManagerTests.cs`
- `.agents/tasks/phase2-ad-removal-purchase-restore-bridge.json`
- `.agents/evidence/20260602-184706-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-ad-removal-purchase-restore-bridge.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added `IAdRemovalPurchaseGateway` as an SDK-free purchase/restore boundary.
- Added `IAdRemovalEntitlementStore` so successful purchase/restore callbacks can mark ads removed without depending on Unity IAP APIs.
- Added `AdRemovalPurchaseService.TryPurchaseAdRemoval` and `TryRestoreAdRemoval`.
- `PlayerPrefsAdEntitlementProvider` now implements the writable entitlement store contract.
- `AdManager.TryPurchaseAdRemoval` and `TryRestoreAdRemoval` mark entitlement only after gateway success.
- Successful purchase/restore hides the current banner immediately and later interstitial/banner decisions observe the ad-removal entitlement.
- Failed or not-ready purchase/restore paths do not mutate entitlement.
- Added `AdManagerTests` coverage for purchase success, purchase failure, purchase not-ready, restore success, and restore failure.

Verification:
- [x] `dotnet build Match3.Ads.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -NoProfile -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Targeted scan for Unity IAP symbols and banned API patterns completed with no matches.
- [x] `git diff --check -- Assets/_Project/Scripts/Ads/AdManager.cs Assets/Tests/PlayMode/AdManagerTests.cs Assets/Tests/PlayMode/AdEntitlementProviderTests.cs`
- [ ] Unity MCP PlayMode `AdManagerTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-184706-unity-mcp-stdio.md`).

Known risks:
- No Unity IAP package, product catalog, receipt validation, scene object, prefab, package file, or ProjectSettings wiring was added in this lane.
- The gateway boundary assumes the later store integration returns success only after purchase/restore entitlement is valid.
