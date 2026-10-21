using System.Collections.Generic;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.MangaBaka
{
    public class MangaBakaParser : IParseImportListResponse
    {
        public IList<ImportListItemInfo> ParseResponse(ImportListResponse importListResponse)
        {
            var jsonResponse = Json.Deserialize<MangaBakaLibraryResponse>(importListResponse.Content);
            var series = new List<ImportListItemInfo>();

            foreach (var entry in jsonResponse.Entries ?? [])
            {
                var seriesId = entry.SeriesId > 0 ? entry.SeriesId : entry.Series?.Id ?? 0;

                if (seriesId <= 0)
                {
                    continue;
                }

                series.Add(new ImportListItemInfo
                {
                    Title = entry.Series?.Title,
                    ExternalLinks = new List<ExternalLink>
                    {
                        new ExternalLink { Name = "MangaBaka", ExternalId = seriesId.ToString() }
                    }
                });
            }

            return series;
        }
    }
}
