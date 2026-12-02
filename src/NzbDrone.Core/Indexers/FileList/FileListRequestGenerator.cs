using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.IndexerSearch.Definitions;

namespace NzbDrone.Core.Indexers.FileList
{
    public class FileListRequestGenerator : IIndexerRequestGenerator
    {
        public FileListSettings Settings { get; set; }

        public virtual IndexerPageableRequestChain GetRecentRequests()
        {
            var pageableRequests = new IndexerPageableRequestChain();

            pageableRequests.Add(GetRequest("latest-torrents", Settings.Categories, ""));

            return pageableRequests;
        }

        public IndexerPageableRequestChain GetSearchRequests(SingleChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            AddChapterRequests(pageableRequests, searchCriteria, searchCriteria.ChapterNumber);

            return pageableRequests;
        }

        public IndexerPageableRequestChain GetSearchRequests(VolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            AddVolumeRequests(pageableRequests, searchCriteria, searchCriteria.VolumeNumber);

            return pageableRequests;
        }

        public IndexerPageableRequestChain GetSearchRequests(ChronologicalChapterSearchCriteria searchCriteria)
        {
            return new IndexerPageableRequestChain();
        }

        public IndexerPageableRequestChain GetSearchRequests(ChronologicalVolumeSearchCriteria searchCriteria)
        {
            return new IndexerPageableRequestChain();
        }

        public IndexerPageableRequestChain GetSearchRequests(SequentialChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            AddChapterRequests(pageableRequests, searchCriteria, searchCriteria.ChapterNumber);

            return pageableRequests;
        }

        public IndexerPageableRequestChain GetSearchRequests(SequentialVolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            AddVolumeRequests(pageableRequests, searchCriteria, searchCriteria.VolumeNumber);

            return pageableRequests;
        }

        public IndexerPageableRequestChain GetSearchRequests(SpecialChapterSearchCriteria searchCriteria)
        {
            return new IndexerPageableRequestChain();
        }

        private void AddChapterRequests(IndexerPageableRequestChain chain, SearchCriteriaBase searchCriteria, decimal chapterNumber)
        {
            if (chapterNumber < 0)
            {
                return;
            }

            AddNameRequests(chain, searchCriteria, chapterNumber.ToString("0.##", CultureInfo.InvariantCulture));

            if (chapterNumber < 10)
            {
                AddNameRequests(chain, searchCriteria, chapterNumber.ToString("00.##", CultureInfo.InvariantCulture));
            }
        }

        private void AddVolumeRequests(IndexerPageableRequestChain chain, SearchCriteriaBase searchCriteria, int volumeNumber)
        {
            if (volumeNumber <= 0)
            {
                return;
            }

            AddNameRequests(chain, searchCriteria, $"v{volumeNumber:00}");
            AddNameRequests(chain, searchCriteria, $"vol {volumeNumber:00}");
        }

        private void AddNameRequests(IndexerPageableRequestChain chain, SearchCriteriaBase searchCriteria, string term)
        {
            foreach (var sceneTitle in searchCriteria.SceneTitles)
            {
                chain.Add(GetRequest("search-torrents", Settings.Categories, string.Format("&type=name&query={0}", Uri.EscapeDataString($"{sceneTitle.Trim()} {term}"))));
            }
        }

        private IEnumerable<IndexerRequest> GetRequest(string searchType, IEnumerable<int> categories, string parameters)
        {
            if (categories.Empty())
            {
                yield break;
            }

            var categoriesQuery = string.Join(",", categories.Distinct());

            var baseUrl = string.Format("{0}/api.php?action={1}&category={2}{3}", Settings.BaseUrl.TrimEnd('/'), searchType, categoriesQuery, parameters);

            var request = new IndexerRequest(baseUrl, HttpAccept.Json);
            request.HttpRequest.Credentials = new BasicNetworkCredential(Settings.Username.Trim(), Settings.Passkey.Trim());

            yield return request;
        }
    }
}
