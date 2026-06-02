# Agent Handoff: board-combat-ui-tests / phase2-color-flood-board-intervention

Lane: board-combat-ui-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Core/Events/GemConvertRequestEvent.cs`
- `Assets/_Project/Scripts/Data/EnemyActionType.cs`
- `Assets/_Project/Scripts/Combat/CombatManager.cs`
- `Assets/_Project/Scripts/Board/BoardController.cs`
- `Assets/_Project/Scripts/UI/Battle/EnemyHUDUI.cs`
- `Assets/Resources/localization/en.json`
- `Assets/Resources/localization/ko.json`
- `Assets/Tests/EditMode/LocalizationManagerRuntimeSmokeTests.cs`
- `Assets/Tests/PlayMode/BoardInterventionSmokeTests.cs`
- `Assets/Tests/PlayMode/CombatBoardInterventionEventTests.cs`
- `Assets/Tests/PlayMode/PlayerStatusPanelTests.cs`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`
- `.agents/tasks/phase2-color-flood-board-intervention.json`

Behavior changed:
- `EnemyActionType.FloodGemColor` is appended to avoid shifting existing serialized enum values.
- `CombatManager` emits `GemConvertRequestEvent` for `FloodGemColor`, using `Value` as the target `GemColor` and `SecondaryValue` as the conversion count, defaulting to one.
- `GemConvertRequestEvent` now carries `Count`.
- `BoardController` converts up to the requested number of normal, non-target-color gems through its existing EventBus subscription.
- `EnemyHUDUI` shows localized flood intent fallback text, count badge, intent color, and tooltip.
- `en` and `ko` localization JSON tables include the flood intent keys.

Verification:
- [x] `dotnet build Match3.Data.csproj --no-restore`
- [x] `dotnet build Match3.Core.csproj --no-restore`
- [x] `dotnet build Match3.Board.csproj --no-restore`
- [x] `dotnet build Match3.Combat.csproj --no-restore`
- [x] `dotnet build Match3.UI.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-localization-json.ps1`
- [x] Unity MCP PlayMode `BoardInterventionSmokeTests`, `CombatBoardInterventionEventTests`, `PlayerStatusPanelTests`: 18/18 succeeded (`.agents/evidence/20260602-142704-unity-mcp-playmode.md`)
- [x] Unity MCP EditMode `LocalizationManagerRuntimeSmokeTests`: 7/7 passed (`.agents/evidence/20260602-142815-unity-mcp-editmode.md`)
- [x] Unity MCP `read_console`: no compile errors observed; console cleared afterward.

Known risks:
- This is still a dirty shared workspace, so narrow path guards may report unrelated sibling-lane changes from earlier June 2 work.
- Act 2/3 enemy asset wiring is not included because ScriptableObject asset edits require a single owner.

Suggested next owner:
- Combat lane for boss shield phase routing (`EnemySpecialBehavior.BossShieldPhase`) as the next code-only Phase 2 task.
