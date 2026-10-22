using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Kitsu
{
    public class KitsuParser(KitsuSettings settings) : IParseImportListResponse
    {
        private readonly KitsuSettings _settings = settings;

        public int LastEntryCount { get; private set; }

        public IList<ImportListItemInfo> ParseResponse(ImportListResponse importListResponse)
        {
            var jsonResponse = Json.Deserialize<KitsuLibraryResponse>(importListResponse.Content);
            var entries = jsonResponse.Data ?? [];
            var titles = (jsonResponse.Included ?? [])
                .Where(m => m.Type == "manga" && m.Id.IsNotNullOrWhiteSpace())
                .DistinctBy(m => m.Id)
                .ToDictionary(m => m.Id, m => m.Attributes?.CanonicalTitle);
            var series = new List<ImportListItemInfo>();

            LastEntryCount = entries.Count;

            foreach (var entry in entries)
            {
                var mangaId = entry.Relationships?.Manga?.Data?.Id;

                if (mangaId.IsNullOrWhiteSpace() || (entry.Attributes?.RatingTwenty ?? 0) < _settings.MinimumRating)
                {
                    continue;
                }

                series.Add(new ImportListItemInfo
                {
                    Title = titles.GetValueOrDefault(mangaId),
                    ExternalLinks = new List<ExternalLink>
                    {
                        new ExternalLink { Name = "Kitsu", ExternalId = mangaId }
                    }
                });
            }

            return series;
        }
    }
}
