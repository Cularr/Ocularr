using System;
using System.Collections.Generic;
using NLog;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.AniList
{
    public abstract class AniListImportBase<TSettings> : HttpImportListBase<TSettings>
    where TSettings : AniListSettingsBase<TSettings>, new()
    {
        public override ImportListType ListType => ImportListType.Other;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromHours(12);

        public const string OAuthPath = "oauth/anilist/authorize";
        public const string RenewUriPath = "oauth/anilist/renew";

        protected IImportListRepository _importListRepository;
        private readonly IHttpRequestBuilderFactory _requestBuilder;

        protected AniListImportBase(IImportListRepository netImportRepository,
                            IHttpClient httpClient,
                            IImportListStatusService importListStatusService,
                            IConfigService configService,
                            IParsingService parsingService,
                            ILocalizationService localizationService,
                            IOcularrCloudRequestBuilder requestBuilder,
                            Logger logger)
            : base(httpClient, importListStatusService, configService, parsingService, localizationService, logger)
        {
            _importListRepository = netImportRepository;
            _requestBuilder = requestBuilder.Services;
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
                    refreshToken = query["refresh_token"],
                };
            }

            return new { };
        }

        public override ImportListFetchResult Fetch()
        {
            CheckToken();
            return base.Fetch();
        }

        protected void CheckToken()
        {
            Settings.Validate().Filter("AccessToken", "RefreshToken").ThrowOnError();
            _logger.Trace("Access token expires at {0}", Settings.Expires);

            if (Settings.Expires < DateTime.UtcNow.AddMinutes(5))
            {
                _logger.Trace("Refreshing Token");

                Settings.Validate().Filter("RefreshToken").ThrowOnError();

                var request = _requestBuilder.Create()
                    .Resource(RenewUriPath)
                    .AddQueryParam("refresh_token", Settings.RefreshToken)
                    .Build();

                try
                {
                    var response = _httpClient.Get<RefreshRequestResponse>(request);

                    if (response != null && response.Resource != null)
                    {
                        var token = response.Resource;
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
                    _logger.Warn($"Error refreshing access token");
                }
            }
        }
    }
}
