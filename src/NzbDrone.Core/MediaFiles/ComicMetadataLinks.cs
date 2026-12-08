using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles
{
    public static class ComicMetadataLinks
    {
        public const int MaxLinks = 6;

        private static readonly Regex UrlRegex = new(@"https?://[^\s,;""'<>]+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex UrlStopRegex = new(@"[\s,;""'<>]", RegexOptions.Compiled);
        private static readonly Regex ComicVineOriginRegex = new(@"\busing\s+info\s+from\s+Comic\s?Vine\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex TaggerIssueIdRegex = new(@"\[Issue ID (?<id>\d+)\]", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ComicVineIssueUrlRegex = new(@"\bcomicvine\.gamespot\.com/(?:[^/\s]+/)?4000-(?<id>\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ComicVineIssueIdRegex = new(@"\[CVDB(?<id>\d+)\]|\[CVID 4000-(?<id>\d+)(?:,4000-\d+)*\]|\burn:comicvine:4000-(?<id>\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static List<ExternalLink> Read(ComicMetadata metadata)
        {
            var links = new List<ExternalLink>();
            var metronInfo = metadata?.MetronInfo;
            var source = metronInfo?.Ids?.FirstOrDefault(i => i.IsPrimary)?.Source;

            if (source.IsNotNullOrWhiteSpace() && metronInfo.Series?.Id.IsNotNullOrWhiteSpace() == true)
            {
                links.Add(new ExternalLink { Name = source, ExternalId = metronInfo.Series.Id.Trim() });
            }

            metronInfo?.Urls?.ForEach(u => ReadUrls(u.Url, links, true));
            ReadUrls(metadata?.ComicInfo?.Web, links, false);
            ReadNotes(metadata?.ComicInfo?.Notes, links);

            return links.DistinctBy(l => new { l.Name, l.ExternalId, l.Url }).Take(MaxLinks).ToList();
        }

        public static string EscapeTagUrl(this string url)
        {
            return UrlStopRegex.Replace(url, m => Uri.EscapeDataString(m.Value));
        }

        public static bool IsComicVineIssue(ExternalLink link)
        {
            return IsComicVineIssue(link.Url);
        }

        public static bool IsComicVineIssue(string url)
        {
            return url.IsNotNullOrWhiteSpace() && ComicVineIssueUrlRegex.IsMatch(url);
        }

        public static string ComicVineIssueId(string url)
        {
            return IsComicVineIssue(url) ? ComicVineIssueUrlRegex.Match(url).Groups["id"].Value : null;
        }

        private static void ReadNotes(string notes, List<ExternalLink> links)
        {
            if (notes.IsNullOrWhiteSpace())
            {
                return;
            }

            var ids = ComicVineIssueIdRegex.Matches(notes).Select(m => m.Groups["id"].Value).ToList();

            if (ComicVineOriginRegex.IsMatch(notes))
            {
                ids.AddRange(TaggerIssueIdRegex.Matches(notes).Select(m => m.Groups["id"].Value));
            }

            var known = links.Select(l => ComicVineIssueId(l.Url)).Where(id => id != null).ToHashSet();

            links.AddRange(ids.Distinct().Where(id => !known.Contains(id)).Select(id => new ExternalLink { Url = $"https://comicvine.gamespot.com/issue/4000-{id}/" }));
        }

        public static void ReadUrls(string text, List<ExternalLink> links, bool firstOnly)
        {
            if (text.IsNullOrWhiteSpace())
            {
                return;
            }

            foreach (Match match in UrlRegex.Matches(text))
            {
                if (match.Value.Length <= 1024)
                {
                    links.Add(new ExternalLink { Url = match.Value });
                }

                if (firstOnly)
                {
                    return;
                }
            }
        }
    }
}
