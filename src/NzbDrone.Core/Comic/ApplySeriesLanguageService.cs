using System.Linq;
using NLog;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Comic
{
    public class ApplySeriesLanguageService : IExecute<ApplySeriesLanguageCommand>
    {
        private readonly ISeriesService _seriesService;
        private readonly ISeriesTranslationService _seriesTranslationService;
        private readonly IWorkService _workService;
        private readonly IWorkTitleService _workTitleService;
        private readonly IComicTagService _comicTagService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public ApplySeriesLanguageService(ISeriesService seriesService,
                                          ISeriesTranslationService seriesTranslationService,
                                          IWorkService workService,
                                          IWorkTitleService workTitleService,
                                          IComicTagService comicTagService,
                                          IEventAggregator eventAggregator,
                                          Logger logger)
        {
            _seriesService = seriesService;
            _seriesTranslationService = seriesTranslationService;
            _workService = workService;
            _workTitleService = workTitleService;
            _comicTagService = comicTagService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void Execute(ApplySeriesLanguageCommand message)
        {
            foreach (var seriesId in message.SeriesIds)
            {
                var series = _seriesService.GetSeries(seriesId);
                var title = series.Title;
                var overview = series.Overview;

                series.Localize(_seriesTranslationService.GetTranslations(series.Id));
                _seriesService.UpdateSeries(series, publishUpdatedEvent: false);

                var works = _workService.GetWorksBySeries(series.Id);
                var changed = _workTitleService.UpdateTitles(works.Select(w => w.Id));

                _logger.Debug("Applied {0} to {1}, {2} work titles changed", series.Language, series, changed.Count);

                _comicTagService.SyncTags(series.Title != title || series.Overview != overview ? works : changed);
                _eventAggregator.PublishEvent(new SeriesUpdatedEvent(series));
            }
        }
    }
}
