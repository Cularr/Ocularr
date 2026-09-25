using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Comic
{
    public interface IRefreshChapterService
    {
        void RefreshChapterInfo(Series series, IEnumerable<Chapter> remoteChapters);
    }

    public class RefreshChapterService : IRefreshChapterService
    {
        private readonly IChapterService _chapterService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public RefreshChapterService(IChapterService chapterService, IEventAggregator eventAggregator, Logger logger)
        {
            _chapterService = chapterService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void RefreshChapterInfo(Series series, IEnumerable<Chapter> remoteChapters)
        {
            _logger.Info("Starting chapter info refresh for: {0}", series);
            var successCount = 0;
            var failCount = 0;

            var existingChapters = _chapterService.GetChapterBySeries(series.Id);
            var volumes = series.Volumes;
            var hasExisting = existingChapters.Any();

            var updateList = new List<Chapter>();
            var newList = new List<Chapter>();
            var dupeFreeRemoteChapters = remoteChapters.DistinctBy(m => new { m.VolumeNumber, m.ChapterNumber }).ToList();

            if (series.Ordering == Order.Sequential)
            {
                dupeFreeRemoteChapters = MapAbsoluteChapterNumbers(dupeFreeRemoteChapters);
            }

            var orderedChapters = OrderChapters(series, dupeFreeRemoteChapters).ToList();
            var chaptersPerVolume = orderedChapters.GroupBy(s => s.VolumeNumber).ToDictionary(g => g.Key, g => g.Count());
            var latestVolume = volumes.MaxBy(s => s.VolumeNumber);

            foreach (var chapter in orderedChapters)
            {
                try
                {
                    var chapterToUpdate = existingChapters.FirstOrDefault(e => e.VolumeNumber == chapter.VolumeNumber && e.ChapterNumber == chapter.ChapterNumber);

                    if (chapterToUpdate != null)
                    {
                        existingChapters.Remove(chapterToUpdate);
                        updateList.Add(chapterToUpdate);

                        // Series with newly added absolute chapter number
                        if (series.Ordering == Order.Sequential &&
                            !chapterToUpdate.AbsoluteChapterNumber.HasValue &&
                            chapter.AbsoluteChapterNumber.HasValue)
                        {
                            chapterToUpdate.AbsoluteChapterNumberAdded = true;
                        }
                    }
                    else
                    {
                        chapterToUpdate = new Chapter();
                        chapterToUpdate.Monitored = GetMonitoredStatus(chapter, volumes, series);
                        newList.Add(chapterToUpdate);
                    }

                    chapterToUpdate.SeriesId = series.Id;
                    chapterToUpdate.BakaId = chapter.BakaId;
                    chapterToUpdate.ChapterNumber = chapter.ChapterNumber;
                    chapterToUpdate.VolumeNumber = chapter.VolumeNumber;
                    chapterToUpdate.AbsoluteChapterNumber = chapter.AbsoluteChapterNumber;
                    chapterToUpdate.ReleasedAfterVolumeNumber = chapter.ReleasedAfterVolumeNumber;
                    chapterToUpdate.ReleasedBeforeVolumeNumber = chapter.ReleasedBeforeVolumeNumber;
                    chapterToUpdate.ReleasedBeforeChapterNumber = chapter.ReleasedBeforeChapterNumber;
                    chapterToUpdate.Title = chapter.Title ?? "TBA";
                    chapterToUpdate.Overview = chapter.Overview;
                    chapterToUpdate.ReleaseDate = chapter.ReleaseDate;
                    chapterToUpdate.ReleaseDateUtc = chapter.ReleaseDateUtc;
                    chapterToUpdate.PageCount = chapter.PageCount;
                    chapterToUpdate.FinaleType = chapter.FinaleType;
                    chapterToUpdate.Ratings = chapter.Ratings;
                    chapterToUpdate.Images = chapter.Images;

                    // TheBAKA has a severe lack of volume/series finales, this helps smooth out that limitation so they can be displayed in the UI
                    if (series.Status == SeriesStatusType.Ended &&
                        chapterToUpdate.FinaleType == null &&
                        chapterToUpdate.VolumeNumber > 0 &&
                        chapterToUpdate.VolumeNumber == latestVolume.VolumeNumber &&
                        chapterToUpdate.ChapterNumber > 1 &&
                        chapterToUpdate.ChapterNumber == chaptersPerVolume[chapterToUpdate.VolumeNumber] &&
                        chapterToUpdate.ReleaseDateUtc.HasValue &&
                        chapterToUpdate.ReleaseDateUtc.Value.After(DateTime.UtcNow.AddDays(-14)) &&
                        orderedChapters.None(e => e.VolumeNumber == latestVolume.VolumeNumber && e.FinaleType != null))
                    {
                        chapterToUpdate.FinaleType = "series";
                    }

                    successCount++;
                }
                catch (Exception e)
                {
                    _logger.Fatal(e, "An error has occurred while updating chapter info for series {0}. {1}", series, chapter);
                    failCount++;
                }
            }

            UnmonitorReaddedChapters(series, newList, hasExisting);

            var allChapters = new List<Chapter>();
            allChapters.AddRange(newList);
            allChapters.AddRange(updateList);

            AdjustMultiChapterReleaseTime(series, allChapters);
            AdjustDirectToDvdReleaseDate(series, allChapters);

            _chapterService.DeleteMany(existingChapters);
            _chapterService.UpdateMany(updateList);
            _chapterService.InsertMany(newList);

            _eventAggregator.PublishEvent(new ChapterInfoRefreshedEvent(series, newList, updateList, existingChapters));

            if (failCount != 0)
            {
                _logger.Info("Finished chapter refresh for series: {0}. Successful: {1} - Failed: {2} ",
                    series.Title,
                    successCount,
                    failCount);
            }
            else
            {
                _logger.Info("Finished chapter refresh for series: {0}.", series);
            }
        }

        private bool GetMonitoredStatus(Chapter chapter, IEnumerable<Volume> volumes, Series series)
        {
            if (chapter.ChapterNumber == 0 && chapter.VolumeNumber != 1)
            {
                return false;
            }

            var volume = volumes.SingleOrDefault(c => c.VolumeNumber == chapter.VolumeNumber);
            return volume == null || volume.Monitored;
        }

        private void UnmonitorReaddedChapters(Series series, List<Chapter> chapters, bool hasExisting)
        {
            if (series.AddOptions != null)
            {
                return;
            }

            var threshold = DateTime.UtcNow.AddDays(-14);

            var oldChapters = chapters.Where(e => e.ReleaseDateUtc.HasValue && e.ReleaseDateUtc.Value.Before(threshold)).ToList();

            if (oldChapters.Any())
            {
                if (hasExisting)
                {
                    _logger.Warn("Show {0} ({1}) had {2} old chapters appear, please check monitored status.", series.BakaId, series.Title, oldChapters.Count);
                }
                else
                {
                    threshold = DateTime.UtcNow.AddDays(-1);

                    foreach (var chapter in chapters)
                    {
                        if (chapter.ReleaseDateUtc.HasValue && chapter.ReleaseDateUtc.Value.Before(threshold))
                        {
                            chapter.Monitored = false;
                        }
                    }

                    _logger.Warn("Show {0} ({1}) had {2} old chapters appear, unmonitored released chapters to prevent unexpected downloads.", series.BakaId, series.Title, oldChapters.Count);
                }
            }
        }

        private void AdjustMultiChapterReleaseTime(Series series, IEnumerable<Chapter> allChapters)
        {
            var groups = allChapters.Where(c => c.ReleaseDateUtc.HasValue)
                                    .GroupBy(e => new { e.VolumeNumber, e.ReleaseDate })
                                    .Where(g => g.Count() > 1)
                                    .ToList();

            foreach (var group in groups)
            {
                if (group.Key.VolumeNumber != 0 && group.Count() > 3)
                {
                    _logger.Debug("Not adjusting multi-chapter air times for series {0} volume {1} since more than 3 chapters 'released' on the same day", series.Title, group.Key.VolumeNumber);
                    continue;
                }

                var chapterCount = 0;

                foreach (var chapter in group.OrderBy(e => e.VolumeNumber).ThenBy(e => e.ChapterNumber))
                {
                    chapterCount++;
                }
            }
        }

        private void AdjustDirectToDvdReleaseDate(Series series, IList<Chapter> allChapters)
        {
            if (series.Status == SeriesStatusType.Ended && allChapters.All(v => !v.ReleaseDateUtc.HasValue) && series.FirstReleased.HasValue)
            {
                foreach (var chapter in allChapters)
                {
                    chapter.ReleaseDateUtc = series.FirstReleased;
                    chapter.ReleaseDate = series.FirstReleased.Value.ToString("yyyy-MM-dd");
                }
            }
        }

        private List<Chapter> MapAbsoluteChapterNumbers(List<Chapter> remoteChapters)
        {
            // Return all chapters with no abs number, but distinct for those with abs number
            return remoteChapters.Where(e => e.AbsoluteChapterNumber.HasValue)
                                 .OrderByDescending(e => e.VolumeNumber)
                                 .DistinctBy(e => e.AbsoluteChapterNumber.Value)
                                 .Concat(remoteChapters.Where(e => !e.AbsoluteChapterNumber.HasValue))
                                 .ToList();
        }

        private IEnumerable<Chapter> OrderChapters(Series series, List<Chapter> chapters)
        {
            if (series.Ordering == Order.Sequential)
            {
                var withAbs = chapters.Where(e => e.AbsoluteChapterNumber.HasValue)
                                      .OrderBy(e => e.AbsoluteChapterNumber);

                var withoutAbs = chapters.Where(e => !e.AbsoluteChapterNumber.HasValue)
                                         .OrderBy(e => e.VolumeNumber)
                                         .ThenBy(e => e.ChapterNumber);

                return withAbs.Concat(withoutAbs);
            }

            return chapters.OrderBy(e => e.VolumeNumber).ThenBy(e => e.ChapterNumber);
        }
    }
}
