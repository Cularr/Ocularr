using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NuGet.Frameworks;
using NuGet.Versioning;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;

namespace NzbDrone.Core.Plugins.Sources.NuGet
{
    public class NuGetPluginSource : PluginSourceBase<NuGetPluginSourceSettings>
    {
        public const string Owner = "nuget";

        private const int MaxRegistrationPages = 200;

        private static readonly string[] RegistrationTypes =
        {
            "RegistrationsBaseUrl/3.6.0",
            "RegistrationsBaseUrl/3.4.0",
            "RegistrationsBaseUrl/3.0.0-rc",
            "RegistrationsBaseUrl/3.0.0-beta",
            "RegistrationsBaseUrl"
        };

        public NuGetPluginSource(IHttpClient httpClient, IPluginSourceCache cache, IPlatformInfo platformInfo, IDiskProvider diskProvider, IPluginPackageService pluginPackageService, Logger logger)
            : base(httpClient, cache, platformInfo, diskProvider, pluginPackageService, logger)
        {
        }

        public override string Name => "NuGet";

        private string PackageId => Settings.PackageId?.Trim();

        public override PluginKey GetPluginKey()
        {
            return PluginReleaseRules.IsSafeName(PackageId) ? new PluginKey(Owner, PackageId) : default;
        }

        public override string GetSourceKey()
        {
            return PluginReleaseRules.IsSafeName(PackageId) ? $"{PluginReleaseRules.GetEndpointKey(Settings.FeedUrl)}|{PackageId.ToLowerInvariant()}" : null;
        }

        public override RemotePlugin GetLatestRelease(bool refresh = false)
        {
            if (!PluginReleaseRules.IsSafeName(PackageId))
            {
                return null;
            }

            var key = PluginSourceCache.GetKey("nuget", Settings.FeedUrl, PackageId.ToLowerInvariant(), Settings.Username ?? string.Empty, Settings.Password ?? string.Empty);
            var package = _cache.Get(key, refresh, AllowStale, FetchVersions, out var stale);

            if (package == null)
            {
                return null;
            }

            var host = NuGetFramework.Parse(Framework);

            var release = package.Versions
                .Select(v => new PackageCandidate(v, NuGetVersion.TryParse(v.Version, out var version) ? version : null))
                .Where(v => v.Version != null &&
                            v.Entry.Listed &&
                            (Settings.IncludePrerelease || !v.Version.IsPrerelease) &&
                            SupportsFramework(host, v.Entry.Frameworks) &&
                            PluginReleaseRules.MeetsMinimumVersion(v.Entry.ReleaseNotes, v.Entry.Description))
                .OrderByDescending(v => v.Version, VersionComparer.Default)
                .FirstOrDefault();

            if (release.Entry == null)
            {
                _logger.Warn("No compatible version of {0} found with framework {1}", PackageId, Framework);
                return null;
            }

            var id = PackageId.ToLowerInvariant();
            var normalized = release.Version.ToNormalizedString().ToLowerInvariant();
            var packageUrl = release.Entry.PackageContent;

            if (packageUrl.IsNullOrWhiteSpace())
            {
                if (package.PackageBaseAddress.IsNullOrWhiteSpace())
                {
                    _logger.Warn("NuGet feed {0} has no download address for {1}", Settings.FeedUrl, PackageId);
                    return null;
                }

                packageUrl = $"{package.PackageBaseAddress.TrimEnd('/')}/{id}/{normalized}/{id}.{normalized}.nupkg";
            }

            var sourceKey = GetSourceKey();

            return new RemotePlugin
            {
                Owner = Owner,
                Name = PackageId,
                Url = Settings.FeedUrl,
                Version = release.Version,
                PackageUrl = packageUrl,
                SourceKind = nameof(NuGetPluginSource),
                IsStale = stale,
                IsIncomplete = package.Incomplete,
                SourceKey = sourceKey,
                ArtifactKey = $"{sourceKey}@{normalized}"
            };
        }

        public override void ExtractPackage(string packageFile, string destination)
        {
            var folder = GetNearestLibFolder(_pluginPackageService.GetEntries(packageFile), NuGetFramework.Parse(Framework)) ??
                         throw new InvalidDataException($"Package has no library for {Framework}");

            _pluginPackageService.ExtractZip(packageFile, destination, folder);
        }

        protected override bool ShouldAuthenticate(HttpUri url)
        {
            return (Settings.Username.IsNotNullOrWhiteSpace() || Settings.Password.IsNotNullOrWhiteSpace()) &&
                   IsSameOrigin(url, Settings.FeedUrl);
        }

        protected override void Authenticate(HttpRequest request)
        {
            request.Credentials = new BasicNetworkCredential(Settings.Username ?? string.Empty, Settings.Password ?? string.Empty);
        }

