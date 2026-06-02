# Agent Handoff: combat-tests / combat-boss-shield-phase-routing

Lane: combat-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Combat/Skill/SkillExecutor.cs`
- `Assets/_Project/Scripts/Combat/Entity/EnemyEntity.cs`
- `Assets/_Project/Scripts/Combat/CombatManager.cs`
- `Assets/Tests/PlayMode/SkillExecutorComputedSkillTests.cs`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`
- `.agents/tasks/combat-boss-shield-phase-routing.json`

Behavior changed:
- All `EnemyEntity.TakeDamage` damage now routes through `BossShieldPhase` when `EnemyEntity.BossShieldHp > 0`.
- `EnemyEntity.AbsorbBossShield` ignores non-positive damage and returns true only when the current damage packet breaks an active boss shield.
- Breaking a boss shield starts `EnemyData.BossChargeturns`, clamped to at least one turn.
- Overflow damage after shield break still damages boss HP.
- Skill damage, heal-attack damage, DOT ticks, thorns/counterattack, and gem-match damage now share the same boss shield absorption rule.
- `SkillExecutor` accepts an optional `afterEnemyHpDamage` callback. `CombatManager` passes `CheckBossPhaseTransition`, allowing multi-hit skills to initialize phase shields after one hit and route later hits through that shield.
- Lethal skill damage does not invoke the phase-transition callback after the enemy is dead.

Verification:
- [x] `dotnet build Match3.Combat.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] `git diff --check`
- [x] Unity MCP PlayMode `SkillExecutorComputedSkillTests`: 16/16 passed (`.agents/evidence/20260602-144004-unity-mcp-playmode.md`)
- [x] Unity MCP PlayMode `SkillExecutorComputedSkillTests`: 16/16 passed after all-damage routing (`.agents/evidence/20260602-145704-unity-mcp-playmode.md`)
- [x] Unity MCP `read_console`: no compile errors observed; test-runner/audio-listener/TMP font fallback warnings remained.

Known risks:
- Shared workspace remains dirty from earlier June 2 board/UI/docs work, so narrow path guard can fail on unrelated high-conflict files such as `ProjectSettings/EditorSettings.asset`.

Suggested next owner:
- Board/Combat lane for the next code-only enemy board intervention, or Data/UI lane for low-conflict shop/reward economy code paths without asset edits.
