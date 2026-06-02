# Agent Handoff: ui-roguelike-tests / phase2-reward-unlock-candidate-lifecycle-filter

Lane: ui-roguelike-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/UI/Battle/ModifierRewardUI.cs`
- `Assets/_Project/Scripts/UI/Map/NodeOverlayManager.cs`
- `Assets/Tests/PlayMode/RewardOverlayTests.cs`
- `Assets/Tests/PlayMode/NodeOverlaySmokeTests.cs`
- `Assets/Tests/PlayMode/ShopFlowSmokeTests.cs`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`
- `.agents/tasks/phase2-reward-unlock-candidate-lifecycle-filter.json`
- `.agents/evidence/20260602-160304-unity-mcp-stdio.md`

Behavior changed:
- `ModifierRewardUI` now consumes injected unlock candidates as one-shot reward-screen data, so a later reward screen without a new `ModifierRewardCandidatesEvent` falls back to Inspector candidates instead of reusing stale injected candidates.
- `NodeOverlayManager` event `GiveRandomSkill` now uses `SkillRewardSystem.PickUnlockCandidatesSeeded`, excluding owned and reward-unlocked skills.
- Shop skill inventory now uses the same candidate filter, preventing skills already unlocked by combat rewards from being re-offered as shop skills.

Verification:
- [x] `dotnet build Match3.UI.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] `git diff --check`
- [ ] Unity MCP PlayMode `RewardOverlayTests`, `NodeOverlaySmokeTests`, `ShopFlowSmokeTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-160304-unity-mcp-stdio.md`).

Known risks:
- The new candidate filtering compiles and is covered by PlayMode fixtures at assembly-build level, but still needs Unity runner evidence after MCP recovers.

Suggested next owner:
- Verify lane should rerun the three targeted PlayMode fixtures through Unity MCP after MCP recovery.
