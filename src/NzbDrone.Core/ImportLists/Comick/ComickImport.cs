using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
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
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.Comick
{
    public class ComickImport : HttpImportListBase<ComickSettings>
    {
        public const string OAuthPath = "oauth/comick/authorize";
        public const string RenewUriPath = "oauth/comick/renew";

        private readonly IImportListRepository _importListRepository;
        private readonly IImportListItemService _importListItemService;
        private readonly IHttpRequestBuilderFactory _requestBuilder;
        private ComickParser _parser;
        private HashSet<string> _resolvedHids;

        public override string Name => "Comick";
        public override ImportListType ListType => ImportListType.Other;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromHours(6);
        public override TimeSpan RateLimit => TimeSpan.FromSeconds(1);
        public override int PageSize => ComickRequestGenerator.PageSize;

        public ComickImport(IImportListRepository netImportRepository, IImportListItemService importListItemService, IHttpClient httpClient, IImportListStatusService importListStatusService, IConfigService configService, IParsingService parsingService, ILocalizationService localizationService, IOcularrCloudRequestBuilder requestBuilder, Logger logger)
            : base(httpClient, importListStatusService, configService, parsingService, localizationService, logger)
        {
            _importListRepository = netImportRepository;
            _importListItemService = importListItemService;
            _requestBuilder = requestBuilder.Services;
        }

        public override ImportListFetchResult Fetch()
        {
            if (Settings.Expires < DateTime.UtcNow.AddMinutes(5))
            {
                RefreshToken();
            }

            _resolvedHids = GetResolvedHids();

            return FetchItems(g => g.GetListItems());
        }

        public override object RequestAction(string action, IDictionary<string, string> query)
        {
            if (action == "startOAuth")
            {
                var request = _requestBuilder.Create()
                    .Resource(OAuthPath)
                    .AddQueryParam("state", query["callbackUrl"])
                    .Build();

                return new
                {
                    OauthUrl = request.Url.ToString()
                };
            }
            else if (action == "getOAuthToken")
            {
                return new
                {
                    accessToken = query["access_token"],
                    expires = DateTime.UtcNow.AddSeconds(int.Parse(query["expires_in"])),
                    refreshToken = query["refresh_token"]
                };
            }

            return new { };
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

        protected override IList<ImportListItemInfo> CleanupListItems(IEnumerable<ImportListItemInfo> releases)
        {
            var result = releases.DistinctBy(r => r.ExternalLinks.Last().ExternalId).ToList();

            result.ForEach(c =>
            {
                c.ImportListId = Definition.Id;
                c.ImportList = Definition.Name;
            });

            return result;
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

        private void RefreshToken()
        {
            _logger.Trace("Refreshing Token");

            Settings.Validate().Filter("RefreshToken").ThrowOnError();

            var httpReq = _requestBuilder.Create()
                .Resource(RenewUriPath)
                .AddQueryParam("refresh_token", Settings.RefreshToken)
                .Build();
            try
            {
                var httpResp = _httpClient.Get<ComickAuthToken>(httpReq);

                if (httpResp?.Resource != null)
                {
                    var token = httpResp.Resource;
                    Settings.AccessToken = token.AccessToken;
                    Settings.Expires = DateTime.UtcNow.AddSeconds(token.ExpiresIn);
                    Settings.RefreshToken = token.RefreshToken ?? Settings.RefreshToken;

                    if (Definition.Id > 0)
                    {
                        _importListRepository.UpdateSettings((ImportListDefinition)Definition);
                    }
                }
            }
            catch (HttpRequestException)
            {
                _logger.Error("Error trying to refresh Comick access token.");
            }
        }
    }
}
