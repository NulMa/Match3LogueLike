# Agent Handoff: combat-tests / phase2-combat-player-debuff-event-contracts

Lane: combat-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/Tests/PlayMode/CombatPlayerDebuffEventTests.cs`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`
- `.agents/tasks/phase2-combat-player-debuff-event-contracts.json`
- `.agents/evidence/20260602-161302-unity-mcp-stdio.md`

Behavior changed:
- No production behavior changed in this slice.
- Added PlayMode contract tests for `PoisonAttack`, `WeakenAttack`, `WeakenPlayer`, and `IncreaseSkillCost`.
- The tests assert the authoritative `PlayerStatusChangedEvent` snapshots and player-facing `StatusEffectEvent` where the production contract already emits one.

Verification:
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] `git diff --check`
- [ ] Unity MCP PlayMode `CombatPlayerDebuffEventTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-161302-unity-mcp-stdio.md`).

Known risks:
- Test runner evidence is pending until MCP recovers.
