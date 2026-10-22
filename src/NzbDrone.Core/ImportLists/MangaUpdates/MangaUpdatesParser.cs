using System.Collections.Generic;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.MangaUpdates
{
    public class MangaUpdatesParser(MangaUpdatesSettings settings) : IParseImportListResponse
    {
        private const string Base36Digits = "0123456789abcdefghijklmnopqrstuvwxyz";

        private readonly MangaUpdatesSettings _settings = settings;

        public IList<ImportListItemInfo> ParseResponse(ImportListResponse importListResponse)
        {
            var jsonResponse = Json.Deserialize<MangaUpdatesListResponse>(importListResponse.Content);
            var series = new List<ImportListItemInfo>();

            foreach (var result in jsonResponse.Results ?? [])
            {
                var item = result.Record?.Series;

                if (item == null || item.Id <= 0 || (result.Metadata?.UserRating ?? 0) < _settings.MinimumRating)
                {
                    continue;
                }

                series.Add(new ImportListItemInfo
                {
                    Title = item.Title,
                    ExternalLinks = new List<ExternalLink>
                    {
                        new ExternalLink { Name = "MangaUpdates", ExternalId = ToBase36(item.Id) }
                    }
                });
            }

            return series;
        }

        private static string ToBase36(long value)
        {
            var digits = new Stack<char>();

            do
            {
                digits.Push(Base36Digits[(int)(value % 36)]);
                value /= 36;
            }
            while (value > 0);

            return new string(digits.ToArray());
        }
    }
}
