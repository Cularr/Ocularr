using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Http;
using NzbDrone.Core.IndexerSearch.Definitions;

namespace NzbDrone.Core.Indexers.BroadcastheNet
{
    public class BroadcastheNetRequestGenerator : IIndexerRequestGenerator
    {
        public int MaxPages { get; set; }
        public int PageSize { get; set; }
        public BroadcastheNetSettings Settings { get; set; }

        public int? LastRecentTorrentId { get; set; }

        public BroadcastheNetRequestGenerator()
        {
            MaxPages = 10;
            PageSize = 100;
        }

        public virtual IndexerPageableRequestChain GetRecentRequests()
        {
            var pageableRequests = new IndexerPageableRequestChain();

            if (LastRecentTorrentId is > 0)
            {
                pageableRequests.Add(GetPagedRequests(MaxPages, new BroadcastheNetTorrentQuery
                {
                    Id = ">=" + (LastRecentTorrentId.Value - 100)
                }));
            }

            pageableRequests.AddTier(GetPagedRequests(MaxPages, new BroadcastheNetTorrentQuery
            {
                Age = "<=86400"
            }));

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SingleChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();
            var parameters = new BroadcastheNetTorrentQuery();

            if (AddSeriesSearchParameters(parameters, searchCriteria))
            {
                foreach (var chapter in searchCriteria.Chapters)
                {
                    parameters = parameters.Clone();

                    parameters.Category = "Chapter";
                    parameters.Name = chapter.ChapterNumber is > 0 and < 100
                        ? $"S{chapter.VolumeNumber:00}%E%{chapter.ChapterNumber:00}%"
                        : $"S{chapter.VolumeNumber:00}%E{chapter.ChapterNumber:00}%";

                    pageableRequests.Add(GetPagedRequests(MaxPages, parameters));
                }
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(VolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();
            var parameters = new BroadcastheNetTorrentQuery();

            if (AddSeriesSearchParameters(parameters, searchCriteria))
            {
                foreach (var volumeNumber in searchCriteria.Chapters.Select(v => v.VolumeNumber).Distinct())
                {
                    parameters.Category = "Volume";
                    parameters.Name = $"Volume {volumeNumber}%";

                    pageableRequests.Add(GetPagedRequests(MaxPages, parameters));

                    parameters = parameters.Clone();

                    parameters.Category = "Chapter";
                    parameters.Name = $"S{volumeNumber:00}E%";

                    pageableRequests.Add(GetPagedRequests(MaxPages, parameters));
                }
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(DailyChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();
            var parameters = new BroadcastheNetTorrentQuery();

            if (AddSeriesSearchParameters(parameters, searchCriteria))
            {
                parameters.Category = "Chapter";
                parameters.Name = searchCriteria.ReleaseDate.ToString("yyyy.MM.dd");

                pageableRequests.Add(GetPagedRequests(MaxPages, parameters));

                pageableRequests.AddTier();

                foreach (var chapter in searchCriteria.Chapters)
                {
                    parameters = parameters.Clone();

                    parameters.Category = "Chapter";
                    parameters.Name = $"S{chapter.VolumeNumber:00}E{chapter.ChapterNumber:00}";

                    pageableRequests.Add(GetPagedRequests(MaxPages, parameters));
                }
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(DailyVolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();
            var parameters = new BroadcastheNetTorrentQuery();

            if (AddSeriesSearchParameters(parameters, searchCriteria))
            {
                parameters.Category = "Chapter";
                parameters.Name = $"{searchCriteria.Year}%";

                pageableRequests.Add(GetPagedRequests(MaxPages, parameters));

                pageableRequests.AddTier();

                foreach (var chapter in searchCriteria.Chapters)
                {
                    parameters = parameters.Clone();

                    parameters.Category = "Chapter";
                    parameters.Name = $"S{chapter.VolumeNumber:00}E{chapter.ChapterNumber:00}";

                    pageableRequests.Add(GetPagedRequests(MaxPages, parameters));
                }
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(AnimeChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();
            var parameters = new BroadcastheNetTorrentQuery();

            if (AddSeriesSearchParameters(parameters, searchCriteria))
            {
                foreach (var chapter in searchCriteria.Chapters)
                {
                    parameters = parameters.Clone();

                    parameters.Category = "Chapter";
                    parameters.Name = chapter.ChapterNumber is > 0 and < 100
                        ? $"S{chapter.VolumeNumber:00}E%{chapter.ChapterNumber:00}"
                        : $"S{chapter.VolumeNumber:00}E{chapter.ChapterNumber:00}";

                    pageableRequests.Add(GetPagedRequests(MaxPages, parameters));
                }

                foreach (var volumeNumber in searchCriteria.Chapters.Select(v => v.VolumeNumber).Distinct())
                {
                    parameters = parameters.Clone();

                    parameters.Category = "Volume";
                    parameters.Name = $"Volume {volumeNumber}%";

                    pageableRequests.Add(GetPagedRequests(MaxPages, parameters));
                }
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(AnimeVolumeSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();
            var parameters = new BroadcastheNetTorrentQuery();

            if (AddSeriesSearchParameters(parameters, searchCriteria))
            {
                foreach (var volumeNumber in searchCriteria.Chapters.Select(v => v.VolumeNumber).Distinct())
                {
                    parameters.Category = "Volume";
                    parameters.Name = $"Volume {volumeNumber}%";

                    pageableRequests.Add(GetPagedRequests(MaxPages, parameters));

                    parameters = parameters.Clone();

                    parameters.Category = "Chapter";
                    parameters.Name = $"S{volumeNumber:00}E%";

                    pageableRequests.Add(GetPagedRequests(MaxPages, parameters));
                }
            }

            return pageableRequests;
        }

        public virtual IndexerPageableRequestChain GetSearchRequests(SpecialChapterSearchCriteria searchCriteria)
        {
            var pageableRequests = new IndexerPageableRequestChain();
            var parameters = new BroadcastheNetTorrentQuery();

            if (AddSeriesSearchParameters(parameters, searchCriteria))
            {
                var chapterQueryTitle = searchCriteria.Chapters.Where(e => !string.IsNullOrWhiteSpace(e.Title))
                    .Select(e => SearchCriteriaBase.GetCleanSceneTitle(e.Title))
                    .ToArray();

                foreach (var queryTitle in chapterQueryTitle)
                {
                    parameters = parameters.Clone();

                    parameters.Category = "Chapter";
                    parameters.Name = $"%{queryTitle}%";

                    pageableRequests.Add(GetPagedRequests(MaxPages, parameters));
                }
            }

            return pageableRequests;
        }

        private bool AddSeriesSearchParameters(BroadcastheNetTorrentQuery parameters, SearchCriteriaBase searchCriteria)
        {
            if (searchCriteria.Series.BakaId != 0)
            {
                parameters.Baka = $"{searchCriteria.Series.BakaId}";
                return true;
            }

            // BTN is very neatly managed, so it's unlikely they map tvrage/baka wrongly.
            return false;
        }

        private IEnumerable<IndexerRequest> GetPagedRequests(int maxPages, BroadcastheNetTorrentQuery parameters)
        {
            var builder = new JsonRpcRequestBuilder(Settings.BaseUrl)
                .Call("getTorrents", Settings.ApiKey, parameters, PageSize, 0);
            builder.SuppressHttpError = true;

            for (var page = 0; page < maxPages; page++)
            {
                builder.JsonParameters[3] = page * PageSize;

                yield return new IndexerRequest(builder.Build());
            }
        }
    }
}
