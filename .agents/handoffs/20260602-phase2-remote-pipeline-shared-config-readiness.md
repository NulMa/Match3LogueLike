# Agent Handoff: core-remote-tests / phase2-remote-pipeline-shared-config-readiness

Lane: core-remote-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Core/Remote/RemoteContentPipeline.cs`
- `Assets/Tests/EditMode/RemoteContentPipelineTests.cs`
- `.agents/tasks/phase2-remote-pipeline-shared-config-readiness.json`
- `.agents/evidence/20260602-194254-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-remote-pipeline-shared-config-readiness.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- `RemoteContentPipeline` can now be constructed with no arguments and creates a default `RemoteDataService`.
- `RemoteContentPipeline` already created a default `SOOverrideSystem`; that null-safe construction path is now covered.
- Added `RemoteContentPipeline.RemoteConfig` so future Boot/Firebase wiring can use the pipeline-owned shared config instance and bind it to `AdManager.ConfigureRemoteConfig`.
- `ApplyAllAsync` continues to use `context.RemoteConfig` when explicitly provided, otherwise it updates the pipeline-owned config.
- No scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Tests added:
- `RemoteContentPipelineTests.ApplyAllAsync_WhenContextOmitsRemoteConfig_UpdatesPipelineRemoteConfig`
- `RemoteContentPipelineTests.Constructor_WithDefaultDependencies_AllowsEmptyApply`

Verification:
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] `dotnet build Match3.Core.csproj --no-restore`
- [x] `powershell -NoProfile -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Core banned `FindObjectOfType` / runtime `Find` scan completed with no matches.
- [x] `git diff --check -- Assets/_Project/Scripts/Core/Remote/RemoteContentPipeline.cs Assets/Tests/EditMode/RemoteContentPipelineTests.cs`
- [ ] Unity MCP EditMode `RemoteContentPipelineTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-194254-unity-mcp-stdio.md`).

Known risks:
- This is intentionally not full Boot wiring. Manifest URL configuration, Firebase/Addressables package integration, scene object ownership, and target SO population remain single-owner work.
- An initial parallel `dotnet build Match3.Core.csproj` attempt failed due an `obj/Debug/Match3.Core.dll` file lock while EditMode build was also running; the sequential rerun passed with 0 warnings and 0 errors.
