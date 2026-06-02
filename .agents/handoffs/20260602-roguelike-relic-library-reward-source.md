# Agent Handoff: roguelike-ui-tests / roguelike-relic-library-reward-source

Lane: roguelike-ui-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Roguelike/ItemDropSystem.cs`
- `Assets/_Project/Scripts/UI/GameFlowController.cs`
- `Assets/_Project/Scripts/UI/Map/NodeOverlayManager.cs`
- `Assets/Tests/EditMode/ItemDropWeightTests.cs`
- `Assets/Tests/PlayMode/RewardOverlayTests.cs`
- `Assets/Tests/PlayMode/ShopFlowSmokeTests.cs`
- `Assets/Tests/PlayMode/NodeOverlaySmokeTests.cs`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`
- `.agents/tasks/roguelike-relic-library-reward-source.json`

Behavior changed:
- `RelicDropSystem.ResolveRelicPool(RelicLibrary)` is now the single code path that falls back to `Resources.LoadAll<RelicData>("Relics")`.
- `GameFlowController` uses injected `_relicLibrary` for post-combat relic reward candidates.
- `NodeOverlayManager` uses injected `_relicLibrary` for event-node `GiveRandomRelic` outcomes and shop relic inventory.
- Null, owned, and cursed relic filtering remains in `RelicDropSystem.PickRelicsSeeded`.

Verification:
- [x] `dotnet build Match3.Roguelike.csproj --no-restore`
- [x] `dotnet build Match3.UI.csproj --no-restore`
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] `git diff --check`
- [x] `rg "Resources\\.LoadAll<RelicData>" Assets/_Project/Scripts` reports only the fallback in `ItemDropSystem.cs`.
- [x] Unity MCP PlayMode `RewardOverlayTests`, `ShopFlowSmokeTests`, `NodeOverlaySmokeTests`: 19/19 passed (`.agents/evidence/20260602-144830-unity-mcp-playmode.md`)
- [x] Unity MCP EditMode `ItemDropWeightTests`: 7/7 passed (`.agents/evidence/20260602-144908-unity-mcp-editmode.md`)
- [x] Unity MCP `read_console`: no compile errors observed; TMP font fallback warnings and known stdio disposed-object log appeared after tool calls, then console was cleared.

Known risks:
- No `RelicLibrary` asset, scene, prefab, package, or ProjectSettings edit was made. Runtime production still depends on Resources fallback until a single scene/data owner wires a real library asset.
- Shared workspace remains dirty from earlier June 2 board, combat, UI, docs, and evidence work; narrow path guards can report unrelated out-of-lane changes.

Suggested next owner:
- Data/scene owner to wire an actual `RelicLibrary` asset, or combat/design owner to decide whether boss shield should absorb non-skill damage paths.
