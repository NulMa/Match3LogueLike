# Agent Handoff: combat-tests / phase2-buff-duration-runtime-bridge

Lane: combat-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Combat/Entity/PlayerEntity.cs`
- `Assets/_Project/Scripts/Combat/Skill/SkillExecutor.cs`
- `Assets/Tests/PlayMode/SkillExecutorComputedSkillTests.cs`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`
- `.agents/tasks/phase2-buff-duration-runtime-bridge.json`
- `.agents/evidence/20260602-161302-unity-mcp-stdio.md`

Behavior changed:
- `Mod_BuffDuration` no longer writes a no-op `ComputedSkill.BuffDurationBonus`.
- Buff skill attack bonus can now carry into the next player input reset for the configured number of extra turns.
- The implementation is intentionally scoped to the existing turn attack bonus buff path; it does not invent new duration behavior for shield, heal, or swap utility effects.

Verification:
- [x] `dotnet build Match3.Combat.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] `git diff --check`
- [ ] Unity MCP PlayMode `SkillExecutorComputedSkillTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-161302-unity-mcp-stdio.md`).

Known risks:
- PlayMode runner evidence is still pending due to MCP initialization failure.
