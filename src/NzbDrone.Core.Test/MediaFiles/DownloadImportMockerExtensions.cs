using System.Collections.Generic;
using Moq;
using NLog;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Test.Common.AutoMoq;

namespace NzbDrone.Core.Test.MediaFiles
{
    public static class DownloadImportMockerExtensions
    {
        public static void GivenDownloadImport(this AutoMoqer mocker, bool grabbed = false)
        {
            mocker.SetConstant<IDownloadSeriesResolver>(mocker.Resolve<DownloadSeriesResolver>());
            mocker.SetConstant<IImportFileCheck>(mocker.Resolve<ImportFileCheck>());
            mocker.SetConstant<ISplitChapterGroupingService>(new SplitChapterGroupingService(mocker.Resolve<Logger>()));
            mocker.SetConstant<IImportSeriesMatchService>(mocker.Resolve<ImportSeriesMatchService>());
            mocker.SetConstant<IChapterBatchImporter>(mocker.Resolve<ChapterBatchImporter>());

            mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()))
                  .Returns(new List<LocalSeriesGroup>());

            mocker.GetMock<IHistoryService>()
                  .Setup(s => s.Find(It.IsAny<string>(), WorkHistoryEventType.Grabbed))
                  .Returns(grabbed ? new List<WorkHistory> { new WorkHistory { EventType = WorkHistoryEventType.Grabbed } } : new List<WorkHistory>());
        }
    }
}
