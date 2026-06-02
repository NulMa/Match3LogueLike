# Agent Handoff: ads-tests / phase2-interstitial-frequency-cap-policy

Lane: ads-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Ads/InterstitialAdPolicy.cs`
- `Assets/_Project/Scripts/Ads/AdManager.cs`
- `Assets/Tests/PlayMode/InterstitialAdPolicyTests.cs`
- `Assets/Tests/PlayMode/AdManagerTests.cs`
- `Assets/Tests/PlayMode/AdEntitlementProviderTests.cs`
- `.agents/tasks/phase2-interstitial-frequency-cap-policy.json`
- `.agents/evidence/20260602-180053-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-interstitial-frequency-cap-policy.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added `ads.interstitial.session_cap` and `ads.interstitial.daily_cap` RemoteConfig keys.
- `InterstitialAdPolicy` now blocks interstitials when session or daily shown counts reach their configured caps.
- Default caps match the business-model note: session cap 2, daily cap 5.
- Added `IAdDateProvider` and `IAdImpressionStore`.
- `AdManager` now passes session shown count and persisted daily shown count into the policy request.
- Successful gateway show increments session count and the persisted daily count.
- `AdManager` now reads the date provider once per interstitial attempt, using the same day key for policy authorization and persisted daily count increment.
- Added `PlayerPrefsAdImpressionStore` for SDK-free daily interstitial count persistence.

Verification:
- [x] `dotnet build Match3.Ads.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Targeted scan for cap symbols and banned API patterns completed; no banned API matches in Ads/ad tests.
- [ ] Unity MCP PlayMode `InterstitialAdPolicyTests`, `AdManagerTests`, and `AdEntitlementProviderTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-180053-unity-mcp-stdio.md`).

Known risks:
- Daily cap uses local date keys for now. Server-authoritative windows can be added when backend/Firebase ownership exists.
- This is still SDK-free policy/state infrastructure, not AdMob package integration.
