using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Match3.Core.Remote
{
    public sealed class RemoteConfigService
    {
        private readonly Dictionary<string, bool> _bools = new Dictionary<string, bool>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _ints = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, float> _floats = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _strings = new Dictionary<string, string>(StringComparer.Ordinal);

        public string Version { get; private set; }

        public int ApplyJson(string json)
        {
            return ApplyJson(json, null);
        }

        public int ApplyJson(string json, RemoteContentCompatibilityPolicy compatibility)
        {
            if (!RemoteDataService.TryParse(json, out RemoteConfigDocument document, out _))
            {
                return 0;
            }

            if (compatibility != null
                && !compatibility.IsCompatible(document.SchemaVersion, document.MinAppVersion))
            {
                return 0;
            }

            return Apply(document);
        }

        public int Apply(RemoteConfigDocument document)
        {
            if (!IsValidDocument(document))
            {
                return 0;
            }

            Version = document.Version;
            _bools.Clear();
            _ints.Clear();
            _floats.Clear();
            _strings.Clear();

            int applied = 0;
            applied += ApplyBoolValues(document.Flags);
            applied += ApplyIntValues(document.Ints);
            applied += ApplyFloatValues(document.Floats);
            applied += ApplyStringValues(document.Strings);
            return applied;
        }

        public static bool IsValidDocument(RemoteConfigDocument document)
        {
            return document != null && !string.IsNullOrWhiteSpace(document.Version);
        }

        public bool GetBool(string key, bool defaultValue = false)
        {
            return !string.IsNullOrWhiteSpace(key) && _bools.TryGetValue(key, out bool value)
                ? value
                : defaultValue;
        }

        public int GetInt(string key, int defaultValue = 0)
        {
            return !string.IsNullOrWhiteSpace(key) && _ints.TryGetValue(key, out int value)
                ? value
                : defaultValue;
        }

        public float GetFloat(string key, float defaultValue = 0f)
        {
            return !string.IsNullOrWhiteSpace(key) && _floats.TryGetValue(key, out float value)
                ? value
                : defaultValue;
        }

        public string GetString(string key, string defaultValue = null)
        {
            return !string.IsNullOrWhiteSpace(key) && _strings.TryGetValue(key, out string value)
                ? value
                : defaultValue;
        }

        private int ApplyBoolValues(RemoteConfigBoolValue[] values)
        {
            if (values == null) return 0;

            int applied = 0;
            foreach (var item in values)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Key)) continue;
                _bools[item.Key] = item.Value;
                applied++;
            }

            return applied;
        }

        private int ApplyIntValues(RemoteConfigIntValue[] values)
        {
            if (values == null) return 0;

            int applied = 0;
            foreach (var item in values)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Key)) continue;
                _ints[item.Key] = item.Value;
                applied++;
            }

            return applied;
        }

        private int ApplyFloatValues(RemoteConfigFloatValue[] values)
        {
            if (values == null) return 0;

            int applied = 0;
            foreach (var item in values)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Key)) continue;
                _floats[item.Key] = item.Value;
                applied++;
            }

            return applied;
        }

        private int ApplyStringValues(RemoteConfigStringValue[] values)
        {
            if (values == null) return 0;

            int applied = 0;
            foreach (var item in values)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Key)) continue;
                _strings[item.Key] = item.Value;
                applied++;
            }

            return applied;
        }
    }

    [Serializable]
    public sealed class RemoteConfigDocument
    {
        [JsonProperty("version")]
        public string Version;

        [JsonProperty("schemaVersion")]
        public int? SchemaVersion;

        [JsonProperty("minAppVersion")]
        public string MinAppVersion;

        [JsonProperty("flags")]
        public RemoteConfigBoolValue[] Flags;

        [JsonProperty("ints")]
        public RemoteConfigIntValue[] Ints;

        [JsonProperty("floats")]
        public RemoteConfigFloatValue[] Floats;

        [JsonProperty("strings")]
        public RemoteConfigStringValue[] Strings;
    }

    [Serializable]
    public sealed class RemoteConfigBoolValue
    {
        [JsonProperty("key")]
        public string Key;

        [JsonProperty("value")]
        public bool Value;
    }

    [Serializable]
    public sealed class RemoteConfigIntValue
    {
        [JsonProperty("key")]
        public string Key;

        [JsonProperty("value")]
        public int Value;
    }

    [Serializable]
    public sealed class RemoteConfigFloatValue
    {
        [JsonProperty("key")]
        public string Key;

        [JsonProperty("value")]
        public float Value;
    }

    [Serializable]
    public sealed class RemoteConfigStringValue
    {
        [JsonProperty("key")]
        public string Key;

        [JsonProperty("value")]
        public string Value;
    }
}
