# Agent Handoff: ads-tests / phase2-ad-removal-entitlement-provider

Lane: ads-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Ads/AdManager.cs`
- `Assets/Tests/PlayMode/AdEntitlementProviderTests.cs`
- `.agents/tasks/phase2-ad-removal-entitlement-provider.json`
- `.agents/evidence/20260602-175642-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-ad-removal-entitlement-provider.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added `PlayerPrefsAdEntitlementProvider` for persisted ad-removal state.
- `AdManager` now defaults to `PlayerPrefsAdEntitlementProvider.Instance` when no entitlement provider is injected.
- Later IAP purchase/restore callbacks can call `SetAdsRemoved(true)` without changing `AdManager` or `InterstitialAdPolicy`.
- Added PlayMode coverage for persisting and clearing the ad-removal state.

Verification:
- [x] `dotnet build Match3.Ads.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [ ] Unity MCP PlayMode `AdEntitlementProviderTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-175642-unity-mcp-stdio.md`).

Known risks:
- This is not an IAP implementation. It is the SDK-free entitlement boundary that an IAP package owner should wire later.
- PlayerPrefs is acceptable as a local stub/persistence boundary for this phase, but production purchase validation still requires real IAP receipt handling.
