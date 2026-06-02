# Agent Handoff: roguelike-tests / phase2-itemdrop-weighted-picker-helper

Lane: roguelike-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Roguelike/ItemDropSystem.cs`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`
- `.agents/tasks/phase2-itemdrop-weighted-picker-helper.json`

Behavior changed:
- Added internal `WeightedPicker.PickWithoutReplacement<T>` for weighted non-replacement selection.
- `ItemDropSystem.PickModifiers` and `RelicDropSystem.PickRelicsSeeded` now use the shared helper.
- Public drop APIs and default weighting behavior are preserved.

Verification:
- [x] `dotnet build Match3.Roguelike.csproj --no-restore`
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] `git diff --check -- Assets/_Project/Scripts/Roguelike/ItemDropSystem.cs Assets/Tests/EditMode/ItemDropWeightTests.cs`
- [ ] Unity MCP EditMode `ItemDropWeightTests`: not completed because MCP stdio initialization is currently timing out in this session.

Known risks:
- Existing EditMode tests compile but still need a Unity EditMode runner pass after MCP recovers.
- `PickModifiersSeeded` remains shuffle-based because it is a deterministic rest-node path, not a weighted drop path.

Suggested next owner:
- Verify lane should rerun `ItemDropWeightTests` after MCP recovery.
