using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using Newtonsoft.Json;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.ImportLists.Exceptions;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.MangaUpdates
{
    public class MangaUpdatesImport : HttpImportListBase<MangaUpdatesSettings>
    {
        public override string Name => "MangaUpdates";
        public override ImportListType ListType => ImportListType.Other;
        public override TimeSpan MinRefreshInterval => TimeSpan.FromHours(6);

        public MangaUpdatesImport(IHttpClient httpClient, IImportListStatusService importListStatusService, IConfigService configService, IParsingService parsingService, ILocalizationService localizationService, Logger logger)
            : base(httpClient, importListStatusService, configService, parsingService, localizationService, logger)
        {
        }

        public override IParseImportListResponse GetParser()
        {
            return new MangaUpdatesParser(Settings);
        }

        public override IImportListRequestGenerator GetRequestGenerator()
        {
            return new MangaUpdatesRequestGenerator()
            {
                Settings = Settings,
                SessionToken = Login()
            };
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

        private string Login()
        {
            var request = new HttpRequestBuilder(Settings.BaseUrl.Trim())
                .Resource("account/login")
                .Accept(HttpAccept.Json)
                .Build();

            request.Method = HttpMethod.Put;
            request.Headers.ContentType = "application/json";
            request.SetContent(new { username = Settings.Username, password = Settings.Password }.ToJson(Formatting.None));

            var response = _httpClient.Execute(request);
            var token = Json.Deserialize<MangaUpdatesLoginResponse>(response.Content)?.Context?.SessionToken;

            if (token.IsNullOrWhiteSpace())
            {
                throw new ImportListException(new ImportListResponse(new ImportListRequest(request), response), "MangaUpdates login returned no session token");
            }

            return token;
        }
    }
}
