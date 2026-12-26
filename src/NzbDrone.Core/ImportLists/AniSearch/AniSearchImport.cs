using System;
using NLog;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.ImportLists.AniSearch
{
    public class AniSearchImport : OAuthImportListBase<AniSearchSettings>
    {
        public override string Name => "aniSearch";
        public override ImportListType ListType => ImportListType.Other;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromHours(6);

        protected override string OAuthPath => "oauth/anisearch/authorize";
        protected override string RenewUriPath => "oauth/anisearch/renew";
        protected override string RefreshTokenProperty => "SignIn";

        public AniSearchImport(IImportListRepository netImportRepository, IHttpClient httpClient, IImportListStatusService importListStatusService, IConfigService configService, IParsingService parsingService, ILocalizationService localizationService, IOcularrCloudRequestBuilder requestBuilder, Logger logger)
            : base(netImportRepository, httpClient, importListStatusService, configService, parsingService, localizationService, requestBuilder, logger)
        {
        }

        public override IParseImportListResponse GetParser()
        {
            return new AniSearchParser(Settings);
        }

        public override IImportListRequestGenerator GetRequestGenerator()
        {
            return new AniSearchRequestGenerator()
            {
                Settings = Settings,
            };
        }
    }
}
