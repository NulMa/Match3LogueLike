# Agent Handoff: combat-tests / phase2-enemy-weakness-reapply-strength-guard

Lane: combat-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Combat/Entity/EnemyEntity.cs`
- `Assets/Tests/PlayMode/SkillExecutorComputedSkillTests.cs`
- `.agents/tasks/phase2-enemy-weakness-reapply-strength-guard.json`
- `.agents/evidence/20260602-174054-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-enemy-weakness-reapply-strength-guard.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- `EnemyEntity.ApplyWeakness` now upgrades an existing weakness to the stronger percent when a stronger weakness is reapplied.
- Reapplied weakness still extends duration by adding the new duration to the existing duration.
- The status list keeps a single weakness entry instead of stacking multiple weakness status objects.

Verification:
- [x] `dotnet build Match3.Combat.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [ ] Unity MCP PlayMode `SkillExecutorComputedSkillTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-174054-unity-mcp-stdio.md`).

Known risks:
- Unity runner evidence is still pending due MCP stdio initialization timeout.
- This preserves the prior single-weakness model; it does not introduce independent stacked weakness effects.
