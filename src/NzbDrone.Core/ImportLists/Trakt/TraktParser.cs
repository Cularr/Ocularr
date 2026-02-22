using System.Collections.Generic;
using System.Net;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists.Exceptions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Trakt
{
    public class TraktParser : IParseImportListResponse
    {
        private ImportListResponse _importResponse;

        public virtual IList<ImportListItemInfo> ParseResponse(ImportListResponse importResponse)
        {
            _importResponse = importResponse;

            var series = new List<ImportListItemInfo>();

            if (!PreProcess(_importResponse))
            {
                return series;
            }

            var traktResponses = STJson.Deserialize<List<TraktResponse>>(_importResponse.Content);

            // no series were returned
            if (traktResponses == null)
            {
                return series;
            }

            foreach (var traktResponse in traktResponses)
            {
                var ids = traktResponse.Show.Ids;
                var externalLinks = new List<ExternalLink>();

                if (ids.Imdb.IsNotNullOrWhiteSpace())
                {
                    externalLinks.Add(new ExternalLink { Name = "IMDb", ExternalId = ids.Imdb });
                }

                if (ids.Tmdb.GetValueOrDefault() > 0)
                {
                    externalLinks.Add(new ExternalLink { Name = "TMDB", ExternalId = ids.Tmdb.Value.ToString() });
                }

                if (ids.Tvdb.GetValueOrDefault() > 0)
                {
                    externalLinks.Add(new ExternalLink { Name = "TVDB", ExternalId = ids.Tvdb.Value.ToString() });
                }

                series.AddIfNotNull(new ImportListItemInfo()
                {
                    Title = traktResponse.Show.Title,
                    BakaId = ids.Baka.GetValueOrDefault(),
                    ExternalLinks = externalLinks
                });
            }

            return series;
        }

        protected virtual bool PreProcess(ImportListResponse netImportResponse)
        {
            if (netImportResponse.HttpResponse.StatusCode != HttpStatusCode.OK)
            {
                throw new ImportListException(netImportResponse, "Trakt API call resulted in an unexpected StatusCode [{0}]", netImportResponse.HttpResponse.StatusCode);
            }

            if (netImportResponse.HttpResponse.Headers.ContentType != null && netImportResponse.HttpResponse.Headers.ContentType.Contains("text/json") &&
                netImportResponse.HttpRequest.Headers.Accept != null && !netImportResponse.HttpRequest.Headers.Accept.Contains("text/json"))
            {
                throw new ImportListException(netImportResponse, "Trakt API responded with html content. Site is likely blocked or unavailable.");
            }

            return true;
        }
    }
}
