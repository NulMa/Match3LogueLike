using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Match3.Data;
using Newtonsoft.Json;

namespace Match3.Core.Remote
{
    public readonly struct RemoteApplyResult
    {
        public RemoteApplyResult(RemoteDataSource source, int appliedCount, string error)
        {
            Source = source;
            AppliedCount = appliedCount;
            Error = error;
        }

        public RemoteDataSource Source { get; }
        public int AppliedCount { get; }
        public string Error { get; }
        public bool Applied => AppliedCount > 0;
    }

    public sealed class RemoteContentEndpoint
    {
        [JsonProperty("enabled")]
        public bool Enabled = true;

        [JsonProperty("remoteUrl")]
        public string RemoteUrl;

        [JsonProperty("cacheKey")]
        public string CacheKey;
    }

    public sealed class RemoteContentManifest
    {
        [JsonProperty("version")]
        public string Version;

        [JsonProperty("schemaVersion")]
        public int? SchemaVersion;

        [JsonProperty("minAppVersion")]
        public string MinAppVersion;

        [JsonProperty("remoteConfig")]
        public RemoteContentEndpoint RemoteConfig;

        [JsonProperty("enemyBalance")]
        public RemoteContentEndpoint EnemyBalance;

        [JsonProperty("skillBalance")]
        public RemoteContentEndpoint SkillBalance;

        [JsonProperty("relicBalance")]
        public RemoteContentEndpoint RelicBalance;

        [JsonProperty("shopConfig")]
        public RemoteContentEndpoint ShopConfig;

        [JsonProperty("dropConfig")]
        public RemoteContentEndpoint DropConfig;
    }

    public sealed class RemoteContentRuntimeContext
    {
        public RemoteConfigService RemoteConfig;
        public IEnumerable<EnemyData> Enemies;
        public IEnumerable<SkillData> Skills;
        public IEnumerable<RelicData> Relics;
        public ShopConfig ShopConfig;
        public ModifierDropConfig ModifierDropConfig;
        public RelicDropConfig RelicDropConfig;
    }

    public readonly struct RemoteContentBootstrapResult
    {
        public RemoteContentBootstrapResult(
            RemoteApplyResult remoteConfig,
            RemoteApplyResult enemyBalance,
            RemoteApplyResult skillBalance,
            RemoteApplyResult relicBalance,
            RemoteApplyResult shopConfig,
            RemoteApplyResult dropConfig)
        {
            RemoteConfig = remoteConfig;
            EnemyBalance = enemyBalance;
            SkillBalance = skillBalance;
            RelicBalance = relicBalance;
            ShopConfig = shopConfig;
            DropConfig = dropConfig;
        }

        public RemoteApplyResult RemoteConfig { get; }
        public RemoteApplyResult EnemyBalance { get; }
        public RemoteApplyResult SkillBalance { get; }
        public RemoteApplyResult RelicBalance { get; }
        public RemoteApplyResult ShopConfig { get; }
        public RemoteApplyResult DropConfig { get; }

        public int TotalAppliedCount =>
            RemoteConfig.AppliedCount
            + EnemyBalance.AppliedCount
            + SkillBalance.AppliedCount
            + RelicBalance.AppliedCount
            + ShopConfig.AppliedCount
            + DropConfig.AppliedCount;

        public bool HasErrors =>
            HasError(RemoteConfig)
            || HasError(EnemyBalance)
            || HasError(SkillBalance)
            || HasError(RelicBalance)
            || HasError(ShopConfig)
            || HasError(DropConfig);

        private static bool HasError(RemoteApplyResult result)
        {
            return !string.IsNullOrWhiteSpace(result.Error);
        }
    }

