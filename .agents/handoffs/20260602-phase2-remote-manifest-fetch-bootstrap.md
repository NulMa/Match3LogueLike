# Agent Handoff: core-remote-tests / phase2-remote-manifest-fetch-bootstrap

Lane: core-remote-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Core/Remote/RemoteContentPipeline.cs`
- `Assets/Tests/EditMode/RemoteContentPipelineTests.cs`
- `.agents/tasks/phase2-remote-manifest-fetch-bootstrap.json`
- `.agents/evidence/20260602-183208-unity-mcp-stdio.md`
- `.agents/evidence/20260602-183452-unity-mcp-stdio.md`
- `.agents/evidence/20260602-184119-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-remote-manifest-fetch-bootstrap.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added `RemoteContentManifestBootstrapResult` to preserve manifest source/error plus existing content apply aggregate.
- Added `RemoteContentPipeline.ApplyAllAsync(string manifestRemoteUrl, string manifestCacheKey, RemoteContentRuntimeContext, ...)`.
- Kept `ApplyManifestAsync(...)` as a compatibility wrapper over the new overload.
- Manifest fetch now uses `RemoteDataService` remote -> cache -> default fallback with `RemoteContentManifestService` validation.
- Remote manifest JSON is not cached immediately. It is stored only when fetched from remote and the delegated content apply has no errors.
- Remote manifest JSON is also withheld when an enabled endpoint fetched remote JSON but applied zero changes, because that endpoint payload would not be cached for later offline fallback.
- Invalid remote manifests can fall back to cached manifests.
- Invalid manifest without remote/cache/default fallback skips endpoint document fetches.
- Manifest bootstrap preserves detailed `RemoteContentManifestService` validation errors, such as missing `version`, in `RemoteContentManifestBootstrapResult.ManifestError`.
- Added EditMode tests for remote manifest fetch/apply, cache fallback, no-valid-manifest skip, clean-apply manifest cache write, content-error cache preservation, and cancellation propagation.

Verification:
- [x] `dotnet build Match3.Core.csproj --no-restore`
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] Targeted scan for remote manifest bootstrap symbols and banned API patterns completed.
- [ ] Unity MCP EditMode `RemoteContentPipelineTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-184119-unity-mcp-stdio.md`).

Known risks:
- This is still package-free/bootstrap-free infrastructure. It does not wire Boot, Firebase, Addressables, scenes, packages, or assets.
- Remote content IDs still map by existing SO names/display names; stable serialized IDs remain a later data-owner task.
