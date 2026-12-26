using System;
using NLog;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.ImportLists.MangaBaka
{
    public class MangaBakaImport : OAuthImportListBase<MangaBakaSettings>
    {
        public override string Name => "MangaBaka";
        public override ImportListType ListType => ImportListType.Other;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromHours(6);
        public override int PageSize => MangaBakaRequestGenerator.PageSize;

        protected override string OAuthPath => "oauth/mangabaka/authorize";
        protected override string RenewUriPath => "oauth/mangabaka/renew";

        public MangaBakaImport(IImportListRepository netImportRepository, IHttpClient httpClient, IImportListStatusService importListStatusService, IConfigService configService, IParsingService parsingService, ILocalizationService localizationService, IOcularrCloudRequestBuilder requestBuilder, Logger logger)
            : base(netImportRepository, httpClient, importListStatusService, configService, parsingService, localizationService, requestBuilder, logger)
        {
        }

        public override IParseImportListResponse GetParser()
        {
            return new MangaBakaParser();
        }

        public override IImportListRequestGenerator GetRequestGenerator()
        {
            return new MangaBakaRequestGenerator()
            {
                Settings = Settings,
            };
        }
    }
}
