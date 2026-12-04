using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NLog;
using NLog.Config;
using NLog.Targets;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class RetagWorkFileServiceFixture : ComicTagFixtureBase<RetagWorkFileService>
    {
        private List<WorkFile> GivenRetag(int count, params int[] failing)
        {
            var files = GivenRetagFiles(count, failing);
            Mocker.SetConstant<IComicTagService>(Mocker.Resolve<ComicTagService>());

            return files;
        }

        [Test]
        public void should_fail_retag_command_when_a_file_fails()
        {
            var files = GivenRetag(3, 2);

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new RetagWorkFilesCommand { SeriesId = 1, Files = files.Select(f => f.Id).ToList() }));

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Exactly(3));
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_continue_retag_when_a_file_cannot_be_read()
        {
            var files = GivenRetagFiles(3);

            Mocker.GetMock<IComicTagService>()
                  .Setup(s => s.WriteTags(It.IsAny<WorkFile>(), false, true))
                  .Returns(ComicTagWriteResult.Written);
            Mocker.GetMock<IComicTagService>()
                  .Setup(s => s.WriteTags(files[1], false, true))
                  .Throws(new InvalidDataException("Corrupt archive"));

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new RetagWorkFilesCommand { SeriesId = 1, Files = files.Select(f => f.Id).ToList() }));

            Mocker.GetMock<IComicTagService>().Verify(v => v.WriteTags(It.IsAny<WorkFile>(), false, true), Times.Exactly(3));
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_stop_retag_after_five_consecutive_failures()
        {
            GivenRetag(7, 1, 2, 3, 4, 5, 6, 7);

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new RetagSeriesCommand { SeriesIds = new List<int> { 1 } }));

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Exactly(5));
            ExceptionVerification.ExpectedErrors(5);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_complete_retag_command_when_all_files_are_written()
        {
            var files = GivenRetag(3);

            Subject.Execute(new RetagWorkFilesCommand { SeriesId = 1, Files = files.Select(f => f.Id).ToList() });

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Exactly(3));
        }

        [Test]
        public void should_publish_retag_completed_after_series_retag()
        {
            GivenRetag(2);

            Subject.Execute(new RetagSeriesCommand { SeriesIds = new List<int> { 1 } });

            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.IsAny<RetagCompletedEvent>()), Times.Once());
        }

        [Test]
        public void should_publish_retag_completed_when_a_file_fails()
        {
            var files = GivenRetag(3, 2);

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new RetagWorkFilesCommand { SeriesId = 1, Files = files.Select(f => f.Id).ToList() }));

            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.IsAny<RetagCompletedEvent>()), Times.Once());
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_pass_series_title_as_progress_argument()
        {
            var target = new MemoryTarget { Layout = "${message:raw=true}" };
            var config = new LoggingConfiguration();
            config.AddRuleForAllLevels(target);
            Mocker.SetConstant(new LogFactory { Configuration = config }.GetLogger("RetagWorkFileService"));

            var files = GivenRetag(2);

            Subject.Execute(new RetagWorkFilesCommand { SeriesId = 1, Files = files.Select(f => f.Id).ToList() });

            target.Logs.Should().Contain("Tagged 2 files for {0}");
        }
    }
}
