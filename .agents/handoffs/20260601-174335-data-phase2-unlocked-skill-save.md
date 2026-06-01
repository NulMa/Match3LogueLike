# Agent Handoff: data / phase2-unlocked-skill-save

Lane: data
Branch/worktree: agent/phase2-unlocked-skill-save / C:/Unity/Match3LogueLike
Files changed:
- `Assets/_Project/Scripts/Data/RunSaveData.cs`
- `Assets/_Project/Scripts/Roguelike/SaveManager.cs`
- `Assets/Tests/EditMode/SaveManagerPhase1SmokeTests.cs`
- `.agents/tasks/data-phase2-unlocked-skill-save.json`
- `.agents/evidence/20260601-174224-unity-mcp-tools.md`
- `.agents/evidence/20260601-174323-unity-mcp-editmode.md`

Behavior changed:
- `RunSaveData` now records reward-unlocked skills separately from starting/player skills.
- `SaveManager.Save()` persists `RunState.UnlockedSkills` and modifiers attached to those skills.
- `SaveManager.Load()` restores unlocked reward skills into `RunState` without adding them to `RunManager.PlayerSkills`.

Verification:
- [x] git status checked
- [x] path guard passed: `data-phase2-unlocked-skill-save`
- [x] architecture scan run
- [x] `dotnet build Match3.Data.csproj --no-restore`
- [x] `dotnet build Match3.Roguelike.csproj --no-restore`
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] Unity MCP tools/read_console checked
- [x] Unity MCP EditMode: `Match3.Tests.SaveManagerPhase1SmokeTests` 4/4 passed

Known risks:
- Save format is additive. Old saves without `UnlockedSkillNames` are guarded by a null check on load.

Required follow-up:
- None for this save/load regression.

Open questions:
- Whether reward-unlocked skills should eventually migrate into the main player skill list is a product/modeling decision; current combat/UI code already reads `RunState.UnlockedSkills`.

Suggested next owner:
- Verify owner for a broader save/load smoke when the next reward flow changes.
