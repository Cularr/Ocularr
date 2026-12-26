using System;
using System.Collections.Generic;
using NLog;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Hardcover
{
    public class HardcoverImport : OAuthImportListBase<HardcoverSettings>
    {
        private HardcoverParser _parser;

        public override string Name => "Hardcover";
        public override ImportListType ListType => ImportListType.Other;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromHours(6);
        public override TimeSpan RateLimit => TimeSpan.FromSeconds(1);
        public override int PageSize => HardcoverRequestGenerator.PageSize;
        public override bool MatchByTitle => true;

        protected override string OAuthPath => "oauth/hardcover/authorize";
        protected override string RenewUriPath => "oauth/hardcover/renew";

        public HardcoverImport(IImportListRepository netImportRepository, IHttpClient httpClient, IImportListStatusService importListStatusService, IConfigService configService, IParsingService parsingService, ILocalizationService localizationService, IOcularrCloudRequestBuilder requestBuilder, Logger logger)
            : base(netImportRepository, httpClient, importListStatusService, configService, parsingService, localizationService, requestBuilder, logger)
        {
        }

        protected override bool IsFullPage(IList<ImportListItemInfo> page)
        {
            return _parser != null && _parser.LastEntryCount >= PageSize;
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
    }
}
