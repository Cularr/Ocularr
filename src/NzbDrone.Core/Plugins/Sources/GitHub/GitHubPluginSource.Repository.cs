using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Plugins.Sources.GitHub
{
    public partial class GitHubPluginSource
    {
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

        [GeneratedRegex(@"^https?://github\.com/(?<owner>[^/]+)/(?<n>[^/\s]+)(?:/tree/(?<tree>[^\s]+?))?(?:\.git)?/?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex GitHubUrlRegex();

        [GeneratedRegex(@"([@#])", RegexOptions.Compiled)]
        private static partial Regex TagSplitterRegex();
    }
}
