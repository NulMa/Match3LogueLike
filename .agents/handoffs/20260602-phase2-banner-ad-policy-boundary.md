# Agent Handoff: ads-tests / phase2-banner-ad-policy-boundary

Lane: ads-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Ads/BannerAdPolicy.cs`
- `Assets/_Project/Scripts/Ads/AdManager.cs`
- `Assets/_Project/Scripts/Core/Events/NodeSelectedEvent.cs`
- `Assets/_Project/Scripts/Roguelike/RunManager.cs`
- `Assets/Tests/PlayMode/BannerAdPolicyTests.cs`
- `Assets/Tests/PlayMode/AdManagerTests.cs`
- `.agents/tasks/phase2-banner-ad-policy-boundary.json`
- `.agents/evidence/20260602-181538-unity-mcp-stdio.md`
- `.agents/evidence/20260602-182035-unity-mcp-stdio.md`
- `.agents/evidence/20260602-184119-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-banner-ad-policy-boundary.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added `BannerAdPolicy` as an SDK-free banner decision boundary.
- Policy reads RemoteConfig keys `ads.banner.enabled`, `ads.banner.show_on_main_menu`, and `ads.banner.show_on_map`.
- Policy suppresses banners when ad removal is active.
- Policy allows `MainMenu` and `Map` placements by default and always suppresses `Battle`.
- Added injectable `IBannerAdGateway`.
- Added `AdManager.ConfigureRemoteConfig(RemoteConfigService)` so later boot/Firebase wiring can bind interstitial and banner policies to the same shared config instance.
- `AdManager` shows map banners on `RunStartedEvent` and `BattleReturnedToMapEvent`.
- Added `NodeSelectedEvent.StartsBattle`, emitted by `RunManager.SelectNode`.
- `AdManager` hides banners only when `NodeSelectedEvent.StartsBattle` is true, so shop/event/rest map overlays keep the map banner visible.
- Same-flow battle return after `RunCompletedEvent` remains suppressed, so final boss completion does not restore a map banner through that event path.
- Added `BannerAdPolicyTests`.
- Added `AdManagerTests` coverage for map banner show, battle-node hide, non-battle-node banner retention, battle-return restore, ad-removal suppression, and run-completed battle-return suppression.

Verification:
- [x] `dotnet build Match3.Core.csproj --no-restore`
- [x] `dotnet build Match3.Roguelike.csproj --no-restore`
- [x] `dotnet build Match3.Ads.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Targeted scan for banner symbols and banned API patterns completed.
- [ ] Unity MCP PlayMode `BannerAdPolicyTests` and `AdManagerTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-184119-unity-mcp-stdio.md`).

Known risks:
- No AdMob package, scene object, prefab, or ProjectSettings wiring was added in this lane.
- Main-menu banner activation is exposed through `SetBannerPlacement(BannerAdPlacement.MainMenu)` but not scene-wired yet.
- Runtime shared `RemoteConfigService` call-site wiring is still pending bootstrap/scene ownership.
