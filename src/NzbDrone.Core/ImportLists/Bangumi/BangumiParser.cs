using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.ImportLists.Bangumi
{
    public class BangumiParser(BangumiSettings settings) : IParseImportListResponse
    {
        private readonly BangumiSettings _settings = settings;

        public IList<ImportListItemInfo> ParseResponse(ImportListResponse importListResponse)
        {
            if ((BangumiListType)_settings.ListType == BangumiListType.Index)
            {
                return (Json.Deserialize<BangumiIndexResponse>(importListResponse.Content)?.Data ?? new List<BangumiIndexSubject>())
                    .Select(s => CreateItem(s.Id, s))
                    .ToList();
            }

            return (Json.Deserialize<BangumiCollectionsResponse>(importListResponse.Content)?.Data ?? new List<BangumiCollection>())
                .Select(c => CreateItem(c.SubjectId, c.Subject))
                .ToList();
        }

        private static ImportListItemInfo CreateItem(int subjectId, BangumiSubject subject)
        {
            return new ImportListItemInfo
            {
                Title = subject?.Name.IsNotNullOrWhiteSpace() == true ? subject.Name : subject?.NameCn,
                ExternalLinks = new List<ExternalLink>
                {
                    new ExternalLink { Name = "Bangumi", ExternalId = subjectId.ToString() }
                }
            };
        }
    }
}
