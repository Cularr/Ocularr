using System.Collections.Generic;
using System.Net;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists.Exceptions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Simkl
{
    public class SimklParser : IParseImportListResponse
    {
        private ImportListResponse _importResponse;
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(SimklParser));

        public virtual IList<ImportListItemInfo> ParseResponse(ImportListResponse importResponse)
        {
            _importResponse = importResponse;

            var series = new List<ImportListItemInfo>();

            if (!PreProcess(_importResponse))
            {
                return series;
            }

            var jsonResponse = Json.Deserialize<SimklResponse>(_importResponse.Content);

            // no shows were returned
            if (jsonResponse == null)
            {
                return series;
            }

            if (jsonResponse.Anime != null)
            {
                foreach (var show in jsonResponse.Anime)
                {
                    if (!(show.AnimeType is SimklAnimeType.Tv or SimklAnimeType.Ona or SimklAnimeType.Ova or SimklAnimeType.Special))
                    {
                        Logger.Warn("Skipping info grabbing for '{0}' because it is an unsupported content type.", show.Show.Title);
                        continue;
                    }

                    var animeLinks = new List<ExternalLink>();

                    if (show.Show.Ids.Imdb.IsNotNullOrWhiteSpace())
                    {
                        animeLinks.Add(new ExternalLink { Name = "IMDb", ExternalId = show.Show.Ids.Imdb });
                    }

                    if (int.TryParse(show.Show.Ids.Mal, out var malId) && malId > 0)
                    {
                        animeLinks.Add(new ExternalLink { Name = "MyAnimeList", ExternalId = malId.ToString() });
                    }

                    if (int.TryParse(show.Show.Ids.Tvdb, out var tvdbId) && tvdbId > 0)
                    {
                        animeLinks.Add(new ExternalLink { Name = "TVDB", ExternalId = tvdbId.ToString() });
                    }

                    series.AddIfNotNull(new ImportListItemInfo()
                    {
                        Title = show.Show.Title,
                        BakaId = int.TryParse(show.Show.Ids.Baka, out var bakaId) ? bakaId : 0,
                        ExternalLinks = animeLinks
                    });
                }
            }

            if (jsonResponse.Shows != null)
            {
                foreach (var show in jsonResponse.Shows)
                {
                    var showLinks = new List<ExternalLink>();

                    if (show.Show.Ids.Imdb.IsNotNullOrWhiteSpace())
                    {
                        showLinks.Add(new ExternalLink { Name = "IMDb", ExternalId = show.Show.Ids.Imdb });
                    }

                    if (int.TryParse(show.Show.Ids.Tvdb, out var tvdbId) && tvdbId > 0)
                    {
                        showLinks.Add(new ExternalLink { Name = "TVDB", ExternalId = tvdbId.ToString() });
                    }

                    series.AddIfNotNull(new ImportListItemInfo()
                    {
                        Title = show.Show.Title,
                        BakaId = int.TryParse(show.Show.Ids.Baka, out var bakaId) ? bakaId : 0,
                        ExternalLinks = showLinks
                    });
                }
            }

            return series;
        }

        protected virtual bool PreProcess(ImportListResponse netImportResponse)
        {
            if (netImportResponse.HttpResponse.StatusCode != HttpStatusCode.OK)
            {
                throw new ImportListException(netImportResponse, "Simkl API call resulted in an unexpected StatusCode [{0}]", netImportResponse.HttpResponse.StatusCode);
            }

            if (netImportResponse.HttpResponse.Headers.ContentType != null && netImportResponse.HttpResponse.Headers.ContentType.Contains("text/json") &&
                netImportResponse.HttpRequest.Headers.Accept != null && !netImportResponse.HttpRequest.Headers.Accept.Contains("text/json"))
            {
                throw new ImportListException(netImportResponse, "Simkl API responded with html content. Site is likely blocked or unavailable.");
            }

            return true;
        }
    }
}
