using System;
using System.Linq;
using System.Text.RegularExpressions;
using NuGet.Versioning;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Plugins.Sources
{
    public static partial class PluginReleaseRules
    {
        public static bool IsSecureUrl(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                return false;
            }

            return uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback);
        }

        public static string GetEndpointKey(string url)
        {
            var uri = new Uri(url.Trim());

            return $"{uri.Scheme}://{uri.Authority.ToLowerInvariant()}{uri.AbsolutePath.TrimEnd('/')}{uri.Query}";
        }

        public static string GetFramework(IPlatformInfo platformInfo)
        {
            return $"net{platformInfo.Version.Major}.0";
        }

        public static bool IsSafeName(string name)
        {
            return name.IsNotNullOrWhiteSpace() && name is not "." and not ".." && SafeNameRegex().IsMatch(name);
        }

        public static bool MeetsMinimumVersion(params string[] texts)
        {
            var match = texts.Where(t => t.IsNotNullOrWhiteSpace())
                             .Select(t => MinimumVersionRegex().Match(t))
                             .FirstOrDefault(m => m.Success);

            if (match == null)
            {
                return true;
            }

            return NuGetVersion.TryParse(match.Groups["version"].Value, out var minimum) &&
                   VersionComparer.Version.Compare(minimum, new NuGetVersion(BuildInfo.Version)) <= 0;
        }

        [GeneratedRegex(@"^[A-Za-z0-9_.-]{1,100}$")]
        private static partial Regex SafeNameRegex();

        [GeneratedRegex(@"Minimum\s+Ocularr\s+Version:?\s*(?:\*\*)?[\s]*(?<version>\d+\.\d+\.\d+(?:\.\d+)?)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MinimumVersionRegex();
    }
}
