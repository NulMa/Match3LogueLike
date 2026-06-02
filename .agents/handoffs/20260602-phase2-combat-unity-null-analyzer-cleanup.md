# Agent Handoff: combat-tests / phase2-combat-unity-null-analyzer-cleanup

Lane: combat-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Combat/CombatManager.cs`
- `Assets/_Project/Scripts/Combat/Entity/EnemyEntity.cs`
- `.agents/tasks/phase2-combat-unity-null-analyzer-cleanup.json`
- `.agents/handoffs/20260602-phase2-combat-unity-null-analyzer-cleanup.md`
- `documents/dev/orpad-agent-board.md`
- `documents/dev/todo.md`

Behavior changed:
- Replaced UnityEngine.Object `?.` / `??` patterns in Combat with explicit `!= null` checks.
- `CombatSetup.PendingEnemy` now uses Unity null semantics before falling back to `_enemyData`.
- Enemy data lookups for boss shield regen, shield absorb, spawn tiles, skill gauge drain, bonus damage, heal-on-player-heal, poison reflect, revive, and heal-half-damage now use local explicit-null data variables.
- No intended gameplay behavior change; destroyed Unity object references are now treated as null instead of being selected by C# nullable sugar.

Verification:
- [x] `rg "_enemy\\.Data\\?\\.|_data\\?\\.|PendingEnemy \\?\\?|\\.Data\\?\\." Assets/_Project/Scripts/Combat/CombatManager.cs Assets/_Project/Scripts/Combat/Entity/EnemyEntity.cs` returned no matches.
- [x] `dotnet build Match3.Combat.csproj --no-restore`: passed with 0 warnings / 0 errors.
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`: passed with 0 warnings / 0 errors.
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [ ] Unity MCP PlayMode combat rerun: not completed because MCP stdio initialization currently times out (`.agents/evidence/20260602-172939-unity-mcp-stdio.md`).

Known risks:
- This is a static/analyzer cleanup slice. Runtime behavior should be equivalent except for safer destroyed-Unity-object fallback semantics.