    public readonly struct RemoteContentManifestBootstrapResult
    {
        public RemoteContentManifestBootstrapResult(
            RemoteDataSource manifestSource,
            string manifestError,
            RemoteContentManifest manifest,
            RemoteContentBootstrapResult content)
        {
            ManifestSource = manifestSource;
            ManifestError = manifestError;
            Manifest = manifest;
            Content = content;
        }

        public RemoteDataSource ManifestSource { get; }
        public string ManifestError { get; }
        public RemoteContentManifest Manifest { get; }
        public RemoteContentBootstrapResult Content { get; }
        public int TotalAppliedCount => Content.TotalAppliedCount;
        public bool HasErrors => !string.IsNullOrWhiteSpace(ManifestError) || Content.HasErrors;
    }

    public sealed class RemoteContentPipeline
    {
        private readonly RemoteDataService _remoteData;
        private readonly SOOverrideSystem _overrides;
        private readonly RemoteConfigService _remoteConfig;
        private readonly RemoteContentCompatibilityPolicy _compatibility;

        public RemoteContentPipeline(
            RemoteDataService remoteData = null,
            SOOverrideSystem overrides = null,
            RemoteConfigService remoteConfig = null,
            RemoteContentCompatibilityPolicy compatibility = null)
        {
            _remoteData = remoteData ?? new RemoteDataService();
            _overrides = overrides ?? new SOOverrideSystem();
            _remoteConfig = remoteConfig ?? new RemoteConfigService();
            _compatibility = compatibility ?? new RemoteContentCompatibilityPolicy();
        }

        public RemoteConfigService RemoteConfig => _remoteConfig;

        public async Task<RemoteContentBootstrapResult> ApplyAllAsync(
            RemoteContentManifest manifest,
            RemoteContentRuntimeContext context,
            CancellationToken cancellationToken = default)
        {
            manifest = manifest ?? new RemoteContentManifest();
            context = context ?? new RemoteContentRuntimeContext();

            RemoteApplyResult remoteConfig = await ApplyRemoteConfigEndpointAsync(
                manifest.RemoteConfig,
                context.RemoteConfig ?? _remoteConfig,
                cancellationToken);
            RemoteApplyResult enemyBalance = await ApplyEnemyBalanceEndpointAsync(
                manifest.EnemyBalance,
                context.Enemies,
                cancellationToken);
            RemoteApplyResult skillBalance = await ApplySkillBalanceEndpointAsync(
                manifest.SkillBalance,
                context.Skills,
                cancellationToken);
            RemoteApplyResult relicBalance = await ApplyRelicBalanceEndpointAsync(
                manifest.RelicBalance,
                context.Relics,
                cancellationToken);
            RemoteApplyResult shopConfig = await ApplyShopConfigEndpointAsync(
                manifest.ShopConfig,
                context.ShopConfig,
                cancellationToken);
            RemoteApplyResult dropConfig = await ApplyDropConfigEndpointAsync(
                manifest.DropConfig,
                context.ModifierDropConfig,
                context.RelicDropConfig,
                cancellationToken);

            return new RemoteContentBootstrapResult(
                remoteConfig,
                enemyBalance,
                skillBalance,
                relicBalance,
                shopConfig,
                dropConfig);
        }

        public async Task<RemoteContentManifestBootstrapResult> ApplyManifestAsync(
            string manifestRemoteUrl,
            string manifestCacheKey,
            RemoteContentRuntimeContext context,
            RemoteContentManifest defaultManifest = null,
            CancellationToken cancellationToken = default)
        {
            return await ApplyAllAsync(
                manifestRemoteUrl,
                manifestCacheKey,
                context,
                defaultManifest,
                cancellationToken);
        }

