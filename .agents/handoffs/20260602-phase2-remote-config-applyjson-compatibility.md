# Agent Handoff: core-remote-tests / phase2-remote-config-applyjson-compatibility

Lane: core-remote-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Core/Remote/RemoteConfigService.cs`
- `Assets/Tests/EditMode/RemoteConfigServiceTests.cs`
- `.agents/tasks/phase2-remote-config-applyjson-compatibility.json`
- `.agents/evidence/20260602-193004-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-remote-config-applyjson-compatibility.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added `RemoteConfigService.ApplyJson(string json, RemoteContentCompatibilityPolicy compatibility)`.
- Existing `ApplyJson(string json)` behavior is preserved and delegates to the new overload with no compatibility policy.
- The compatibility-aware overload rejects schema-version and min-app incompatible documents without clearing existing config.
- Added `RemoteConfigServiceTests.ApplyJson_WithCompatibilityRejectsIncompatibleDocumentsAndKeepsExistingValues`.
- No scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Verification:
- [x] `dotnet build Match3.Core.csproj --no-restore`
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] `powershell -NoProfile -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Core banned `FindObjectOfType` / runtime `Find` scan completed with no matches.
- [x] `git diff --check -- Assets/_Project/Scripts/Core/Remote/RemoteContentPipeline.cs Assets/_Project/Scripts/Core/Remote/RemoteConfigService.cs Assets/Tests/EditMode/RemoteContentPipelineTests.cs Assets/Tests/EditMode/RemoteConfigServiceTests.cs`
- [ ] Unity MCP EditMode `RemoteConfigServiceTests`, `RemoteContentPipelineTests`, `RemoteDataServiceTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-193004-unity-mcp-stdio.md`).

Known risks:
- This provides a safe direct API for future Boot/Firebase wiring, but no package/settings/Boot integration was added in this code-only slice.
