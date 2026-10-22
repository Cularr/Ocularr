using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.ImportLists.Exceptions;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Kitsu
{
    public class KitsuImport : HttpImportListBase<KitsuSettings>
    {
        private KitsuParser _parser;

        public override string Name => "Kitsu";
        public override ImportListType ListType => ImportListType.Other;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromHours(6);
        public override int PageSize => KitsuRequestGenerator.PageSize;

        public KitsuImport(IHttpClient httpClient, IImportListStatusService importListStatusService, IConfigService configService, IParsingService parsingService, ILocalizationService localizationService, Logger logger)
            : base(httpClient, importListStatusService, configService, parsingService, localizationService, logger)
        {
        }

        public override IParseImportListResponse GetParser()
        {
            _parser = new KitsuParser(Settings);

            return _parser;
        }

        public override IImportListRequestGenerator GetRequestGenerator()
        {
            return new KitsuRequestGenerator()
            {
                Settings = Settings,
                UserId = GetUserId()
            };
        }

        protected override bool IsFullPage(IList<ImportListItemInfo> page)
        {
            return _parser != null && _parser.LastEntryCount >= PageSize;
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

        private string GetUserId()
        {
            var request = new HttpRequestBuilder(Settings.BaseUrl.Trim())
                .Resource("users")
                .AddQueryParam("filter[name]", Settings.Username.Trim())
                .AddQueryParam("fields[users]", "name")
                .Accept(KitsuRequestGenerator.JsonApi)
                .Build();

            var response = _httpClient.Execute(request);
            var userId = Json.Deserialize<KitsuUsersResponse>(response.Content)?.Data?.FirstOrDefault()?.Id;

            if (userId.IsNullOrWhiteSpace())
            {
                throw new ImportListException(new ImportListResponse(new ImportListRequest(request), response), "Kitsu user '{0}' not found", Settings.Username);
            }

            return userId;
        }
    }
}
