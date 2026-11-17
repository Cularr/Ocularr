using System;
using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class ImportApprovedChaptersRecalculationFixture : CoreTest<ImportApprovedChapters>
    {
        private List<ImportDecision> _decisions;
        private Mock<IDisposable> _deferral;
        private int _added;
        private int _addedWhenDeferralEnded;

        [SetUp]
        public void Setup()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                                        .With(s => s.Path = @"C:\Test\Comic\Series Title".AsOsAgnostic())
                                        .Build();

            _decisions = new List<ImportDecision>();

            foreach (var chapter in Builder<Work>.CreateListOfSize(3).Build())
            {
                _decisions.Add(new ImportDecision(new LocalWork
                {
                    Series = series,
                    Works = new List<Work> { chapter },
                    Path = Path.Combine(series.Path, $"Series Title - c{chapter.Id:000}.cbz"),
                    Quality = new QualityModel(Quality.HybridMQ),
                    FileChapterInfo = new ParsedWorkInfo()
                }));
            }

            _added = 0;
            _addedWhenDeferralEnded = -1;
            _deferral = new Mock<IDisposable>();
            _deferral.Setup(s => s.Dispose()).Callback(() => _addedWhenDeferralEnded = _added);

            Mocker.GetMock<IWorkFileStateService>()
                  .Setup(s => s.DeferRecalculation())
                  .Returns(_deferral.Object);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWork(It.IsAny<int>()))
                  .Returns(new List<WorkFile>());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(new List<WorkFile>());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Add(It.IsAny<WorkFile>()))
                  .Callback(() => _added++)
                  .Returns<WorkFile>(f => f);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Setup(s => s.UpgradeWorkFile(It.IsAny<WorkFile>(), It.IsAny<LocalWork>(), It.IsAny<bool>()))
                  .Returns(new WorkFileMoveResult());

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<WorkHistory>());

            Mocker.SetConstant<ISplitChapterGroupingService>(new SplitChapterGroupingService(TestLogger));
        }

        [Test]
        public void should_recalculate_file_states_once_after_importing_files_from_disk()
        {
            Subject.Import(_decisions, false);

            _added.Should().Be(3);
            _addedWhenDeferralEnded.Should().Be(3);
            Mocker.GetMock<IWorkFileStateService>().Verify(s => s.DeferRecalculation(), Times.Once());
            _deferral.Verify(s => s.Dispose(), Times.Once());
        }

        [Test]
        public void should_recalculate_file_states_per_file_for_new_downloads()
        {
            Subject.Import(_decisions, true);

            _added.Should().Be(3);
            Mocker.GetMock<IWorkFileStateService>().Verify(s => s.DeferRecalculation(), Times.Never());
        }
    }
}
