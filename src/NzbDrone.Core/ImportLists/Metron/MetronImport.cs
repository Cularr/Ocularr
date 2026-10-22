using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Metron
{
    public class MetronImport : HttpImportListBase<MetronSettings>
    {
        private MetronParser _parser;

        public override string Name => "Metron";
        public override ImportListType ListType => ImportListType.Other;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromHours(6);
        public override TimeSpan RateLimit => TimeSpan.FromSeconds(3);
        public override int PageSize => MetronRequestGenerator.PageSize;

        public MetronImport(IHttpClient httpClient, IImportListStatusService importListStatusService, IConfigService configService, IParsingService parsingService, ILocalizationService localizationService, Logger logger)
            : base(httpClient, importListStatusService, configService, parsingService, localizationService, logger)
        {
        }

        public override IParseImportListResponse GetParser()
        {
            _parser = new MetronParser(Settings);

            return _parser;
        }

        public override IImportListRequestGenerator GetRequestGenerator()
        {
            return new MetronRequestGenerator
            {
                Settings = Settings
            };
        }

        protected override bool IsFullPage(IList<ImportListItemInfo> page)
        {
            return _parser != null && _parser.HasNextPage;
        }

        protected override IList<ImportListItemInfo> CleanupListItems(IEnumerable<ImportListItemInfo> releases)
        {
            var result = releases.DistinctBy(r => r.ExternalLinks.Single().ExternalId).ToList();

            result.ForEach(c =>
            {
                c.ImportListId = Definition.Id;
                c.ImportList = Definition.Name;
            });

            return result;
        }
    }
}
