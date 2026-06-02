# Agent Handoff: ads-tests / phase2-interstitial-ad-policy-remote-config

Lane: ads-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Ads/InterstitialAdPolicy.cs`
- `Assets/Tests/PlayMode/InterstitialAdPolicyTests.cs`
- `.agents/tasks/phase2-interstitial-ad-policy-remote-config.json`
- `.agents/evidence/20260602-174054-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-interstitial-ad-policy-remote-config.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added `InterstitialAdPolicy` as an SDK-free Phase 2 ad display decision boundary.
- Policy checks ad-removal state before any trigger can show.
- Policy reads `RemoteConfigService` keys for global enable, run-end enable, battle-return enable, battle-return frequency, and minimum interval seconds.
- Run-end interstitials can be enabled independently from battle-return frequency.
- Battle-return interstitials require the configured battle count threshold.
- Invalid remote frequency and interval values are clamped to safe values.

Verification:
- [x] `dotnet build Match3.Ads.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [ ] Unity MCP PlayMode `InterstitialAdPolicyTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-174054-unity-mcp-stdio.md`).

Known risks:
- No AdMob SDK, mediation, IAP, package, ProjectSettings, or scene startup wiring was added in this lane.
- The ad policy is ready for an `AdManager`, but no runtime EventBus subscriber owns battle-return counter state yet.
