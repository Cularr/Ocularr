using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.Plugins.Sources
{
    public interface IPluginSourceCache
    {
        T Get<T>(string key, bool refresh, bool allowStale, Func<T> fetch, out bool stale)
            where T : class;
        bool IsRateLimited(string host);
        bool CheckRateLimit(string host, HttpResponse response);
    }

    public class PluginSourceCache : IPluginSourceCache
    {
        private static readonly TimeSpan CacheTime = TimeSpan.FromHours(6);
        private static readonly TimeSpan DefaultRateLimitWait = TimeSpan.FromHours(1);

        private readonly ICached<object> _cache;
        private readonly ConcurrentDictionary<string, object> _lastKnown = new();
        private readonly ConcurrentDictionary<string, object> _locks = new();
        private readonly Dictionary<string, DateTime> _rateLimitedUntil = new(StringComparer.OrdinalIgnoreCase);
        private readonly Logger _logger;

        public PluginSourceCache(ICacheManager cacheManager, Logger logger)
        {
            _cache = cacheManager.GetCache<object>(GetType());
            _logger = logger;
        }

        public static string GetKey(params string[] parts)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', parts)));

            return Convert.ToHexString(hash);
        }

        public T Get<T>(string key, bool refresh, bool allowStale, Func<T> fetch, out bool stale)
            where T : class
        {
            stale = false;

            lock (_locks.GetOrAdd(key, _ => new object()))
            {
                if (!refresh && _cache.Find(key) is T cached)
                {
                    return cached;
                }

                T result;

                try
                {
                    result = fetch();
                }
                catch (PluginSourceException ex) when (allowStale && _lastKnown.GetValueOrDefault(key) is T lastKnown)
                {
                    _logger.Warn("{0}, using last known releases", ex.Message);
                    stale = true;

                    return lastKnown;
                }

                if (result == null)
                {
                    var lastKnown = allowStale ? _lastKnown.GetValueOrDefault(key) as T : null;
                    stale = lastKnown != null;

                    return lastKnown;
                }

                _cache.Set(key, result, CacheTime);
                _lastKnown[key] = result;

                return result;
            }
        }

        public bool IsRateLimited(string host)
        {
            lock (_rateLimitedUntil)
            {
                if (_rateLimitedUntil.TryGetValue(host, out var until) && DateTime.UtcNow < until)
                {
                    _logger.Debug("Rate limit reached for {0}, not checking plugins until {1}", host, until);
                    return true;
                }

                return false;
            }
        }

        public bool CheckRateLimit(string host, HttpResponse response)
        {
            var limited = response.StatusCode == HttpStatusCode.TooManyRequests ||
                          (response.StatusCode == HttpStatusCode.Forbidden &&
                           (response.Headers.GetSingleValue("X-RateLimit-Remaining") == "0" || response.Headers.GetSingleValue("Retry-After") != null));

            if (!limited)
            {
                return false;
            }

            var until = GetRateLimitReset(response);

            lock (_rateLimitedUntil)
            {
                _rateLimitedUntil[host] = until;
            }

            _logger.Warn("Rate limit reached for {0}, plugin checks are paused until {1}", host, until);

            return true;
        }

        private static DateTime GetRateLimitReset(HttpResponse response)
        {
            if (int.TryParse(response.Headers.GetSingleValue("Retry-After"), out var seconds))
            {
                return DateTime.UtcNow.AddSeconds(Math.Clamp(seconds, 1, 24 * 60 * 60));
            }

            if (long.TryParse(response.Headers.GetSingleValue("X-RateLimit-Reset"), out var reset))
            {
                var until = DateTimeOffset.FromUnixTimeSeconds(Math.Clamp(reset, 0, 253402300799)).UtcDateTime;

                return until > DateTime.UtcNow.AddDays(1) ? DateTime.UtcNow.AddDays(1) : until;
            }

            return DateTime.UtcNow.Add(DefaultRateLimitWait);
        }
    }
}
