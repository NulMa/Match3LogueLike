# Agent Handoff: core-remote-tests / phase2-remote-config-empty-cache-contract

Lane: core-remote-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Core/Remote/RemoteContentPipeline.cs`
- `Assets/Tests/EditMode/RemoteContentPipelineTests.cs`
- `.agents/tasks/phase2-remote-config-empty-cache-contract.json`
- `.agents/evidence/20260602-192804-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-remote-config-empty-cache-contract.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Valid empty RemoteConfig documents now replace cached remote config even when `RemoteConfigService.Apply` returns `0` applied values.
- Manifest cache safety now treats enabled RemoteConfig endpoints as safe when the endpoint succeeds from remote with zero applied values.
- SO override endpoints keep the existing cache-poison guard: remote documents that apply zero content still do not replace caches or cache manifests.
- Added direct fallback coverage proving an empty remote config replaces stale cached flags.
- Added manifest bootstrap coverage proving a remote manifest and zero-value remote config are cached together.
- No scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Verification:
- [x] `dotnet build Match3.Core.csproj --no-restore`
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] `powershell -NoProfile -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Core banned `FindObjectOfType` / runtime `Find` scan completed with no matches.
- [x] `git diff --check -- Assets/_Project/Scripts/Core/Remote/RemoteContentPipeline.cs Assets/Tests/EditMode/RemoteContentPipelineTests.cs Assets/Tests/EditMode/RemoteConfigServiceTests.cs`
- [ ] Unity MCP EditMode `RemoteConfigServiceTests`, `RemoteContentPipelineTests`, `RemoteDataServiceTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-192804-unity-mcp-stdio.md`).

Known risks:
- `RemoteConfigService.ApplyJson` is still a direct public API that validates only document version. Future Boot/Firebase wiring should prefer `RemoteContentPipeline` or add a compatibility-aware direct apply path.
