# Agent Handoff: combat-tests / phase2-enemy-special-behavior-act2-residual-contracts

Lane: combat-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/Tests/PlayMode/EnemySpecialBehaviorTests.cs`
- `.agents/tasks/phase2-enemy-special-behavior-act2-residual-contracts.json`
- `.agents/handoffs/20260602-phase2-enemy-special-behavior-act2-residual-contracts.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior covered:
- Added tests-only coverage for `SelfHealUnblockedDmg`.
- Added tests-only coverage for `HealWithPlayerHeal`.
- Added tests-only coverage for `BonusDmgVsShield`.
- Added tests-only coverage for `PoisonReflectOnHit`.
- Added deterministic in-memory `EnemyData.BonusDmgMultiplier` setup in the existing helper.
- No combat production code, scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Verification:
- [x] `dotnet build Match3.Combat.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -NoProfile -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Targeted scan for the four behavior contracts completed.
- [x] `git diff --check -- Assets/Tests/PlayMode/EnemySpecialBehaviorTests.cs Assets/_Project/Scripts/Combat/CombatManager.cs`
- [ ] Unity MCP PlayMode `EnemySpecialBehaviorTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-184706-unity-mcp-stdio.md`).

Known risks:
- This is contract coverage only. New authored `EnemyData` assets remain a single-owner content/data follow-up.
