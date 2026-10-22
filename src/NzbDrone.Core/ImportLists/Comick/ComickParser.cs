using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists.Exceptions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Comick
{
    public class ComickParser(ComickSettings settings) : IParseImportListResponse
    {
        private readonly ComickSettings _settings = settings;

        public string NextCursor { get; private set; }

        public IList<ImportListItemInfo> ParseResponse(ImportListResponse importListResponse)
        {
            NextCursor = null;

            if (importListResponse.Content.IsNullOrWhiteSpace() || !importListResponse.Content.TrimStart().StartsWith('{'))
            {
                throw new ImportListException(importListResponse, "Comick returned an unexpected response");
            }

            var jsonResponse = Json.Deserialize<ComickLibraryResponse>(importListResponse.Content);
            var series = new List<ImportListItemInfo>();

            NextCursor = jsonResponse.NextCursor;

            foreach (var entry in jsonResponse.Data ?? [])
            {
                if (entry.Hid.IsNullOrWhiteSpace() || (entry.Rating ?? 0) < _settings.MinimumRating)
                {
                    continue;
                }

                series.Add(new ImportListItemInfo
                {
                    Title = entry.Title,
                    ExternalLinks = new List<ExternalLink>
                    {
                        new ExternalLink { Name = "Comick", ExternalId = entry.Hid }
                    }
                });
            }

            return series;
        }
    }
}
