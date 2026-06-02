# Agent Handoff: ads-tests / phase2-ads-dotnet-verification-visibility

Lane: ads-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Match3.Ads.csproj`
- `Match3.Tests.PlayMode.csproj`
- `Assets/Tests/PlayMode/AdManagerTests.cs`
- `.agents/tasks/phase2-ads-dotnet-verification-visibility.json`
- `.agents/handoffs/20260602-phase2-ads-dotnet-verification-visibility.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added Ads implementation files to `Match3.Ads.csproj` compile includes: `AdManager.cs`, `BannerAdPolicy.cs`, and `InterstitialAdPolicy.cs`.
- Added Ads PlayMode tests to `Match3.Tests.PlayMode.csproj`: `AdEntitlementProviderTests.cs`, `AdManagerTests.cs`, `BannerAdPolicyTests.cs`, and `InterstitialAdPolicyTests.cs`.
- Fixed `AdManagerTests.CreateManager` to accept `IAdDateProvider`, so `SequenceAdDateProvider` coverage compiles when Ads tests are actually included.
- This makes current `dotnet build` verification compile the Ads code paths while Unity MCP/editor refresh is unavailable.

Verification:
- [x] `Select-String -Path Match3.Ads.csproj -Pattern 'AdManager|InterstitialAdPolicy|BannerAdPolicy'`
- [x] `Select-String -Path Match3.Tests.PlayMode.csproj -Pattern 'AdManagerTests|InterstitialAdPolicyTests|BannerAdPolicyTests|AdEntitlementProviderTests'`
- [x] `dotnet build Match3.Ads.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `git diff --check -- Match3.Ads.csproj Match3.Tests.PlayMode.csproj Assets/Tests/PlayMode/AdManagerTests.cs`
- [ ] Unity MCP project refresh/PlayMode rerun: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-185628-unity-mcp-stdio.md`).

Known risks:
- Root `.csproj` files are Unity-generated and may be rewritten by Editor refresh. This patch preserves verification accuracy in the current MCP-blocked workspace; regenerate and recheck after Editor/MCP recovery.
