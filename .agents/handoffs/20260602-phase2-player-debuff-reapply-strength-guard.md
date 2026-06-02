# Agent Handoff: combat-tests / phase2-player-debuff-reapply-strength-guard

Lane: combat-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Combat/Entity/PlayerEntity.cs`
- `Assets/Tests/PlayMode/CombatPlayerDebuffEventTests.cs`
- `.agents/tasks/phase2-player-debuff-reapply-strength-guard.json`
- `.agents/handoffs/20260602-phase2-player-debuff-reapply-strength-guard.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- `PlayerEntity.ApplyEnemyWeakness` now preserves the stronger weakness percent on reapply.
- Weakness duration now extends additively on reapply, matching the enemy-side weakness contract.
- Added direct tests for weaker reapply preserving stronger weakness and stronger reapply upgrading weakness.
- Added a regression that existing skill-cost reapply behavior preserves stronger/longer debuffs.

Verification:
- [x] `dotnet build Match3.Combat.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -NoProfile -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Combat banned Find API scan completed with no matches.
- [x] `git diff --check -- Assets/_Project/Scripts/Combat/Entity/PlayerEntity.cs Assets/Tests/PlayMode/CombatPlayerDebuffEventTests.cs`
- [ ] Unity MCP PlayMode `CombatPlayerDebuffEventTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-185628-unity-mcp-stdio.md`).

Known risks:
- This is a code/test contract fix. New enemy tuning still needs data ownership.