        private NuGetPackageVersions FetchVersions()
        {
            var host = new HttpUri(Settings.FeedUrl).Host;

            if (_cache.IsRateLimited(RateLimitKey(host)))
            {
                throw new PluginSourceException($"{host} rate limit reached, try again later");
            }

            var index = Get<NuGetServiceIndex>(Settings.FeedUrl, host);

            if (index?.Resources == null)
            {
                throw new PluginSourceException($"{Settings.FeedUrl} is not a NuGet v3 feed");
            }

            var registration = RegistrationTypes
                .Select(t => index.Resources.FirstOrDefault(r => string.Equals(r.Type, t, StringComparison.OrdinalIgnoreCase))?.Id)
                .FirstOrDefault(id => id.IsNotNullOrWhiteSpace());

            var result = new NuGetPackageVersions
            {
                PackageBaseAddress = index.Resources.FirstOrDefault(r => string.Equals(r.Type, "PackageBaseAddress/3.0.0", StringComparison.OrdinalIgnoreCase))?.Id
            };

            if (registration == null)
            {
                throw new PluginSourceException($"NuGet feed {Settings.FeedUrl} does not provide package registrations");
            }

            var registrationIndex = Get<NuGetRegistrationIndex>($"{registration.TrimEnd('/')}/{PackageId.ToLowerInvariant()}/index.json", host);

            if (registrationIndex?.Items == null)
            {
                throw new PluginSourceException($"NuGet feed {Settings.FeedUrl} returned no versions of {PackageId}");
            }

            if (registrationIndex.Items.Count > MaxRegistrationPages)
            {
                _logger.Warn("{0} has more than {1} registration pages, only the newest were checked", PackageId, MaxRegistrationPages);
                result.Incomplete = true;
            }

            foreach (var page in registrationIndex.Items.TakeLast(MaxRegistrationPages))
            {
                var leaves = page.Items;

                if (leaves == null && page.Id.IsNotNullOrWhiteSpace())
                {
                    leaves = Get<NuGetRegistrationPage>(page.Id, host)?.Items ??
                             throw new PluginSourceException($"NuGet feed {Settings.FeedUrl} returned an empty registration page for {PackageId}");
                }

                foreach (var leaf in leaves ?? new List<NuGetRegistrationLeaf>())
                {
                    var entry = leaf.CatalogEntry;

                    if (entry?.Version == null)
                    {
                        continue;
                    }

                    result.Versions.Add(new NuGetPackageVersion
                    {
                        Version = entry.Version,
                        Listed = entry.Listed ?? true,
                        Description = entry.Description,
                        ReleaseNotes = entry.ReleaseNotes,
                        PackageContent = leaf.PackageContent ?? entry.PackageContent,
                        Frameworks = entry.DependencyGroups?.Select(g => g.TargetFramework.IsNullOrWhiteSpace() ? "any" : g.TargetFramework).ToList() ?? new List<string>()
                    });
                }
            }

            return result;
        }

        private T Get<T>(string url, string host)
            where T : class, new()
        {
            var request = new HttpRequest(url);
            request.Headers.Accept = "application/json";

            var response = Execute(request);

            if (_cache.CheckRateLimit(RateLimitKey(host), response))
            {
                throw new PluginSourceException($"{host} rate limit reached, try again later");
            }

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound && typeof(T) == typeof(NuGetRegistrationIndex))
            {
                throw new PluginSourceException($"Package {PackageId} was not found on {Settings.FeedUrl}");
            }

            if (response.HasHttpError)
            {
                throw new PluginSourceException($"Unable to get {url} from NuGet feed: {(int)response.StatusCode} {response.StatusCode}");
            }

            return Json.Deserialize<T>(response.Content);
        }

        private string RateLimitKey(string host)
        {
            return Settings.Username.IsNullOrWhiteSpace() ? host : $"{host}|{PluginSourceCache.GetKey(Settings.Username)}";
        }

        private static bool SupportsFramework(NuGetFramework host, List<string> frameworks)
        {
            return frameworks.Count == 0 ||
                   frameworks.Select(NuGetFramework.Parse).Any(f => f.IsAny || DefaultCompatibilityProvider.Instance.IsCompatible(host, f));
        }

        public static string GetNearestLibFolder(IEnumerable<string> entries, NuGetFramework host)
        {
            var groups = entries
                .Select(e => e.Replace('\\', '/').Split('/'))
                .Where(p => p.Length >= 3 && p[0].Equals("lib", StringComparison.OrdinalIgnoreCase))
                .GroupBy(p => p[1], StringComparer.OrdinalIgnoreCase)
                .Select(g => new LibraryFolder(NuGetFramework.ParseFolder(g.Key), $"lib/{g.Key}", g.Any(p => !p[^1].Equals("_._", StringComparison.Ordinal))))
                .Where(g => !g.Framework.IsUnsupported)
                .ToList();

            var nearest = new FrameworkReducer().GetNearest(host, groups.Select(g => g.Framework));
            var group = groups.FirstOrDefault(g => g.Framework.Equals(nearest) && g.HasFiles);

            return nearest == null || group.Folder == null ? null : group.Folder;
        }

        private readonly record struct PackageCandidate(NuGetPackageVersion Entry, NuGetVersion Version);

        private readonly record struct LibraryFolder(NuGetFramework Framework, string Folder, bool HasFiles);
    }
}
