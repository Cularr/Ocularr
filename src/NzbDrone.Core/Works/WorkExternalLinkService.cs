using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Works
{
    public interface IWorkExternalLinkService
    {
        void SyncLinks(List<Work> storedWorks, List<Work> remoteWorks);
        IEnumerable<Series> FindSeriesByLink(ExternalLink link);
        IEnumerable<Series> FindSeriesByIsbn(string isbn);
    }

    public class WorkExternalLinkService : IWorkExternalLinkService
    {
        private readonly IWorkExternalLinkRepository _workExternalLinkRepository;
        private readonly IWorkLinkRepository _workLinkRepository;
        private readonly Lazy<ISeriesService> _seriesService;
        private readonly Logger _logger;

        public WorkExternalLinkService(IWorkExternalLinkRepository workExternalLinkRepository,
                                       IWorkLinkRepository workLinkRepository,
                                       Lazy<ISeriesService> seriesService,
                                       Logger logger)
        {
            _workExternalLinkRepository = workExternalLinkRepository;
            _workLinkRepository = workLinkRepository;
            _seriesService = seriesService;
            _logger = logger;
        }

        public void SyncLinks(List<Work> storedWorks, List<Work> remoteWorks)
        {
            var workIds = storedWorks.GroupBy(w => w.ForeignWorkId).ToDictionary(g => g.Key, g => g.First().Id);
            var remoteLinks = remoteWorks.Where(w => workIds.ContainsKey(w.ForeignWorkId))
                                         .DistinctBy(w => w.ForeignWorkId)
                                         .ToDictionary(w => workIds[w.ForeignWorkId], w => w.ExternalLinks ?? []);

            if (remoteLinks.Count == 0)
            {
                return;
            }

            var storedLinks = _workExternalLinkRepository.GetByWorkIds(remoteLinks.Keys.ToList()).ToLookup(l => l.WorkId);
            var newLinks = new List<WorkExternalLink>();
            var updatedLinks = new List<WorkExternalLink>();
            var deletedLinks = new List<WorkExternalLink>();

            foreach (var (workId, links) in remoteLinks)
            {
                var stored = storedLinks[workId].ToList();
                var existing = stored.DistinctBy(LinkKey).ToDictionary(LinkKey);

                deletedLinks.AddRange(stored.Except(existing.Values));

                foreach (var link in links.DistinctBy(LinkKey))
                {
                    if (!existing.Remove(LinkKey(link), out var current))
                    {
                        newLinks.Add(new WorkExternalLink { WorkId = workId, Name = link.Name, Url = link.Url, ExternalId = link.ExternalId, RelationshipType = link.RelationshipType });
                        continue;
                    }

                    if (current.Url != link.Url || current.RelationshipType != link.RelationshipType)
                    {
                        current.Url = link.Url;
                        current.RelationshipType = link.RelationshipType;
                        updatedLinks.Add(current);
                    }
                }

                deletedLinks.AddRange(existing.Values);
            }

            _logger.Debug("Syncing external links of {0} works: {1} new, {2} updated, {3} removed", remoteLinks.Count, newLinks.Count, updatedLinks.Count, deletedLinks.Count);

            _workExternalLinkRepository.InsertMany(newLinks);
            _workExternalLinkRepository.UpdateMany(updatedLinks);
            _workExternalLinkRepository.DeleteMany(deletedLinks.Select(l => l.Id).ToList());
        }

        public IEnumerable<Series> FindSeriesByLink(ExternalLink link)
        {
            var matches = new List<WorkExternalLink>();

            if (link.Name.IsNotNullOrWhiteSpace() && link.ExternalId.IsNotNullOrWhiteSpace())
            {
                matches = FindByExternalId(link.Name, link.ExternalId.Trim());
            }

            if (matches.Count == 0 && Uri.TryCreate(link.Url, UriKind.Absolute, out _))
            {
                matches = _workExternalLinkRepository.FindByUrl(link.Url);
            }

            if (matches.Count == 0 && ComicMetadataLinks.ComicVineIssueId(link.Url) is { } issueId)
            {
                matches = FindByExternalId("Comic Vine", issueId);
            }

            return FindSeriesByWorkIds(matches.Select(l => l.WorkId).Distinct().ToList());
        }

        public IEnumerable<Series> FindSeriesByIsbn(string isbn)
        {
            return FindSeriesByWorkIds(_workExternalLinkRepository.FindWorkIdsByIsbn(isbn));
        }

        private List<Series> FindSeriesByWorkIds(List<int> workIds)
        {
            if (workIds.Count == 0)
            {
                return [];
            }

            var seriesIds = _workLinkRepository.GetByWorkIds(workIds)
                                               .Select(l => l.SeriesId)
                                               .Distinct()
                                               .ToList();

            return seriesIds.Count == 0 ? [] : _seriesService.Value.GetSeries(seriesIds);
        }

        private List<WorkExternalLink> FindByExternalId(string name, string externalId)
        {
            return _workExternalLinkRepository.FindByExternalId(externalId)
                                              .Where(l => string.Equals(l.Name.Replace(" ", string.Empty), name.Replace(" ", string.Empty), StringComparison.OrdinalIgnoreCase))
                                              .ToList();
        }

        private static string LinkKey(WorkExternalLink link)
        {
            return $"{link.Name}|{link.ExternalId ?? link.Url}";
        }

        private static string LinkKey(ExternalLink link)
        {
            return $"{link.Name}|{link.ExternalId ?? link.Url}";
        }
    }
}
