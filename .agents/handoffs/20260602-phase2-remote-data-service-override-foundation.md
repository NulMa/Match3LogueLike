# Agent Handoff: core-remote-tests / phase2-remote-data-service-override-foundation

Lane: core-remote-tests
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/_Project/Scripts/Core/Remote/RemoteDataService.cs`
- `Assets/_Project/Scripts/Core/Remote/RemoteConfigService.cs`
- `Assets/_Project/Scripts/Core/Remote/SOOverrideSystem.cs`
- `Assets/_Project/Scripts/Core/Remote/RemoteContentPipeline.cs`
- `Assets/Tests/EditMode/RemoteDataServiceTests.cs`
- `Assets/Tests/EditMode/RemoteConfigServiceTests.cs`
- `Assets/Tests/EditMode/RemoteContentPipelineTests.cs`
- `.agents/tasks/phase2-remote-data-service-override-foundation.json`
- `.agents/evidence/20260602-171552-unity-mcp-stdio.md`
- Unity-generated `.meta` files for the new Core/Remote scripts and Remote EditMode tests.
- `documents/dev/todo.md`
- `documents/dev/orpad-agent-board.md`

Behavior changed:
- Added `RemoteDataService` with explicit priority: valid remote JSON, then valid local cache, then default value.
- Added `PlayerPrefsRemoteDataCache` plus injectable cache/fetch delegates for deterministic tests.
- Added `RemoteConfigService` for SDK-free feature flags and typed int/float/string remote config values with local default fallback.
- Added `SOOverrideSystem` for runtime `EnemyData`, `SkillData`, `RelicData`, `ShopConfig`, `ModifierDropConfig`, and `RelicDropConfig` balance overrides without mutating `.asset` files.
- Added `RemoteContentPipeline` as the code-only bootstrap boundary over the service/config/override layer.
- Pipeline DTOs cover `RemoteContentManifest`, endpoint enable/url/cache keys, runtime target context, per-document apply results, total applied count, and aggregate error state.
- `ApplyAllAsync` applies documents in deterministic order: RemoteConfig, Enemy, Skill, Relic, Shop, Drop.
- Disabled endpoints and null targets are no-op results, partial document failures do not stop later documents, and cancellation propagates.
- `RemoteConfigService.ApplyJson` / `Apply` now reject documents without `version` and replace the previous key set when a new version is applied, preventing stale omitted keys from surviving rollback/update payloads.
- Pipeline fetches do not write remote JSON to cache until the document applies at least one runtime change, so valid-but-ineffective payloads do not replace a known-good cache entry.
- Added `RemoteContentCompatibilityPolicy`; remote documents may declare `schemaVersion` and `minAppVersion`, and pipeline validation rejects incompatible remote payloads before they can apply or replace cache.
- Enemy overrides map by `EnemyData.name` or `EnemyName`, currently covering `BaseHp` and `GoldDrop`.
- Skill overrides map by `SkillData.name` or `SkillName`, covering scalar combat values and gem weight bonus only.
- `ResourceCost[]`, rarity, category, icon, names, descriptions, and modifier pools are intentionally not remote-overridden yet.
- Relic overrides map by `RelicData.name` or `RelicName`, covering `Value`, selected `SecondaryValue`, and `TargetColor` only when safe for the relic `EffectType`.
- Relic `SecondaryValue` is open only for `SwapCarryover` and `SkillHpCost`; cursed HP penalty fields remain closed to remote JSON until a dedicated bounded schema is added.
- Shop overrides cover prices, potion heal percent, and shop item counts with clamping.
- Drop config overrides cover modifier/relic choice counts, weights, and tag bonus with clamping.
- Added EditMode tests for remote success caching, cache fallback, default fallback, matched-only enemy/skill/relic override, omitted-field preservation, invalid-value clamping, typed remote config values, missing-key defaults, invalid config JSON preservation, config document validation, null target no-op, and override behavior.
- Added EditMode tests for single-document pipeline apply, full `ApplyAllAsync` ordering/aggregation, disabled endpoint skip, null-target no-op, partial failure continuation, cache fallback, default fallback, remote config version validation, and cancellation propagation.
- Added hardening coverage for remote config version rejection, config key replacement, opt-out remote cache writes, enemy field-level apply counts, and no-cache-poison behavior when a remote enemy payload only contains unknown ids.
- Added compatibility coverage for schema-version mismatch and minimum-app-version fallback to cache.

Verification:
- [x] Temporary linked SDK compile for `RemoteDataService.cs`, `RemoteConfigService.cs`, `SOOverrideSystem.cs`, and `RemoteContentPipeline.cs`.
- [x] Temporary linked SDK compile for `RemoteDataServiceTests.cs`, `RemoteConfigServiceTests.cs`, and `RemoteContentPipelineTests.cs`.
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] `dotnet build Match3.UI.csproj --no-restore`
- [x] `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- [x] Reran temp linked SDK compile, `dotnet build Match3.Core.csproj --no-restore`, and `dotnet build Match3.Tests.EditMode.csproj --no-restore` after remote hardening fixes.
- [x] `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-localization-json.ps1`
- [x] `rg "FindObjectOfType|\\.Find\\(" Assets/_Project/Scripts/Core Assets/_Project/Scripts/UI` returned no matches.
- [x] `git diff --check`
- [ ] Unity MCP EditMode `RemoteDataServiceTests`, `RemoteConfigServiceTests`, and `RemoteContentPipelineTests`: not completed because MCP stdio initialization timed out (`.agents/evidence/20260602-171552-unity-mcp-stdio.md`).

Known risks:
- Unity-generated `.csproj` files do not list the newly added files until Unity refreshes the project, so normal dotnet project builds do not prove this slice by themselves.
- No Addressables/Firebase/Boot wiring was added; those require package, settings, scene, or asset ownership.
- `RemoteContentPipeline` is intentionally SDK-free; Addressables/Firebase/Boot owners should supply manifest endpoints and cache keys rather than adding package dependencies in this lane.
- Unity-generated `.meta` files are now present for the new Core/Remote scripts and Remote EditMode tests; Unity test execution is still pending because MCP stdio cannot initialize.
- Remote ids currently map by `EnemyData.name` or `EnemyName` because adding stable serialized ids to SO assets is a separate high-conflict data migration.
- Skill and relic ids likewise map by SO `name` or display name until stable ids are added by a data owner.
- Large positive shop choice counts are allowed because current UI paths already cap by available pools; visual/layout tuning remains a separate UI verification concern after Boot wiring.
