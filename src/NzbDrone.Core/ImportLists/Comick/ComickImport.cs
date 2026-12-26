using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using NLog;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Comick
{
    public class ComickImport : OAuthImportListBase<ComickSettings>
    {
        private readonly IImportListItemService _importListItemService;
        private ComickParser _parser;
        private HashSet<string> _resolvedHids;

        public override string Name => "Comick";
        public override ImportListType ListType => ImportListType.Other;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromHours(6);
        public override TimeSpan RateLimit => TimeSpan.FromSeconds(1);
        public override int PageSize => ComickRequestGenerator.PageSize;

        protected override string OAuthPath => "oauth/comick/authorize";
        protected override string RenewUriPath => "oauth/comick/renew";

        public ComickImport(IImportListRepository netImportRepository, IImportListItemService importListItemService, IHttpClient httpClient, IImportListStatusService importListStatusService, IConfigService configService, IParsingService parsingService, ILocalizationService localizationService, IOcularrCloudRequestBuilder requestBuilder, Logger logger)
            : base(netImportRepository, httpClient, importListStatusService, configService, parsingService, localizationService, requestBuilder, logger)
        {
            _importListItemService = importListItemService;
        }

        public override ImportListFetchResult Fetch()
        {
            _resolvedHids = GetResolvedHids();

            return base.Fetch();
        }

        public override IParseImportListResponse GetParser()
        {
            _parser = new ComickParser(Settings);

            return _parser;
        }

        public override IImportListRequestGenerator GetRequestGenerator()
        {
            return new ComickRequestGenerator
            {
                Settings = Settings,
                NextCursor = () => _parser?.NextCursor
            };
        }

        protected override bool IsFullPage(IList<ImportListItemInfo> page)
        {
            return _parser?.NextCursor.IsNotNullOrWhiteSpace() == true;
        }

        protected override IList<ImportListItemInfo> FetchPage(ImportListRequest request, IParseImportListResponse parser)
        {
            var page = base.FetchPage(request, parser);

            foreach (var item in page.DistinctBy(i => i.ExternalLinks.Single().ExternalId))
            {
                var hid = item.ExternalLinks.Single().ExternalId;

                if (_resolvedHids?.Contains(hid) != true)
                {
                    item.ExternalLinks.InsertRange(0, GetTrackerLinks(hid));
                }
            }

            return page;
        }

        private HashSet<string> GetResolvedHids()
        {
            if (Definition.Id <= 0)
            {
                return new HashSet<string>();
            }

            return _importListItemService.GetAllForLists(new List<int> { Definition.Id })
                .Where(i => i.ForeignSeriesId != Guid.Empty && i.ExternalLinks != null)
                .SelectMany(i => i.ExternalLinks)
                .Where(l => l.Name == "Comick" && l.ExternalId.IsNotNullOrWhiteSpace())
                .Select(l => l.ExternalId)
                .ToHashSet();
        }

        private List<ExternalLink> GetTrackerLinks(string hid)
        {
            var request = new HttpRequestBuilder(Settings.BaseUrl.Trim())
                .Resource("integrations/v1/titles/{hid}")
                .SetSegment("hid", hid)
                .Accept(HttpAccept.Json)
                .Build();

            request.Headers.Add("Authorization", $"Bearer {Settings.AccessToken}");
            request.SuppressHttpErrorStatusCodes = new[] { HttpStatusCode.NotFound };
            request.RateLimit = RateLimit;

            var response = _httpClient.Execute(request);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.Debug("Comick title {0} not found", hid);
                return new List<ExternalLink>();
            }

            var ids = Json.Deserialize<ComickTitleResponse>(response.Content)?.Data?.ExternalIds;
            var links = new List<ExternalLink>();

            if (ids == null)
            {
                return links;
            }

            AddLink(links, "MangaBaka", ids.MangaBaka);
            AddLink(links, "AniList", ids.AniList);
            AddLink(links, "MyAnimeList", ids.MyAnimeList);
            AddLink(links, "MangaUpdates", ids.MangaUpdates);

            return links;
        }

        private static void AddLink(List<ExternalLink> links, string name, string id)
        {
            if (id.IsNotNullOrWhiteSpace())
            {
                links.Add(new ExternalLink { Name = name, ExternalId = id.Trim() });
            }
        }
    }
}
