# Agent Handoff: core-remote-tests / phase2-remote-manifest-json-validation

Lane: core-remote-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Core/Remote/RemoteContentPipeline.cs`
- `Assets/Tests/EditMode/RemoteContentPipelineTests.cs`
- `.agents/tasks/phase2-remote-manifest-json-validation.json`
- `.agents/evidence/20260602-173459-unity-mcp-stdio.md`
- `.agents/handoffs/20260602-phase2-remote-manifest-json-validation.md`
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added JSON field metadata for `RemoteContentManifest` and `RemoteContentEndpoint`.
- Added `RemoteContentManifestService` to parse remote manifest JSON into the existing pipeline manifest DTO.
- Manifest JSON now requires `version`.
- Manifest validation reuses `RemoteContentCompatibilityPolicy` for `schemaVersion` and `minAppVersion`.
- Enabled endpoints require both `remoteUrl` and `cacheKey`.
- Disabled endpoints may omit URL and cache key.
- Duplicate cache keys across enabled endpoints are rejected.
- Direct code-created `RemoteContentManifest` values remain accepted by `RemoteContentPipeline.ApplyAllAsync`; validation is an explicit parser/service boundary for deployed JSON.

Verification:
- [x] `dotnet build Match3.Core.csproj --no-restore`
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] Temporary linked SDK compile for `RemoteContentPipelineTests.cs`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [ ] Unity MCP EditMode `RemoteContentPipelineTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-173459-unity-mcp-stdio.md`).

Known risks:
- This does not wire Boot, Addressables, Firebase, Remote Config, or scene startup. Those remain high-conflict package/settings/scene ownership tasks.
- Manifest endpoint names currently match the existing Phase 2 pipeline documents only: RemoteConfig, Enemy, Skill, Relic, Shop, and Drop.
- Unity-generated project builds passed after retry; one earlier parallel EditMode build failed only because another build held the Core output DLL lock.
