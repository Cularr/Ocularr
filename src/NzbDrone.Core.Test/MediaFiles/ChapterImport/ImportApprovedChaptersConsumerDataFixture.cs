using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class ImportApprovedChaptersConsumerDataFixture : CoreTest<ImportApprovedChapters>
    {
        private List<ImportDecision> _decisions;

        [SetUp]
        public void Setup()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                                        .With(s => s.Path = @"C:\Test\Comic\Series Title".AsOsAgnostic())
                                        .Build();
            var path = Path.Combine(@"C:\Test\Downloads".AsOsAgnostic(), "Series Title - c001.cbz");
            var evidence = new LocalWorkEvidence { Path = path };
            evidence.ConsumerData[7] = "fingerprint";

            _decisions = new List<ImportDecision>
            {
                new ImportDecision(new LocalWork
                {
                    Series = series,
                    Works = new List<Work> { Builder<Work>.CreateNew().Build() },
                    Path = path,
                    Quality = new QualityModel(Quality.HybridMQ),
                    FileChapterInfo = new ParsedWorkInfo(),
                    Evidence = evidence
                })
            };

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWork(It.IsAny<int>())).Returns(new List<WorkFile>());
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesWithRelativePath(It.IsAny<int>(), It.IsAny<string>())).Returns(new List<WorkFile>());
            Mocker.GetMock<IMediaFileService>().Setup(s => s.Add(It.IsAny<WorkFile>())).Returns<WorkFile>(f => f);
            Mocker.GetMock<IUpgradeMediaFiles>().Setup(s => s.UpgradeWorkFile(It.IsAny<WorkFile>(), It.IsAny<LocalWork>(), It.IsAny<bool>())).Returns(new WorkFileMoveResult());
            Mocker.GetMock<IHistoryService>().Setup(s => s.FindByDownloadId(It.IsAny<string>())).Returns(new List<WorkHistory>());
            Mocker.SetConstant<ISplitChapterGroupingService>(new SplitChapterGroupingService(TestLogger));
        }

        [Test]
        public void should_hand_consumer_data_to_file_upgrade_and_chapter_metadata()
        {
            Subject.Import(_decisions, true);

            Mocker.GetMock<IUpgradeMediaFiles>().Verify(s => s.UpgradeWorkFile(It.Is<WorkFile>(f => f.ConsumerData[7] == "fingerprint"), It.IsAny<LocalWork>(), It.IsAny<bool>()), Times.Once());
            Mocker.GetMock<IExtraService>().Verify(s => s.ImportChapter(It.IsAny<LocalWork>(), It.Is<WorkFile>(f => f.ConsumerData[7] == "fingerprint"), It.IsAny<bool>()), Times.Once());
        }
    }
}
