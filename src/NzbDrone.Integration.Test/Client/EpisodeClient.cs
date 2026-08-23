using System.Collections.Generic;
using RestSharp;
using Ocularr.Api.V3.Chapters;

namespace NzbDrone.Integration.Test.Client
{
    public class ChapterClient : ClientBase<WorkResource>
    {
        public ChapterClient(IRestClient restClient, string apiKey)
            : base(restClient, apiKey, "chapter")
        {
        }

        public List<WorkResource> GetChaptersInSeries(int seriesId)
        {
            var request = BuildRequest("?seriesId=" + seriesId.ToString());
            return Get<List<WorkResource>>(request);
        }

        public WorkResource SetMonitored(WorkResource chapter)
        {
            var request = BuildRequest(chapter.Id.ToString());
            request.AddJsonBody(chapter);
            return Put<WorkResource>(request);
        }
    }
}
