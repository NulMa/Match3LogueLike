# Agent Handoff: Phase 2 Board Special Combo Coverage

Lane: board-tests
Branch/worktree: phase2/board-special-combo-coverage / C:/Unity/Match3LogueLike

Files changed:
- Assets/_Project/Scripts/Board/BoardController.cs
- Assets/Tests/PlayMode/BoardSpecialComboSmokeTests.cs
- .agents/tasks/phase2-board-special-combo-coverage.json
- .agents/evidence/20260601-160640-unity-mcp-playmode.md

Behavior changed:
- Replaced stale `TODO Phase 2` wording with an explicit comment for the implemented special-combo set:
  - rainbow + rainbow
  - rainbow + cross
  - cross + cross
- Added regression coverage for:
  - Cross + Rainbow argument order.
  - Same-cross combo behavior clearing rows and columns from both post-swap positions.
- No runtime board behavior was changed.

Verification:
- [x] path guard: `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-agent-paths.ps1 -Task phase2-board-special-combo-coverage`
  - Result: passed.
- [x] build: `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
  - Result: passed, 0 warnings, 0 errors.
- [x] architecture scan: `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
  - Result: no new failure; existing `Update` method locations only.
- [x] Unity MCP PlayMode: `powershell -ExecutionPolicy Bypass -File .agents/scripts/run-mcp-playmode-tests.ps1 -TestNames Match3.Tests.BoardSpecialComboSmokeTests`
  - Result: 6/6 passed.
  - Evidence: `.agents/evidence/20260601-160640-unity-mcp-playmode.md`

Console notes:
- No gameplay/runtime errors observed in `read_console`.
- Existing warnings remain for missing audio listener in some test scenes and TMP Korean glyph fallback in `NameText`.

Open questions:
- None for the currently implemented special gem set. New Phase 2 blocker/enemy-created tile types should get separate board-rule tests.
