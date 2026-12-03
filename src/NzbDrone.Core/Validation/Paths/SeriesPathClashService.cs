using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Validation.Paths
{
    public interface ISeriesPathClashService
    {
        ValidationFailure FindClash(List<Series> series, Dictionary<int, string> newPaths, HashSet<int> pendingMoveSeriesIds);
        ValidationFailure FindClash(Series series, List<Series> batch);
    }

    public class SeriesPathClashService : ISeriesPathClashService
    {
        private readonly ISeriesRepository _seriesRepository;

        public SeriesPathClashService(ISeriesRepository seriesRepository)
        {
            _seriesRepository = seriesRepository;
        }

        public ValidationFailure FindClash(List<Series> series, Dictionary<int, string> newPaths, HashSet<int> pendingMoveSeriesIds)
        {
            if (newPaths.Empty())
            {
                return null;
            }

            var paths = series.Select(s => new SeriesPath(s.Id, newPaths.GetValueOrDefault(s.Id, s.Path))).ToList();

            var others = _seriesRepository.AllSeriesPaths()
                                          .Select(s => new SeriesPath(s.Key, s.Value))
                                          .Concat(GetPendingPaths(pendingMoveSeriesIds))
                                          .Where(o => o.Path.IsPathValid(PathValidationType.CurrentOs))
                                          .ToList();

            var clash = paths.Where(p => newPaths.ContainsKey(p.Id))
                             .FirstOrDefault(p => others.Any(o => o.Id != p.Id && o.Path.PathEquals(p.Path)) ||
                                                  paths.Any(q => q.Id != p.Id && q.Path.PathEquals(p.Path)));

            return clash.Path == null ? null : Failure(clash.Path);
        }

        public ValidationFailure FindClash(Series series, List<Series> batch)
        {
            return batch.Any(s => s.Path.PathEquals(series.Path)) ? Failure(series.Path) : null;
        }

        private IEnumerable<SeriesPath> GetPendingPaths(HashSet<int> pendingMoveSeriesIds)
        {
            if (pendingMoveSeriesIds.Empty())
            {
                return Enumerable.Empty<SeriesPath>();
            }

            return _seriesRepository.Get(pendingMoveSeriesIds)
                                    .Where(s => s.PendingPath.IsNotNullOrWhiteSpace())
                                    .Select(s => new SeriesPath(s.Id, s.PendingPath));
        }

        private static ValidationFailure Failure(string path)
        {
            return new ValidationFailure("Path", $"Path '{path}' is already configured for another series");
        }

        private readonly record struct SeriesPath(int Id, string Path);
    }
}
