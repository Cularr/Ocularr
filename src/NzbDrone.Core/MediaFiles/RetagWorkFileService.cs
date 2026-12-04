using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public class RetagWorkFileService : IExecute<RetagWorkFilesCommand>,
                                        IExecute<RetagSeriesCommand>
    {
        private const int MaxConsecutiveRetagFailures = 5;

        private readonly IComicTagService _comicTagService;
        private readonly ISeriesService _seriesService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public RetagWorkFileService(IComicTagService comicTagService, ISeriesService seriesService, IMediaFileService mediaFileService, IEventAggregator eventAggregator, Logger logger)
        {
            _comicTagService = comicTagService;
            _seriesService = seriesService;
            _mediaFileService = mediaFileService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void Execute(RetagWorkFilesCommand message)
        {
            var series = _seriesService.GetSeries(message.SeriesId);
            var files = _mediaFileService.Get(message.Files);

            _logger.ProgressInfo("Tagging {0} for {1}", Files(files.Count), series.Title);

            var failed = ReportRetag(series, RetagFiles(files));

            _eventAggregator.PublishEvent(new RetagCompletedEvent());

            if (failed > 0)
            {
                throw new CommandFailedException("Tagging failed for {0} of {1}", Files(failed), series.Title);
            }
        }

        public void Execute(RetagSeriesCommand message)
        {
            _logger.Debug("Tagging all files for selected series");

            var failed = 0;

            foreach (var seriesId in message.SeriesIds)
            {
                var series = _seriesService.GetSeries(seriesId);
                var files = _mediaFileService.GetFilesBySeries(seriesId);

                _logger.ProgressInfo("Tagging all files for {0}", series.Title);

                failed += ReportRetag(series, RetagFiles(files));
            }

            _eventAggregator.PublishEvent(new RetagCompletedEvent());

            if (failed > 0)
            {
                throw new CommandFailedException("Tagging failed for {0}", Files(failed));
            }
        }

        private List<ComicTagWriteResult> RetagFiles(List<WorkFile> files)
        {
            var results = new List<ComicTagWriteResult>();
            var consecutiveFailures = 0;

            foreach (var file in files)
            {
                var result = ComicTagWriteResult.Failed;

                try
                {
                    result = _comicTagService.WriteTags(file, false, force: true);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Unable to tag {0}", file);
                }

                results.Add(result);

                consecutiveFailures = result == ComicTagWriteResult.Failed ? consecutiveFailures + 1 : 0;

                if (consecutiveFailures >= MaxConsecutiveRetagFailures)
                {
                    _logger.Warn("Stopping re-tag after {0} consecutive failures", consecutiveFailures);
                    break;
                }
            }

            return results;
        }

        private int ReportRetag(Series series, List<ComicTagWriteResult> results)
        {
            var written = results.Count(r => r == ComicTagWriteResult.Written);
            var unchanged = results.Count(r => r == ComicTagWriteResult.Unchanged);
            var skipped = results.Count(r => r == ComicTagWriteResult.Skipped);
            var failed = results.Count(r => r == ComicTagWriteResult.Failed);

            _logger.ProgressInfo(Describe(written, unchanged, skipped, failed), series.Title);

            return failed;
        }

        private static string Describe(int written, int unchanged, int skipped, int failed)
        {
            var parts = new List<string> { written > 0 ? $"Tagged {Files(written)} for {{0}}" : "Nothing to tag for {0}" };

            if (unchanged > 0)
            {
                parts.Add($"{unchanged} already up to date");
            }

            if (skipped > 0)
            {
                parts.Add($"{skipped} skipped");
            }

            if (failed > 0)
            {
                parts.Add($"{failed} failed");
            }

            return string.Join(", ", parts);
        }

        private static string Files(int count)
        {
            return count == 1 ? "1 file" : $"{count} files";
        }
    }
}
