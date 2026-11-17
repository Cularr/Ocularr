using System.Collections.Generic;
using System.Globalization;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.AniSearch
{
    public class AniSearchParser(AniSearchSettings settings) : IParseImportListResponse
    {
        private static readonly Dictionary<AniSearchStatus, string> StatusMapping = new Dictionary<AniSearchStatus, string>
        {
            { AniSearchStatus.Reading, "ongoing" },
            { AniSearchStatus.Completed, "completed" },
            { AniSearchStatus.OnHold, "on_hold" },
            { AniSearchStatus.Dropped, "dropped" },
            { AniSearchStatus.Bookmarked, "bookmark" },
        };

        private readonly AniSearchSettings _settings = settings;

        public IList<ImportListItemInfo> ParseResponse(ImportListResponse importListResponse)
        {
            var ratings = Json.Deserialize<List<AniSearchRating>>(importListResponse.Content);
            var status = (AniSearchStatus)_settings.ListStatus;
            var series = new List<ImportListItemInfo>();

            foreach (var rating in ratings)
            {
                if (rating.Status == "not_interested")
                {
                    continue;
                }

                if (status != AniSearchStatus.All && (!StatusMapping.TryGetValue(status, out var statusName) || rating.Status != statusName))
                {
                    continue;
                }

                var links = new List<ExternalLink>
                {
                    new ExternalLink { Name = "aniSearch", ExternalId = rating.AniSearchId.ToString(CultureInfo.InvariantCulture) }
                };

                if (rating.MyAnimeListId.HasValue)
                {
                    links.Add(new ExternalLink { Name = "MyAnimeList", ExternalId = rating.MyAnimeListId.Value.ToString(CultureInfo.InvariantCulture) });
                }

                series.Add(new ImportListItemInfo { ExternalLinks = links });
            }

            return series;
        }
    }
}
