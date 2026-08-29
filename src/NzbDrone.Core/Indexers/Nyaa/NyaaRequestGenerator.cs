using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Http;
using NzbDrone.Core.IndexerSearch.Definitions;

namespace NzbDrone.Core.Indexers.Nyaa
{
    public class NyaaRequestGenerator : IIndexerRequestGenerator
    {
        public NyaaSettings Settings { get; set; }

        public virtual IndexerPageableRequestChain GetRecentRequests()
        {
            var pageableRequests = new IndexerPageableRequestChain();

            pageableRequests.Add(GetPagedRequests(null));

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SingleChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            foreach (var searchTitle in searchCriteria.SceneTitles.Select(PrepareQuery))
            {
                AddChapterRequests(pageableRequests, searchTitle, searchCriteria.ChapterNumber, searchCriteria.VolumeNumber);
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(VolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (searchCriteria.VolumeNumber > 0)
            {
                foreach (var searchTitle in searchCriteria.SceneTitles.Select(PrepareQuery))
                {
                    AddVolumeRequests(pageableRequests, searchTitle, searchCriteria.VolumeNumber);
                }

                AddTitleTier(pageableRequests, searchCriteria.SceneTitles);
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(DailyChapterSearchCriteria searchCriteria)
        {
            return new IndexerPageableRequestChain();
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(DailyVolumeSearchCriteria searchCriteria)
        {
            return new IndexerPageableRequestChain();
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SequentialChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            foreach (var searchTitle in searchCriteria.SceneTitles.Select(PrepareQuery))
            {
                AddChapterRequests(pageableRequests, searchTitle, searchCriteria.ChapterNumber, searchCriteria.VolumeNumber);
            }

            return pageableRequests;
        }

        private void AddChapterRequests(IndexerPageableRequestChain pageableRequests, string searchTitle, decimal chapterNumber, int volumeNumber)
        {
            if (chapterNumber > 0)
            {
                pageableRequests.Add(GetPagedRequests($"{searchTitle}+{chapterNumber.ToString("0.##", CultureInfo.InvariantCulture)}"));

                if (chapterNumber < 10)
                {
                    pageableRequests.Add(GetPagedRequests($"{searchTitle}+{chapterNumber.ToString("00.##", CultureInfo.InvariantCulture)}"));
                }
            }

            if (Settings.SequentialFormatSearch && volumeNumber > 0 && chapterNumber > 0 && chapterNumber % 1 == 0)
            {
                pageableRequests.Add(GetPagedRequests($"{searchTitle}+s{volumeNumber:00}e{chapterNumber:00}"));
            }
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SequentialVolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            foreach (var sceneTitle in searchCriteria.SceneTitles)
            {
                var searchTitle = PrepareQuery(sceneTitle);

                if (searchCriteria.VolumeSceneTitles.Contains(sceneTitle, StringComparer.InvariantCultureIgnoreCase))
                {
                    // A volume title alias already identifies the volume, no need to add a volume number.
                    pageableRequests.Add(GetPagedRequests(searchTitle));
                }
                else if (searchCriteria.VolumeNumber > 0)
                {
                    AddVolumeRequests(pageableRequests, searchTitle, searchCriteria.VolumeNumber);
                }
            }

            if (searchCriteria.VolumeNumber > 0)
            {
                AddTitleTier(pageableRequests, searchCriteria.SceneTitles.Except(searchCriteria.VolumeSceneTitles, StringComparer.InvariantCultureIgnoreCase));
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SpecialChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            foreach (var queryTitle in searchCriteria.ChapterQueryTitles)
            {
                pageableRequests.Add(GetPagedRequests(PrepareQuery(queryTitle)));
            }

            return pageableRequests;
        }

        private void AddVolumeRequests(IndexerPageableRequestChain pageableRequests, string searchTitle, int volumeNumber)
        {
            pageableRequests.Add(GetPagedRequests($"{searchTitle}+v{volumeNumber:00}"));
            pageableRequests.Add(GetPagedRequests($"{searchTitle}+vol+{volumeNumber:00}"));
        }

        private void AddTitleTier(IndexerPageableRequestChain pageableRequests, IEnumerable<string> titles)
        {
            pageableRequests.AddTier();

            foreach (var searchTitle in titles.Select(PrepareQuery))
            {
                pageableRequests.Add(GetPagedRequests(searchTitle));
            }
        }

        private IEnumerable<IndexerRequest> GetPagedRequests(string term)
        {
            var baseUrl = $"{Settings.BaseUrl.TrimEnd('/')}/?page=rss{Settings.AdditionalParameters}";

            if (term != null)
            {
                baseUrl += "&term=" + term;
            }

            yield return new IndexerRequest(baseUrl, HttpAccept.Rss);
        }

        private string PrepareQuery(string query)
        {
            return query.Replace(' ', '+');
        }
    }
}
