# Agent Handoff: combat-tests / phase2-enemy-dot-reapply-strength-guard

Lane: combat-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Combat/Entity/EnemyEntity.cs`
- `Assets/Tests/PlayMode/SkillExecutorComputedSkillTests.cs`
- `.agents/tasks/phase2-enemy-dot-reapply-strength-guard.json`
- `.agents/evidence/20260602-174952-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-enemy-dot-reapply-strength-guard.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- `EnemyEntity.ApplyPoison` now preserves combined stacks while upgrading per-stack damage to the stronger reapplied value.
- `EnemyEntity.ApplyBleed` now preserves combined stacks while upgrading per-stack damage to the stronger reapplied value.
- Added deterministic PlayMode coverage for poison and bleed reapply tick damage.

Verification:
- [x] `dotnet build Match3.Combat.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [ ] Unity MCP PlayMode `SkillExecutorComputedSkillTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-174952-unity-mcp-stdio.md`).

Known risks:
- Unity runner evidence is pending due MCP stdio initialization timeout.
- This preserves the existing single poison and single bleed entry model; it does not introduce independent DOT sources.
