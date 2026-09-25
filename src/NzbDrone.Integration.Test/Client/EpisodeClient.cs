using System.Collections.Generic;
using RestSharp;
using Sonarr.Api.V3.Chapters;

namespace NzbDrone.Integration.Test.Client
{
    public class ChapterClient : ClientBase<ChapterResource>
    {
        public ChapterClient(IRestClient restClient, string apiKey)
            : base(restClient, apiKey, "chapter")
        {
        }

        public List<ChapterResource> GetChaptersInSeries(int seriesId)
        {
            var request = BuildRequest("?seriesId=" + seriesId.ToString());
            return Get<List<ChapterResource>>(request);
        }

        public ChapterResource SetMonitored(ChapterResource chapter)
        {
            var request = BuildRequest(chapter.Id.ToString());
            request.AddJsonBody(chapter);
            return Put<ChapterResource>(request);
        }
    }
}