        public async Task<RemoteContentManifestBootstrapResult> ApplyAllAsync(
            string manifestRemoteUrl,
            string manifestCacheKey,
            RemoteContentRuntimeContext context,
            RemoteContentManifest defaultManifest = null,
            CancellationToken cancellationToken = default)
        {
            var manifestService = new RemoteContentManifestService(_compatibility);
            string validationError = null;
            var manifestResult = await _remoteData.FetchAsync(
                manifestRemoteUrl,
                manifestCacheKey,
                defaultManifest,
                cancellationToken,
                manifest =>
                {
                    bool valid = manifestService.IsValid(manifest, out string error);
                    if (!valid)
                    {
                        validationError = error;
                    }

                    return valid;
                },
                cacheRemoteResult: false);

            string manifestError = null;
            bool isManifestValid = manifestResult.Value != null
                && manifestService.IsValid(manifestResult.Value, out manifestError);
            if (!isManifestValid)
            {
                string error = string.IsNullOrWhiteSpace(manifestResult.Error)
                    ? (manifestError ?? validationError)
                    : (validationError ?? manifestResult.Error);
                return new RemoteContentManifestBootstrapResult(
                    manifestResult.Source,
                    error,
                    null,
                    EmptyBootstrapResult);
            }

            RemoteContentBootstrapResult content = await ApplyAllAsync(
                manifestResult.Value,
                context,
                cancellationToken);
            if (manifestResult.Source == RemoteDataSource.Remote
                && IsManifestCacheSafe(manifestResult.Value, content))
            {
                _remoteData.StoreCacheJson(manifestCacheKey, manifestResult.Json);
            }

            return new RemoteContentManifestBootstrapResult(
                manifestResult.Source,
                manifestResult.Error,
                manifestResult.Value,
                content);
        }

        public async Task<RemoteApplyResult> ApplyRemoteConfigAsync(
            string remoteUrl,
            string cacheKey,
            CancellationToken cancellationToken = default)
        {
            return await ApplyRemoteConfigAsync(remoteUrl, cacheKey, _remoteConfig, cancellationToken);
        }

        public async Task<RemoteApplyResult> ApplyEnemyBalanceAsync(
            string remoteUrl,
            string cacheKey,
            IEnumerable<EnemyData> enemies,
            CancellationToken cancellationToken = default)
        {
            var result = await FetchAsync(
                remoteUrl,
                cacheKey,
                new EnemyBalanceOverrideDocument(),
                IsValidEnemyOverrideDocument,
                cancellationToken);
            int applied = result.HasValue ? _overrides.ApplyEnemyOverrides(result.Value, enemies) : 0;
            return BuildApplyResult(cacheKey, result, applied);
        }

        public async Task<RemoteApplyResult> ApplySkillBalanceAsync(
            string remoteUrl,
            string cacheKey,
            IEnumerable<SkillData> skills,
            CancellationToken cancellationToken = default)
        {
            var result = await FetchAsync(
                remoteUrl,
                cacheKey,
                new SkillBalanceOverrideDocument(),
                IsValidSkillOverrideDocument,
                cancellationToken);
            int applied = result.HasValue ? _overrides.ApplySkillOverrides(result.Value, skills) : 0;
            return BuildApplyResult(cacheKey, result, applied);
        }

        public async Task<RemoteApplyResult> ApplyRelicBalanceAsync(
            string remoteUrl,
            string cacheKey,
            IEnumerable<RelicData> relics,
            CancellationToken cancellationToken = default)
        {
            var result = await FetchAsync(
                remoteUrl,
                cacheKey,
                new RelicBalanceOverrideDocument(),
                IsValidRelicOverrideDocument,
                cancellationToken);
            int applied = result.HasValue ? _overrides.ApplyRelicOverrides(result.Value, relics) : 0;
            return BuildApplyResult(cacheKey, result, applied);
        }

        public async Task<RemoteApplyResult> ApplyShopConfigAsync(
            string remoteUrl,
            string cacheKey,
            ShopConfig config,
            CancellationToken cancellationToken = default)
        {
            var result = await FetchAsync(
                remoteUrl,
                cacheKey,
                new ShopConfigOverrideDocument(),
                IsValidShopConfigOverrideDocument,
                cancellationToken);
            int applied = result.HasValue ? _overrides.ApplyShopConfigOverride(result.Value, config) : 0;
            return BuildApplyResult(cacheKey, result, applied);
        }

