using System;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace Match3.Core.Remote
{
    public enum RemoteDataSource
    {
        None,
        Remote,
        Cache,
        DefaultValue,
    }

    public readonly struct RemoteDataResult<T>
    {
        public RemoteDataResult(T value, RemoteDataSource source, string json, string error)
        {
            Value = value;
            Source = source;
            Json = json;
            Error = error;
        }

        public T Value { get; }
        public RemoteDataSource Source { get; }
        public string Json { get; }
        public string Error { get; }
        public bool HasValue => Source != RemoteDataSource.None;
    }

    public interface IRemoteDataCache
    {
        bool TryGetJson(string cacheKey, out string json);
        void SetJson(string cacheKey, string json);
    }

    public sealed class PlayerPrefsRemoteDataCache : IRemoteDataCache
    {
        private const string Prefix = "match3.remote.";

        public bool TryGetJson(string cacheKey, out string json)
        {
            string key = GetKey(cacheKey);
            if (!PlayerPrefs.HasKey(key))
            {
                json = null;
                return false;
            }

            json = PlayerPrefs.GetString(key);
            return !string.IsNullOrWhiteSpace(json);
        }

        public void SetJson(string cacheKey, string json)
        {
            if (string.IsNullOrWhiteSpace(cacheKey) || string.IsNullOrWhiteSpace(json))
            {
                return;
            }

            PlayerPrefs.SetString(GetKey(cacheKey), json);
            PlayerPrefs.Save();
        }

        private static string GetKey(string cacheKey)
        {
            return Prefix + cacheKey;
        }
    }

    public sealed class RemoteDataService
    {
        private readonly Func<string, CancellationToken, Task<string>> _fetchJsonAsync;
        private readonly IRemoteDataCache _cache;

        public RemoteDataService()
            : this(FetchWithUnityWebRequestAsync, new PlayerPrefsRemoteDataCache())
        {
        }

        public RemoteDataService(
            Func<string, CancellationToken, Task<string>> fetchJsonAsync,
            IRemoteDataCache cache = null)
        {
            _fetchJsonAsync = fetchJsonAsync;
            _cache = cache ?? new PlayerPrefsRemoteDataCache();
        }

        public async Task<RemoteDataResult<T>> FetchAsync<T>(
            string remoteUrl,
            string cacheKey,
            T defaultValue = default,
            CancellationToken cancellationToken = default,
            Func<T, bool> validate = null,
            bool cacheRemoteResult = true)
        {
            string error = null;

            if (!string.IsNullOrWhiteSpace(remoteUrl) && _fetchJsonAsync != null)
            {
                try
                {
                    string json = await _fetchJsonAsync(remoteUrl, cancellationToken);
                    if (TryParse(json, out T value, out string parseError))
                    {
                        if (IsValid(value, validate, out string validationError))
                        {
                            if (cacheRemoteResult)
                            {
                                StoreCacheJson(cacheKey, json);
                            }

                            return new RemoteDataResult<T>(value, RemoteDataSource.Remote, json, null);
                        }

                        error = validationError;
                    }
                    else
                    {
                        error = parseError;
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
            }

            if (!string.IsNullOrWhiteSpace(cacheKey) && _cache.TryGetJson(cacheKey, out string cachedJson))
            {
                if (TryParse(cachedJson, out T cachedValue, out string cacheError))
                {
                    if (IsValid(cachedValue, validate, out string cacheValidationError))
                    {
                        return new RemoteDataResult<T>(cachedValue, RemoteDataSource.Cache, cachedJson, error);
                    }

                    error = string.IsNullOrWhiteSpace(error) ? cacheValidationError : error + " | " + cacheValidationError;
                }
                else
                {
                    error = string.IsNullOrWhiteSpace(error) ? cacheError : error + " | " + cacheError;
                }
            }

            return new RemoteDataResult<T>(defaultValue, RemoteDataSource.DefaultValue, null, error);
        }

        public void StoreCacheJson(string cacheKey, string json)
        {
            _cache.SetJson(cacheKey, json);
        }

        public static bool TryParse<T>(string json, out T value, out string error)
        {
            value = default;
            error = null;

            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Remote JSON is empty.";
                return false;
            }

            try
            {
                value = JsonConvert.DeserializeObject<T>(json);
                if (value == null)
                {
                    error = "Remote JSON parsed to null.";
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static bool IsValid<T>(T value, Func<T, bool> validate, out string error)
        {
            error = null;
            if (validate == null)
            {
                return true;
            }

            try
            {
                if (validate(value))
                {
                    return true;
                }

                error = "Remote JSON failed validation.";
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static async Task<string> FetchWithUnityWebRequestAsync(
            string remoteUrl,
            CancellationToken cancellationToken)
        {
            using (var request = UnityWebRequest.Get(remoteUrl))
            {
                var operation = request.SendWebRequest();

                while (!operation.isDone)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await Task.Yield();
                }

                if (request.result != UnityWebRequest.Result.Success)
                {
                    throw new InvalidOperationException(request.error);
                }

                return request.downloadHandler.text;
            }
        }
    }
}
