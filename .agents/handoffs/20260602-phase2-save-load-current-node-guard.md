# Agent Handoff: roguelike-tests / phase2-save-load-current-node-guard

Lane: roguelike-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Roguelike/SaveManager.cs`
- `Assets/Tests/EditMode/SaveManagerPhase1SmokeTests.cs`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`
- `.agents/tasks/phase2-save-load-current-node-guard.json`
- `.agents/evidence/20260602-162922-unity-mcp-stdio.md`

Behavior changed:
- `SaveManager.Load` now uses the clamped `RunManager.CurrentAct` when restoring the current node.
- Invalid negative current-node columns are ignored instead of indexing into the act map.
- Added EditMode coverage for out-of-range act restoration and invalid node column handling.

Verification:
- [x] `dotnet build Match3.Roguelike.csproj --no-restore`
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] `git diff --check`
- [ ] Unity MCP EditMode `SaveManagerPhase1SmokeTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-162922-unity-mcp-stdio.md`).

Known risks:
- EditMode runner evidence is pending until MCP recovers.