        public async Task<RemoteApplyResult> ApplyDropConfigAsync(
            string remoteUrl,
            string cacheKey,
            ModifierDropConfig modifierConfig,
            RelicDropConfig relicConfig,
            CancellationToken cancellationToken = default)
        {
            var result = await FetchAsync(
                remoteUrl,
                cacheKey,
                new DropConfigOverrideDocument(),
                IsValidDropConfigOverrideDocument,
                cancellationToken);
            int applied = result.HasValue
                ? _overrides.ApplyDropConfigOverride(result.Value, modifierConfig, relicConfig)
                : 0;
            return BuildApplyResult(cacheKey, result, applied);
        }

        private Task<RemoteDataResult<T>> FetchAsync<T>(
            string remoteUrl,
            string cacheKey,
            T defaultValue,
            System.Func<T, bool> validate,
            CancellationToken cancellationToken)
        {
            return _remoteData.FetchAsync(
                remoteUrl,
                cacheKey,
                defaultValue,
                cancellationToken,
                validate,
                cacheRemoteResult: false);
        }

        private async Task<RemoteApplyResult> ApplyRemoteConfigAsync(
            string remoteUrl,
            string cacheKey,
            RemoteConfigService remoteConfig,
            CancellationToken cancellationToken)
        {
            var result = await FetchAsync(
                remoteUrl,
                cacheKey,
                new RemoteConfigDocument(),
                IsValidRemoteConfigDocument,
                cancellationToken);
            int applied = result.HasValue && remoteConfig != null ? remoteConfig.Apply(result.Value) : 0;
            if (result.Source == RemoteDataSource.Remote && applied == 0)
            {
                _remoteData.StoreCacheJson(cacheKey, result.Json);
            }

            return BuildApplyResult(cacheKey, result, applied);
        }

        private RemoteApplyResult BuildApplyResult<T>(
            string cacheKey,
            RemoteDataResult<T> result,
            int appliedCount)
        {
            if (result.Source == RemoteDataSource.Remote && appliedCount > 0)
            {
                _remoteData.StoreCacheJson(cacheKey, result.Json);
            }

            return new RemoteApplyResult(result.Source, appliedCount, result.Error);
        }

        private Task<RemoteApplyResult> ApplyRemoteConfigEndpointAsync(
            RemoteContentEndpoint endpoint,
            RemoteConfigService remoteConfig,
            CancellationToken cancellationToken)
        {
            return IsEndpointEnabled(endpoint)
                ? ApplyRemoteConfigAsync(endpoint.RemoteUrl, endpoint.CacheKey, remoteConfig, cancellationToken)
                : Task.FromResult(Skipped);
        }

        private Task<RemoteApplyResult> ApplyEnemyBalanceEndpointAsync(
            RemoteContentEndpoint endpoint,
            IEnumerable<EnemyData> enemies,
            CancellationToken cancellationToken)
        {
            return IsEndpointEnabled(endpoint)
                ? ApplyEnemyBalanceAsync(endpoint.RemoteUrl, endpoint.CacheKey, enemies, cancellationToken)
                : Task.FromResult(Skipped);
        }

        private Task<RemoteApplyResult> ApplySkillBalanceEndpointAsync(
            RemoteContentEndpoint endpoint,
            IEnumerable<SkillData> skills,
            CancellationToken cancellationToken)
        {
            return IsEndpointEnabled(endpoint)
                ? ApplySkillBalanceAsync(endpoint.RemoteUrl, endpoint.CacheKey, skills, cancellationToken)
                : Task.FromResult(Skipped);
        }

        private Task<RemoteApplyResult> ApplyRelicBalanceEndpointAsync(
            RemoteContentEndpoint endpoint,
            IEnumerable<RelicData> relics,
            CancellationToken cancellationToken)
        {
            return IsEndpointEnabled(endpoint)
                ? ApplyRelicBalanceAsync(endpoint.RemoteUrl, endpoint.CacheKey, relics, cancellationToken)
                : Task.FromResult(Skipped);
        }

        private Task<RemoteApplyResult> ApplyShopConfigEndpointAsync(
            RemoteContentEndpoint endpoint,
            ShopConfig config,
            CancellationToken cancellationToken)
        {
            return IsEndpointEnabled(endpoint)
                ? ApplyShopConfigAsync(endpoint.RemoteUrl, endpoint.CacheKey, config, cancellationToken)
                : Task.FromResult(Skipped);
        }

