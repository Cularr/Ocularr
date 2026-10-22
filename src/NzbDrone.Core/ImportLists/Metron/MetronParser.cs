using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Metron
{
    public class MetronParser(MetronSettings settings) : IParseImportListResponse
    {
        private readonly MetronSettings _settings = settings;
        private readonly HashSet<int> _seenIds = new();

        public bool HasNextPage { get; private set; }

        public IList<ImportListItemInfo> ParseResponse(ImportListResponse importListResponse)
        {
            var series = (MetronListType)_settings.ListType switch
            {
                MetronListType.Collection => ParseCollection(importListResponse.Content),
                MetronListType.WeeklyReleases => ParseWeeklyReleases(importListResponse.Content),
                _ => ParsePullList(importListResponse.Content)
            };

            return series
                .Where(s => s.Id > 0 && _seenIds.Add(s.Id))
                .Select(s => new ImportListItemInfo
                {
                    Title = s.Name,
                    Year = s.YearBegan,
                    ExternalLinks = new List<ExternalLink>
                    {
                        new ExternalLink { Name = "Metron", ExternalId = s.Id.ToString(CultureInfo.InvariantCulture) }
                    }
                })
                .ToList();
        }

        private IEnumerable<MetronIssueSeries> ParseCollection(string content)
        {
            var page = Json.Deserialize<MetronPage<MetronCollectionEntry>>(content);
            var results = page.Results ?? [];

            HasNextPage = page.Next != null;

            return results.Where(r => r?.Issue?.Series != null).Select(r => r.Issue.Series);
        }

        private IEnumerable<MetronIssueSeries> ParseWeeklyReleases(string content)
        {
            var page = Json.Deserialize<MetronPage<MetronCollectionIssue>>(content);
            var results = page.Results ?? [];

            HasNextPage = page.Next != null;

            return results.Where(r => r?.Series != null).Select(r => r.Series);
        }

        private IEnumerable<MetronIssueSeries> ParsePullList(string content)
        {
            var page = Json.Deserialize<MetronPage<MetronPullListEntry>>(content);
            var results = page.Results ?? [];

            HasNextPage = page.Next != null;

            return results
                .Where(r => r?.Series != null)
                .Select(r => new MetronIssueSeries { Id = r.Series.Id, Name = r.Series.Name, YearBegan = r.Series.YearBegan });
        }
    }
}
