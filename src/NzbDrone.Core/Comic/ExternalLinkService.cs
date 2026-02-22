using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;

namespace NzbDrone.Core.Comic
{
    public interface IExternalLinkService
    {
        ExternalLink GetExternalLink(int id);
        List<ExternalLink> GetBySeriesId(int seriesId);
        ExternalLink FindBySeriesIdAndName(int seriesId, string name);
        ExternalLink FindByExternalId(string name, string externalId);

        Series FindSeriesByExternalId(string name, string externalId);
        void SyncExternalLinksForSeries(int seriesId, List<ExternalLink> externalLinks);
    }

    public class ExternalLinkService : IExternalLinkService
    {
        private readonly IExternalLinkRepository _externalLinkRepository;
        private readonly Lazy<ISeriesService> _seriesService;
        private readonly Logger _logger;
        private readonly ICachedDictionary<List<ExternalLink>> _seriesIdCache;

        public ExternalLinkService(IExternalLinkRepository externalLinkRepository,
                                   Lazy<ISeriesService> seriesService,
                                   ICacheManager cacheManager,
                                   Logger logger)
        {
            _externalLinkRepository = externalLinkRepository;
            _seriesService = seriesService;
            _logger = logger;
            _seriesIdCache = cacheManager.GetCacheDictionary<List<ExternalLink>>(GetType(), "series_id");
        }

        public ExternalLink GetExternalLink(int id)
        {
            return _externalLinkRepository.Get(id);
        }

        public List<ExternalLink> GetBySeriesId(int seriesId)
        {
            if (_seriesIdCache.Count == 0)
            {
                LoadCache();
            }

            var links = _seriesIdCache.Find(seriesId.ToString());

            if (links == null)
            {
                return new List<ExternalLink>();
            }

            return links;
        }

        public ExternalLink FindBySeriesIdAndName(int seriesId, string name)
        {
            return _externalLinkRepository.FindBySeriesIdAndName(seriesId, name);
        }

        public ExternalLink FindByExternalId(string name, string externalId)
        {
            return _externalLinkRepository.FindByExternalId(name, externalId);
        }

        public Series FindSeriesByExternalId(string name, string externalId)
        {
            var link = _externalLinkRepository.FindByExternalId(name, externalId);

            if (link == null)
            {
                return null;
            }

            return _seriesService.Value.GetSeries(link.SeriesId);
        }

        public void SyncExternalLinksForSeries(int seriesId, List<ExternalLink> externalLinks)
        {
            _logger.Debug("Syncing {0} external links for series {1}", externalLinks.Count, seriesId);

            var existingLinks = _externalLinkRepository.GetBySeriesId(seriesId);
            var newLinks = externalLinks.Where(l => l.Id == 0).ToList();
            var updatedLinks = externalLinks.Where(l => l.Id > 0).ToList();
            var deletedLinks = existingLinks.Where(e => !externalLinks.Any(l => l.Id == e.Id)).ToList();

            if (newLinks.Any())
            {
                foreach (var link in newLinks)
                {
                    link.SeriesId = seriesId;
                }

                _externalLinkRepository.InsertMany(newLinks);
            }

            if (updatedLinks.Any())
            {
                _externalLinkRepository.UpdateMany(updatedLinks);
            }

            if (deletedLinks.Any())
            {
                _externalLinkRepository.DeleteMany(deletedLinks.Select(l => l.Id).ToList());
            }

            LoadCache();
        }

        private void LoadCache()
        {
            var allLinks = _externalLinkRepository.All().ToList();
            var groupedBySeriesId = allLinks
                .GroupBy(link => link.SeriesId)
                .ToDictionary(group => group.Key.ToString(), group => group.ToList());

            _seriesIdCache.Update(groupedBySeriesId);
        }
    }
}
