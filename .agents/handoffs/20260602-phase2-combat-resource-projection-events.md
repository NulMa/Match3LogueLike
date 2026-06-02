# Agent Handoff: combat-tests / phase2-combat-resource-projection-events

Lane: combat-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Combat/CombatManager.cs`
- `Assets/Tests/PlayMode/EnemySpecialBehaviorTests.cs`
- `Assets/Tests/PlayMode/RelicCombatSetupEffectTests.cs`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`
- `.agents/tasks/phase2-combat-resource-projection-events.json`
- `.agents/evidence/20260602-162158-unity-mcp-stdio.md`

Behavior changed:
- `CombatSetup.StartResourceBonus` now emits `ResourceChangedEvent` after adding starting resources.
- `ReduceSkillGaugeOnAttack` now emits `ResourceChangedEvent` after attack and poison-attack gauge drain.
- Added EventBus contract assertions for the resource snapshots.

Verification:
- [x] `dotnet build Match3.Combat.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] `git diff --check`
- [ ] Unity MCP PlayMode `EnemySpecialBehaviorTests`, `RelicCombatSetupEffectTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-162158-unity-mcp-stdio.md`).

Known risks:
- PlayMode runner evidence is pending until MCP recovers.
