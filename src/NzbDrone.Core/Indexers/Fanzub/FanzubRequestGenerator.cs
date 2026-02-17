using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.IndexerSearch.Definitions;

namespace NzbDrone.Core.Indexers.Fanzub
{
    public class FanzubRequestGenerator : IIndexerRequestGenerator
    {
        private static readonly Regex RemoveCharactersRegex = new Regex(@"[!?`]", RegexOptions.Compiled);

        public FanzubSettings Settings { get; set; }
        public int PageSize { get; set; }

        public FanzubRequestGenerator()
        {
            PageSize = 100;
        }

        public virtual IndexerPageableRequestChain GetRecentRequests()
        {
            var pageableRequests = new IndexerPageableRequestChain();

            pageableRequests.Add(GetPagedRequests(null));

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SingleChapterSearchCriteria searchCriteria)
        {
            return new IndexerPageableRequestChain();
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(VolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (Settings.SequentialFormatSearch && searchCriteria.VolumeNumber > 0)
            {
                var searchTitles = searchCriteria.CleanSceneTitles.SelectMany(v => GetVolumeSearchStrings(v, searchCriteria.VolumeNumber)).ToList();
                pageableRequests.Add(GetPagedRequests(string.Join("|", searchTitles)));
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

            var searchTitles = searchCriteria.CleanSceneTitles.SelectMany(v => GetTitleSearchStrings(v, searchCriteria.AbsoluteChapterNumber)).ToList();

            if (Settings.SequentialFormatSearch && searchCriteria.VolumeNumber > 0 && searchCriteria.ChapterNumber > 0)
            {
                searchTitles.AddRange(searchCriteria.CleanSceneTitles.SelectMany(v => GetTitleSearchStrings(v, searchCriteria.VolumeNumber, searchCriteria.ChapterNumber)).ToList());
            }

            pageableRequests.Add(GetPagedRequests(string.Join("|", searchTitles)));

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SequentialVolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (Settings.SequentialFormatSearch && searchCriteria.VolumeNumber > 0)
            {
                var searchTitles = searchCriteria.CleanSceneTitles.SelectMany(v => GetVolumeSearchStrings(v, searchCriteria.VolumeNumber)).ToList();
                pageableRequests.Add(GetPagedRequests(string.Join("|", searchTitles)));
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SpecialChapterSearchCriteria searchCriteria)
        {
            return new IndexerPageableRequestChain();
        }

        private IEnumerable<IndexerRequest> GetPagedRequests(string query)
        {
            var url = new StringBuilder();
            url.AppendFormat("{0}?cat=anime&max={1}", Settings.BaseUrl, PageSize);

            if (query.IsNotNullOrWhiteSpace())
            {
                url.AppendFormat("&q={0}", query);
            }

            yield return new IndexerRequest(url.ToString(), HttpAccept.Rss);
        }

        private IEnumerable<string> GetVolumeSearchStrings(string title, int volumeNumber)
        {
            var formats = new[] { "{0}%20S{1:00}", "{0}%20-%20S{1:00}" };

            return formats.Select(s => "\"" + string.Format(s, CleanTitle(title), volumeNumber) + "\"");
        }

        private IEnumerable<string> GetTitleSearchStrings(string title, int absoluteChapterNumber)
        {
            var formats = new[] { "{0}%20{1:00}", "{0}%20-%20{1:00}" };

            return formats.Select(s => "\"" + string.Format(s, CleanTitle(title), absoluteChapterNumber) + "\"");
        }

        private IEnumerable<string> GetTitleSearchStrings(string title, int volumeNumber, int chapterNumber)
        {
            var formats = new[] { "{0}%20S{1:00}E{2:00}", "{0}%20-%20S{1:00}E{2:00}" };

            return formats.Select(s => "\"" + string.Format(s, CleanTitle(title), volumeNumber, chapterNumber) + "\"");
        }

        private string CleanTitle(string title)
        {
            return RemoveCharactersRegex.Replace(title, "");
        }
    }
}
