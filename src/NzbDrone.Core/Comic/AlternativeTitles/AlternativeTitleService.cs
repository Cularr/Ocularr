using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Comic.AlternativeTitles
{
    public interface IAlternativeTitleService
    {
        List<AlternativeTitle> GetAllTitlesForSeries(int seriesId);
        List<int> FindSeriesIdsByCleanTitles(List<string> cleanTitles);
        List<AlternativeTitle> UpdateTitles(List<AlternativeTitle> titles, Series series);
    }

    public class AlternativeTitleService : IAlternativeTitleService, IHandleAsync<SeriesDeletedEvent>
    {
        private readonly IAlternativeTitleRepository _titleRepo;
        private readonly Logger _logger;

        public AlternativeTitleService(IAlternativeTitleRepository titleRepo, Logger logger)
        {
            _titleRepo = titleRepo;
            _logger = logger;
        }

        public List<AlternativeTitle> GetAllTitlesForSeries(int seriesId)
        {
            return _titleRepo.FindBySeriesId(seriesId);
        }

        public List<int> FindSeriesIdsByCleanTitles(List<string> cleanTitles)
        {
            return _titleRepo.FindByCleanTitles(cleanTitles).Select(t => t.SeriesId).Distinct().ToList();
        }

        public List<AlternativeTitle> UpdateTitles(List<AlternativeTitle> titles, Series series)
        {
            titles.ForEach(t => t.SeriesId = series.Id);

            titles = titles.Where(t => t.CleanTitle.IsNotNullOrWhiteSpace() && t.CleanTitle != series.CleanTitle).ToList();

            titles = titles.DistinctBy(t => t.CleanTitle).ToList();

            var existingTitles = _titleRepo.FindBySeriesId(series.Id);

            var updateList = new List<AlternativeTitle>();
            var addList = new List<AlternativeTitle>();
            var upToDateCount = 0;

            foreach (var title in titles)
            {
                var existingTitle = existingTitles.FirstOrDefault(x => x.CleanTitle == title.CleanTitle);

                if (existingTitle != null)
                {
                    existingTitles.Remove(existingTitle);

                    title.Id = existingTitle.Id;

                    if (title.Title != existingTitle.Title ||
                        title.TitleType != existingTitle.TitleType ||
                        title.Language != existingTitle.Language ||
                        title.Comment != existingTitle.Comment)
                    {
                        updateList.Add(title);
                    }
                    else
                    {
                        upToDateCount++;
                    }
                }
                else
                {
                    addList.Add(title);
                }
            }

            _titleRepo.DeleteMany(existingTitles);
            _titleRepo.UpdateMany(updateList);
            _titleRepo.InsertMany(addList);

            _logger.Debug("[{0}] {1} alternative titles up to date; Updating {2}, Adding {3}, Deleting {4} entries.", series.Title, upToDateCount, updateList.Count, addList.Count, existingTitles.Count);

            return titles;
        }

        public void HandleAsync(SeriesDeletedEvent message)
        {
            _titleRepo.DeleteForSeries(message.Series.Select(s => s.Id).ToList());
        }
    }
}