        private Task<RemoteApplyResult> ApplyDropConfigEndpointAsync(
            RemoteContentEndpoint endpoint,
            ModifierDropConfig modifierConfig,
            RelicDropConfig relicConfig,
            CancellationToken cancellationToken)
        {
            return IsEndpointEnabled(endpoint)
                ? ApplyDropConfigAsync(endpoint.RemoteUrl, endpoint.CacheKey, modifierConfig, relicConfig, cancellationToken)
                : Task.FromResult(Skipped);
        }

        private static bool IsEndpointEnabled(RemoteContentEndpoint endpoint)
        {
            return endpoint != null && endpoint.Enabled;
        }

        private static bool IsManifestCacheSafe(RemoteContentManifest manifest, RemoteContentBootstrapResult content)
        {
            return !content.HasErrors
                && IsRemoteConfigEndpointCacheSafe(manifest.RemoteConfig, content.RemoteConfig)
                && IsEndpointCacheSafe(manifest.EnemyBalance, content.EnemyBalance)
                && IsEndpointCacheSafe(manifest.SkillBalance, content.SkillBalance)
                && IsEndpointCacheSafe(manifest.RelicBalance, content.RelicBalance)
                && IsEndpointCacheSafe(manifest.ShopConfig, content.ShopConfig)
                && IsEndpointCacheSafe(manifest.DropConfig, content.DropConfig);
        }

        private static bool IsRemoteConfigEndpointCacheSafe(RemoteContentEndpoint endpoint, RemoteApplyResult result)
        {
            if (!IsEndpointEnabled(endpoint))
            {
                return true;
            }

            return result.Source == RemoteDataSource.Remote
                || result.Source == RemoteDataSource.Cache;
        }

        private static bool IsEndpointCacheSafe(RemoteContentEndpoint endpoint, RemoteApplyResult result)
        {
            if (!IsEndpointEnabled(endpoint))
            {
                return true;
            }

            if (result.Source == RemoteDataSource.Cache)
            {
                return true;
            }

            return result.Source == RemoteDataSource.Remote && result.AppliedCount > 0;
        }

        private static RemoteApplyResult Skipped => new RemoteApplyResult(RemoteDataSource.None, 0, null);

        private static RemoteContentBootstrapResult EmptyBootstrapResult => new RemoteContentBootstrapResult(
            Skipped,
            Skipped,
            Skipped,
            Skipped,
            Skipped,
            Skipped);

        private bool IsValidRemoteConfigDocument(RemoteConfigDocument document)
        {
            return RemoteConfigService.IsValidDocument(document)
                && _compatibility.IsCompatible(document.SchemaVersion, document.MinAppVersion);
        }

        private bool IsValidEnemyOverrideDocument(EnemyBalanceOverrideDocument document)
        {
            return SOOverrideSystem.IsValidEnemyOverrideDocument(document)
                && _compatibility.IsCompatible(document.SchemaVersion, document.MinAppVersion);
        }

        private bool IsValidSkillOverrideDocument(SkillBalanceOverrideDocument document)
        {
            return SOOverrideSystem.IsValidSkillOverrideDocument(document)
                && _compatibility.IsCompatible(document.SchemaVersion, document.MinAppVersion);
        }

        private bool IsValidRelicOverrideDocument(RelicBalanceOverrideDocument document)
        {
            return SOOverrideSystem.IsValidRelicOverrideDocument(document)
                && _compatibility.IsCompatible(document.SchemaVersion, document.MinAppVersion);
        }

        private bool IsValidShopConfigOverrideDocument(ShopConfigOverrideDocument document)
        {
            return SOOverrideSystem.IsValidShopConfigOverrideDocument(document)
                && _compatibility.IsCompatible(document.SchemaVersion, document.MinAppVersion);
        }

