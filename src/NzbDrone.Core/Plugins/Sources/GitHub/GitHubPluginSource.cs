using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NuGet.Versioning;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Plugins.Sources.GitHub
{
    public partial class GitHubPluginSource : PluginSourceBase<GitHubPluginSourceSettings>
    {
        private const int ReleasesPerPage = 100;
        private const int MaxReleasePages = 10;

        private static readonly string[] DefaultTrees = { "master", "main" };

        public GitHubPluginSource(IHttpClient httpClient, IPluginSourceCache cache, IPlatformInfo platformInfo, IDiskProvider diskProvider, IPluginPackageService pluginPackageService, Logger logger)
            : base(httpClient, cache, platformInfo, diskProvider, pluginPackageService, logger)
        {
        }

        public override string Name => "GitHub";

        private string ApiUrl => (Settings.ApiUrl.IsNullOrWhiteSpace() ? "https://api.github.com" : Settings.ApiUrl).TrimEnd('/');

        private bool HasToken => Settings.Token.IsNotNullOrWhiteSpace();

        public override PluginKey GetPluginKey()
        {
            var (owner, name, _) = ParseRepository(Settings.RepositoryUrl);

            return new PluginKey(owner, name);
        }

        public override string GetSourceKey()
        {
            var (owner, name, _) = ParseRepository(Settings.RepositoryUrl);

            return owner == null ? null : GetSourceKey(owner, name);
        }

        public override RemotePlugin GetLatestRelease(bool refresh = false)
        {
            var (owner, name, _) = ParseRepository(Settings.RepositoryUrl);

            if (owner == null)
            {
                return null;
            }

            var channel = GetChannel(Settings.Branch?.Trim());
            var releases = GetReleases(owner, name, refresh, out var stale);

            if (releases == null)
            {
                return null;
            }

            var includePrerelease = Settings.IncludePrerelease || channel != null;

            var release = GetCandidates(releases)
                .Where(r => IsInChannel(r.Release.TargetCommitish, channel) &&
                            (includePrerelease || !IsPrerelease(r)))
                .FirstOrDefault();

            if (release.Release == null)
            {
                _logger.Warn("No compatible release found for {0}/{1} with framework {2}{3}", owner, name, Framework, channel != null ? $" on branch {channel}" : "");
                return null;
            }

            var asset = release.Asset;
            var sha256 = asset.Digest is { } digest && Sha256DigestRegex().Match(digest) is { Success: true } match ? match.Groups["hash"].Value.ToLowerInvariant() : null;
            var sourceKey = GetSourceKey(owner, name);

            return new RemotePlugin
            {
                Owner = owner,
                Name = name,
                Url = $"https://github.com/{owner}/{name}" + (channel != null ? $"/tree/{channel}" : ""),
                Version = release.Version,
                PackageUrl = HasToken && asset.Url.IsNotNullOrWhiteSpace() ? asset.Url : asset.BrowserDownloadUrl,
                Sha256 = sha256,
                Tree = channel,
                SourceKind = nameof(GitHubPluginSource),
                SourceKey = sourceKey,
                Tag = release.Release.TagName,
                ReleaseId = release.Release.Id,
                AssetId = asset.Id,
                AssetName = asset.Name,
                AssetUpdatedAt = asset.UpdatedAt,
                PublishedAt = release.Release.PublishedAt,
                IsStale = stale,
                IsIncomplete = releases.Incomplete,
                ArtifactKey = $"{sourceKey}#{release.Release.Id}/{asset.Id}/{(sha256 != null ? $"sha256:{sha256}" : asset.UpdatedAt.ToString("o"))}"
            };
        }

        public override object RequestAction(string action, IDictionary<string, string> query)
        {
            if (action != "getBranches")
            {
                return new { };
            }

            var options = new List<FieldSelectStringOption> { new FieldSelectStringOption { Value = string.Empty, Name = "master / main", Order = 0 } };
            var (owner, name, _) = ParseRepository(Settings.RepositoryUrl);

            if (owner == null)
            {
                return new { options };
            }

            try
            {
                var releases = GetReleases(owner, name, false, out _);
                var candidates = releases == null ? new List<ReleaseCandidate>() : GetCandidates(releases);

                var branches = candidates
                    .Where(c => c.Release.TargetCommitish != null && !IsDefaultTree(c.Release.TargetCommitish) && !CommitShaRegex().IsMatch(c.Release.TargetCommitish))
                    .GroupBy(c => c.Release.TargetCommitish, StringComparer.Ordinal)
                    .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                    .Select((g, i) => new FieldSelectStringOption { Value = g.Key, Name = g.Key, Order = i + 1, Hint = $"({g.First().Version.ToNormalizedString()})" });

                var latestDefault = candidates.FirstOrDefault(c => IsInChannel(c.Release.TargetCommitish, null) && (Settings.IncludePrerelease || !IsPrerelease(c)));

                options = new List<FieldSelectStringOption>
                {
                    new FieldSelectStringOption { Value = string.Empty, Name = "master / main", Order = 0, Hint = latestDefault.Version != null ? $"({latestDefault.Version.ToNormalizedString()})" : string.Empty }
                };
                options.AddRange(branches);
            }
            catch (PluginSourceException ex)
            {
                _logger.Warn("Unable to list branches of {0}/{1}: {2}", owner, name, ex.Message);
            }

            return new { options };
        }

        protected override PluginUpdateDecision EvaluateSameVersion(PluginReceipt receipt, RemotePlugin latest)
        {
            var bothDigests = receipt.Digest != null && latest.Digest != null;

            if (bothDigests)
            {
                return string.Equals(receipt.Digest, latest.Digest, StringComparison.OrdinalIgnoreCase)
                    ? new PluginUpdateDecision(PluginUpdateKind.None, latest, "Up to date")
                    : new PluginUpdateDecision(PluginUpdateKind.Rebuild, latest, "Release was rebuilt");
            }

            if (receipt.AssetId == latest.AssetId)
            {
                return new PluginUpdateDecision(PluginUpdateKind.None, latest, "Up to date");
            }

            return latest.AssetUpdatedAt > receipt.AssetUpdatedAt
                ? new PluginUpdateDecision(PluginUpdateKind.Rebuild, latest, "Release was rebuilt")
                : new PluginUpdateDecision(PluginUpdateKind.None, latest, "Up to date");
        }

        public override void ExtractPackage(string packageFile, string destination)
        {
            _pluginPackageService.ExtractZip(packageFile, destination);
        }

        protected override bool ShouldAuthenticate(HttpUri url)
        {
            return HasToken && IsSameOrigin(url, ApiUrl);
        }

        protected override void Authenticate(HttpRequest request)
        {
            request.Headers.Set("Authorization", $"Bearer {Settings.Token.Trim()}");
        }

        private Asset GetAsset(Release release)
        {
            var assets = release.Assets?
                .Where(a => a.Name != null &&
                            a.Name.EndsWith($"{Framework}.zip", StringComparison.OrdinalIgnoreCase) &&
                            (a.State == null || a.State == "uploaded"))
                .ToList() ?? new List<Asset>();

            if (assets.Count > 1)
            {
                _logger.Warn("Release {0} has more than one {1} package, skipping it", release.TagName, Framework);
                return null;
            }

            return assets.FirstOrDefault();
        }

        private string RateLimitKey(string host)
        {
            return HasToken ? $"{host}|{PluginSourceCache.GetKey(Settings.Token.Trim())}" : host;
        }

        private string GetSourceKey(string owner, string name)
        {
            return $"{PluginReleaseRules.GetEndpointKey(ApiUrl)}/{owner.ToLowerInvariant()}/{name.ToLowerInvariant()}";
        }

        private ReleaseList GetReleases(string owner, string name, bool refresh, out bool stale)
        {
            var key = PluginSourceCache.GetKey("github", ApiUrl, owner.ToLowerInvariant(), name.ToLowerInvariant(), Settings.Token ?? string.Empty);

            return _cache.Get(key, refresh, AllowStale, () => FetchReleases(owner, name), out stale);
        }

        private ReleaseList FetchReleases(string owner, string name)
        {
            var host = new HttpUri(ApiUrl).Host;

            if (_cache.IsRateLimited(RateLimitKey(host)))
            {
                throw new PluginSourceException($"{host} rate limit reached, try again later");
            }

            var releases = new List<Release>();
            var paginated = false;

            for (var page = 1; page <= MaxReleasePages; page++)
            {
                var request = new HttpRequest($"{ApiUrl}/repos/{owner}/{name}/releases?per_page={ReleasesPerPage}&page={page}");
                request.Headers.Accept = "application/vnd.github+json";
                request.Headers.Set("X-GitHub-Api-Version", "2022-11-28");

                var response = Execute(request);

                if (_cache.CheckRateLimit(RateLimitKey(host), response))
                {
                    throw new PluginSourceException($"{host} rate limit reached, try again later");
                }

                if (response.HasHttpError)
                {
                    throw new PluginSourceException($"Unable to get releases for {owner}/{name}: {(int)response.StatusCode} {response.StatusCode}");
                }

                var items = Json.Deserialize<List<Release>>(response.Content) ?? new List<Release>();
                releases.AddRange(items);

                var link = response.Headers.GetSingleValue("Link");
                paginated |= link != null;

                if (paginated ? link?.Contains("rel=\"next\"", StringComparison.OrdinalIgnoreCase) != true : items.Count < ReleasesPerPage)
                {
                    return new ReleaseList { Items = releases };
                }
            }

            _logger.Warn("{0}/{1} has more than {2} releases, only the newest were checked", owner, name, MaxReleasePages * ReleasesPerPage);

            return new ReleaseList { Items = releases, Incomplete = true };
        }

        public static PluginRepositoryInfo ParseRepository(string input)
        {
            if (input.IsNullOrWhiteSpace())
            {
                return default;
            }

            input = input.Trim();

            var urlMatch = GitHubUrlRegex().Match(input);

            if (urlMatch.Success)
            {
                var repo = urlMatch.Groups["n"].Value;
                repo = repo.EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? repo[..^4] : repo;
                var repoOwner = urlMatch.Groups["owner"].Value;

                return PluginReleaseRules.IsSafeName(repoOwner) && PluginReleaseRules.IsSafeName(repo)
                    ? new PluginRepositoryInfo(repoOwner, repo, urlMatch.Groups["tree"].Success ? urlMatch.Groups["tree"].Value : null)
                    : default;
            }

            string owner = null;
            string tree = null;
            var nameTokens = new List<string>();

            foreach (var token in input.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = TagSplitterRegex().Split(token).Where(p => p.IsNotNullOrWhiteSpace()).ToArray();

                for (var i = 0; i < parts.Length; i++)
                {
                    switch (parts[i])
                    {
                        case "@" when i + 1 < parts.Length:
                            owner = parts[++i];
                            break;
                        case "#" when i + 1 < parts.Length:
                            tree = parts[++i];
                            break;
                        case not "@" and not "#":
                            nameTokens.Add(parts[i]);
                            break;
                    }
                }
            }

            var name = nameTokens.Count > 0 ? string.Concat(nameTokens).Trim() : null;

            if (!PluginReleaseRules.IsSafeName(owner) || !PluginReleaseRules.IsSafeName(name))
            {
                return default;
            }

            return new PluginRepositoryInfo(owner, name, tree);
        }

        private List<ReleaseCandidate> GetCandidates(ReleaseList releases)
        {
            return releases.Items
                .Where(r => !r.Draft && PluginReleaseRules.MeetsMinimumVersion(r.Body))
                .Select(r => new ReleaseCandidate(r, ParseTag(r.TagName), GetAsset(r)))
                .Where(r => r.Version != null && r.Asset != null)
                .OrderByDescending(r => r.Version, VersionComparer.Default)
                .ThenByDescending(r => r.Release.PublishedAt)
                .ThenByDescending(r => r.Release.Id)
                .ToList();
        }

        private static bool IsPrerelease(ReleaseCandidate candidate) =>
            candidate.Release.Prerelease || candidate.Version.IsPrerelease;

        public static bool IsDefaultTree(string tree) =>
            DefaultTrees.Contains(tree, StringComparer.OrdinalIgnoreCase);

        public static string GetChannel(string tree) =>
            tree.IsNullOrWhiteSpace() || IsDefaultTree(tree) ? null : tree;

        private static bool IsInChannel(string targetCommitish, string channel) =>
            targetCommitish != null &&
            (channel == null
                ? IsDefaultTree(targetCommitish)
                : targetCommitish.Equals(channel, StringComparison.Ordinal));

        public static NuGetVersion ParseTag(string tag)
        {
            if (tag.IsNullOrWhiteSpace())
            {
                return null;
            }

            var value = tag.Trim();
            value = value.StartsWith('v') || value.StartsWith('V') ? value[1..] : value;

            return NuGetVersion.TryParse(value, out var version) ? WithoutDefaultTreeLabel(version) : null;
        }

        public static NuGetVersion WithoutDefaultTreeLabel(NuGetVersion version)
        {
            return version?.ReleaseLabels.Count() == 1 && IsDefaultTree(version.ReleaseLabels.First())
                ? new NuGetVersion(version.Major, version.Minor, version.Patch, version.Revision, Array.Empty<string>(), version.Metadata)
                : version;
        }

        protected override NuGetVersion GetComparableFileVersion(NuGetVersion version)
        {
            return WithoutDefaultTreeLabel(version);
        }

        [GeneratedRegex(@"^https?://github\.com/(?<owner>[^/]+)/(?<n>[^/\s]+)(?:/tree/(?<tree>[^\s]+?))?(?:\.git)?/?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex GitHubUrlRegex();

        [GeneratedRegex(@"([@#])", RegexOptions.Compiled)]
        private static partial Regex TagSplitterRegex();

        [GeneratedRegex(@"^[0-9a-fA-F]{40}$", RegexOptions.Compiled)]
        private static partial Regex CommitShaRegex();

        [GeneratedRegex(@"^sha256:(?<hash>[0-9a-fA-F]{64})$", RegexOptions.Compiled)]
        private static partial Regex Sha256DigestRegex();

        private readonly record struct ReleaseCandidate(Release Release, NuGetVersion Version, Asset Asset);
    }
}
