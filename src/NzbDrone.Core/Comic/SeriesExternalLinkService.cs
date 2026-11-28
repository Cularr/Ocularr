using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Comic
{
    public interface ISeriesExternalLinkService
    {
        ExternalLink GetExternalLink(int id);
        List<ExternalLink> GetBySeriesId(int seriesId);
        ExternalLink FindBySeriesIdAndName(int seriesId, string name);
        ExternalLink FindByExternalId(string name, string externalId);

        Series FindSeriesByExternalId(string name, string externalId);
        Series FindSeriesByUrl(string url);
        Series FindSeriesByLink(ExternalLink link);
        void SyncExternalLinksForSeries(int seriesId, List<ExternalLink> externalLinks);
    }

    public class SeriesExternalLinkService : ISeriesExternalLinkService, IHandleAsync<SeriesDeletedEvent>
    {
        private readonly ISeriesExternalLinkRepository _seriesExternalLinkRepository;
        private readonly Lazy<ISeriesService> _seriesService;
        private readonly Logger _logger;
        private readonly ICachedDictionary<List<ExternalLink>> _seriesIdCache;

        public SeriesExternalLinkService(ISeriesExternalLinkRepository seriesExternalLinkRepository,
                                   Lazy<ISeriesService> seriesService,
                                   ICacheManager cacheManager,
                                   Logger logger)
        {
            _seriesExternalLinkRepository = seriesExternalLinkRepository;
            _seriesService = seriesService;
            _logger = logger;
            _seriesIdCache = cacheManager.GetCacheDictionary<List<ExternalLink>>(GetType(), "series_id");
        }

        public ExternalLink GetExternalLink(int id)
        {
            return _seriesExternalLinkRepository.Get(id);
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
            return _seriesExternalLinkRepository.FindBySeriesIdAndName(seriesId, name);
        }

        public ExternalLink FindByExternalId(string name, string externalId)
        {
            return _seriesExternalLinkRepository.FindByExternalId(name, externalId);
        }

        public Series FindSeriesByExternalId(string name, string externalId)
        {
            var link = _seriesExternalLinkRepository.FindByExternalId(name, externalId);

            if (link == null)
            {
                return null;
            }

            return _seriesService.Value.GetSeries(link.SeriesId);
        }

        public Series FindSeriesByUrl(string url)
        {
            var link = _seriesExternalLinkRepository.FindByUrl(url);

            if (link == null)
            {
                return null;
            }

            return _seriesService.Value.GetSeries(link.SeriesId);
        }

        public Series FindSeriesByLink(ExternalLink link)
        {
            if (link.Name.IsNotNullOrWhiteSpace() && link.ExternalId.IsNotNullOrWhiteSpace())
            {
                var compactName = link.Name.Replace(" ", string.Empty);
                var series = FindSeriesByExternalId(link.Name, link.ExternalId) ??
                             (compactName != link.Name ? FindSeriesByExternalId(compactName, link.ExternalId) : null);

                if (series != null)
                {
                    return series;
                }
            }

            return Uri.TryCreate(link.Url, UriKind.Absolute, out _) ? FindSeriesByUrl(link.Url) : null;
        }

        public void SyncExternalLinksForSeries(int seriesId, List<ExternalLink> externalLinks)
        {
            _logger.Debug("Syncing {0} external links for series {1}", externalLinks.Count, seriesId);

            var storedLinks = _seriesExternalLinkRepository.GetBySeriesId(seriesId);
            var existingLinks = storedLinks.DistinctBy(LinkKey).ToDictionary(LinkKey);
            var deletedLinks = storedLinks.Except(existingLinks.Values).ToList();
            var newLinks = new List<ExternalLink>();
            var updatedLinks = new List<ExternalLink>();

            foreach (var link in externalLinks.DistinctBy(LinkKey))
            {
                if (!existingLinks.Remove(LinkKey(link), out var existing))
                {
                    link.SeriesId = seriesId;
                    newLinks.Add(link);
                    continue;
                }

                if (existing.Url != link.Url || existing.RelationshipType != link.RelationshipType)
                {
                    existing.Url = link.Url;
                    existing.RelationshipType = link.RelationshipType;
                    updatedLinks.Add(existing);
                }
            }

            deletedLinks.AddRange(existingLinks.Values);

            _seriesExternalLinkRepository.InsertMany(newLinks);
            _seriesExternalLinkRepository.UpdateMany(updatedLinks);
            _seriesExternalLinkRepository.DeleteMany(deletedLinks.Select(l => l.Id).ToList());

            if (newLinks.Any() || updatedLinks.Any() || deletedLinks.Any())
            {
                LoadCache();
            }
        }

        public void HandleAsync(SeriesDeletedEvent message)
        {
            foreach (var series in message.Series)
            {
                _seriesExternalLinkRepository.DeleteBySeriesId(series.Id);
            }

            LoadCache();
        }

        private static string LinkKey(ExternalLink link)
        {
            return $"{link.Name}|{link.ExternalId ?? link.Url}";
        }

        private void LoadCache()
        {
            var allLinks = _seriesExternalLinkRepository.All().ToList();
            var groupedBySeriesId = allLinks
                .GroupBy(link => link.SeriesId)
                .ToDictionary(group => group.Key.ToString(), group => group.ToList());

            _seriesIdCache.Update(groupedBySeriesId);
        }
    }
}
