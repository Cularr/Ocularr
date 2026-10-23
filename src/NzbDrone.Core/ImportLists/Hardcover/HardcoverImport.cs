using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using NLog;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.Hardcover
{
    public class HardcoverImport : HttpImportListBase<HardcoverSettings>
    {
        public const string OAuthPath = "oauth/hardcover/authorize";
        public const string RenewUriPath = "oauth/hardcover/renew";

        private HardcoverParser _parser;

        public override string Name => "Hardcover";
        public override ImportListType ListType => ImportListType.Other;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromHours(6);
        public override TimeSpan RateLimit => TimeSpan.FromSeconds(1);
        public override int PageSize => HardcoverRequestGenerator.PageSize;
        public override bool MatchByTitle => true;

        private readonly IImportListRepository _importListRepository;
        private readonly IHttpRequestBuilderFactory _requestBuilder;

        public HardcoverImport(IImportListRepository netImportRepository, IHttpClient httpClient, IImportListStatusService importListStatusService, IConfigService configService, IParsingService parsingService, ILocalizationService localizationService, IOcularrCloudRequestBuilder requestBuilder, Logger logger)
            : base(httpClient, importListStatusService, configService, parsingService, localizationService, logger)
        {
            _importListRepository = netImportRepository;
            _requestBuilder = requestBuilder.Services;
        }

        public override ImportListFetchResult Fetch()
        {
            if (Settings.Expires < DateTime.UtcNow.AddMinutes(5))
            {
                RefreshToken();
            }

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

        protected override bool IsFullPage(IList<ImportListItemInfo> page)
        {
            return _parser != null && _parser.LastEntryCount >= PageSize;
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

        public override IParseImportListResponse GetParser()
        {
            _parser = new HardcoverParser();

            return _parser;
        }

        public override IImportListRequestGenerator GetRequestGenerator()
        {
            return new HardcoverRequestGenerator()
            {
                Settings = Settings,
            };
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
                var httpResp = _httpClient.Get<HardcoverAuthToken>(httpReq);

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
            catch (HttpException)
            {
                _logger.Warn("Error refreshing Hardcover access token");
            }
            catch (HttpRequestException)
            {
                _logger.Warn("Error refreshing Hardcover access token");
            }
        }
    }
}
