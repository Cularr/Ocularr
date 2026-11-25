using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Works
{
    public interface IWorkTitleService
    {
        Dictionary<int, Series> FindOwners(IEnumerable<int> workIds);
        void PickOwnerTitles(Series series, List<Work> remotes, IEnumerable<Work> stored);
        List<Work> UpdateTitles(IEnumerable<int> workIds);
    }

    public class WorkTitleService : IWorkTitleService
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkLinkRepository _linkRepository;
        private readonly ISeriesRepository _seriesRepository;

        public WorkTitleService(IWorkRepository workRepository, IWorkLinkRepository linkRepository, ISeriesRepository seriesRepository)
        {
            _workRepository = workRepository;
            _linkRepository = linkRepository;
            _seriesRepository = seriesRepository;
        }

        public Dictionary<int, Series> FindOwners(IEnumerable<int> workIds)
        {
            var links = _linkRepository.GetByWorkIds(workIds.Distinct().ToList());
            var series = FindSeries(links.Select(l => l.SeriesId));

            return links.GroupBy(l => l.WorkId)
                        .Select(g => new WorkOwnership(g.Key, g.Where(l => series.ContainsKey(l.SeriesId)).Select(l => series[l.SeriesId]).OrderByOwner().FirstOrDefault()))
                        .Where(o => o.Owner != null)
                        .ToDictionary(o => o.WorkId, o => o.Owner);
        }

        public void PickOwnerTitles(Series series, List<Work> remotes, IEnumerable<Work> stored)
        {
            var storedByForeignId = stored.ToDictionary(w => w.ForeignWorkId);
            var owners = FindOwners(storedByForeignId.Values.Select(w => w.Id));

            foreach (var remote in remotes)
            {
                if (!storedByForeignId.TryGetValue(remote.ForeignWorkId, out var work) || !owners.TryGetValue(work.Id, out var owner))
                {
                    continue;
                }

                var holder = new[] { series, owner }.OrderByOwner().First();

                if (holder.Id != series.Id)
                {
                    remote.Title = remote.PickTitle(holder.Language, holder.OriginalLanguage);
                }
            }
        }

        public List<Work> UpdateTitles(IEnumerable<int> workIds)
        {
            var works = _workRepository.Get(workIds.Distinct().ToList()).ToList();
            var owners = FindSeries(works.Select(w => w.SeriesId));
            var changed = new List<Work>();

            foreach (var work in works.Where(w => owners.ContainsKey(w.SeriesId)))
            {
                var owner = owners[work.SeriesId];
                var title = work.PickTitle(owner.Language, owner.OriginalLanguage);

                if (title != work.Title)
                {
                    work.Title = title;
                    changed.Add(work);
                }
            }

            _workRepository.SetFields(changed, w => w.Title);

            return changed;
        }

        private Dictionary<int, Series> FindSeries(IEnumerable<int> seriesIds)
        {
            return seriesIds.Distinct()
                            .Select(_seriesRepository.Find)
                            .Where(s => s != null)
                            .ToDictionary(s => s.Id);
        }

        private sealed record WorkOwnership(int WorkId, Series Owner);
    }
}