        private bool IsValidDropConfigOverrideDocument(DropConfigOverrideDocument document)
        {
            return SOOverrideSystem.IsValidDropConfigOverrideDocument(document)
                && _compatibility.IsCompatible(document.SchemaVersion, document.MinAppVersion);
        }
    }

    public sealed class RemoteContentManifestService
    {
        private readonly RemoteContentCompatibilityPolicy _compatibility;

        public RemoteContentManifestService(RemoteContentCompatibilityPolicy compatibility = null)
        {
            _compatibility = compatibility ?? new RemoteContentCompatibilityPolicy();
        }

        public bool TryParseJson(string json, out RemoteContentManifest manifest, out string error)
        {
            manifest = null;
            if (!RemoteDataService.TryParse(json, out RemoteContentManifest parsed, out error))
            {
                return false;
            }

            if (!IsValid(parsed, out error))
            {
                manifest = null;
                return false;
            }

            manifest = parsed;
            error = null;
            return true;
        }

        public bool IsValid(RemoteContentManifest manifest, out string error)
        {
            if (manifest == null)
            {
                error = "Remote content manifest is null.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(manifest.Version))
            {
                error = "Remote content manifest requires version.";
                return false;
            }

            if (!_compatibility.IsCompatible(manifest.SchemaVersion, manifest.MinAppVersion))
            {
                error = "Remote content manifest failed compatibility validation.";
                return false;
            }

            var cacheKeys = new HashSet<string>(System.StringComparer.Ordinal);
            return ValidateEndpoint(manifest.RemoteConfig, "remoteConfig", cacheKeys, out error)
                && ValidateEndpoint(manifest.EnemyBalance, "enemyBalance", cacheKeys, out error)
                && ValidateEndpoint(manifest.SkillBalance, "skillBalance", cacheKeys, out error)
                && ValidateEndpoint(manifest.RelicBalance, "relicBalance", cacheKeys, out error)
                && ValidateEndpoint(manifest.ShopConfig, "shopConfig", cacheKeys, out error)
                && ValidateEndpoint(manifest.DropConfig, "dropConfig", cacheKeys, out error);
        }

        private static bool ValidateEndpoint(
            RemoteContentEndpoint endpoint,
            string name,
            HashSet<string> cacheKeys,
            out string error)
        {
            error = null;
            if (endpoint == null || !endpoint.Enabled)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(endpoint.RemoteUrl))
            {
                error = name + " endpoint requires remoteUrl.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(endpoint.CacheKey))
            {
                error = name + " endpoint requires cacheKey.";
                return false;
            }

            endpoint.RemoteUrl = endpoint.RemoteUrl.Trim();
            endpoint.CacheKey = endpoint.CacheKey.Trim();

            if (!cacheKeys.Add(endpoint.CacheKey))
            {
                error = name + " endpoint cacheKey is duplicated.";
                return false;
            }

            return true;
        }
    }

    public sealed class RemoteContentCompatibilityPolicy
    {
        public int SchemaVersion = 1;
        public string CurrentAppVersion;

        public bool IsCompatible(int? schemaVersion, string minimumAppVersion)
        {
            if (schemaVersion.HasValue && schemaVersion.Value != SchemaVersion)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(minimumAppVersion))
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(CurrentAppVersion))
            {
                return false;
            }

            return CompareVersion(CurrentAppVersion, minimumAppVersion) >= 0;
        }

        private static int CompareVersion(string currentVersion, string minimumVersion)
        {
            string[] currentParts = currentVersion.Split('.');
            string[] minimumParts = minimumVersion.Split('.');
            int count = currentParts.Length > minimumParts.Length
                ? currentParts.Length
                : minimumParts.Length;

            for (int i = 0; i < count; i++)
            {
                int current = ParsePart(currentParts, i);
                int minimum = ParsePart(minimumParts, i);
                if (current != minimum)
                {
                    return current.CompareTo(minimum);
                }
            }

            return 0;
        }

        private static int ParsePart(string[] parts, int index)
        {
            if (index >= parts.Length || !int.TryParse(parts[index], out int value))
            {
                return 0;
            }

            return value;
        }
    }
}
