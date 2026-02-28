using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterFileMovingServiceTests
{
    [TestFixture]
    public class MoveChapterFileFixture : CoreTest<ChapterFileMovingService>
    {
        private Series _series;
        private ChapterFile _chapterFile;
        private LocalChapter _localChapter;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\Series\Series".AsOsAgnostic())
                                     .Build();

            _chapterFile = Builder<ChapterFile>.CreateNew()
                                               .With(f => f.Path = null)
                                               .With(f => f.RelativePath = @"Volume 1\File.pdf")
                                               .Build();

            _localChapter = Builder<LocalChapter>.CreateNew()
                                                 .With(l => l.Series = _series)
                                                 .With(l => l.Chapters = Builder<Chapter>.CreateListOfSize(1).Build().ToList())
                                                 .Build();

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Chapter>>(), It.IsAny<Series>(), It.IsAny<ChapterFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(@"C:\Test\Series\Series\Volume 01\File Name.pdf".AsOsAgnostic());

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildVolumePath(It.IsAny<Series>(), It.IsAny<int>()))
                  .Returns(@"C:\Test\Series\Series\Volume 01".AsOsAgnostic());

            var rootFolder = @"C:\Test\Series\".AsOsAgnostic();

            Mocker.GetMock<IRootFolderService>()
                .Setup(s => s.GetBestRootFolderPath(It.IsAny<string>()))
                .Returns(rootFolder);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(rootFolder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns(true);
        }

        [Test]
        public void should_catch_UnauthorizedAccessException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<UnauthorizedAccessException>();

            Subject.MoveChapterFile(_chapterFile, _localChapter);
        }

        [Test]
        public void should_catch_InvalidOperationException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<InvalidOperationException>();

            Subject.MoveChapterFile(_chapterFile, _localChapter);
        }

        [Test]
        public void should_notify_on_series_folder_creation()
        {
            Subject.MoveChapterFile(_chapterFile, _localChapter);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<ChapterFolderCreatedEvent>(It.Is<ChapterFolderCreatedEvent>(p =>
                      p.SeriesFolder.IsNotNullOrWhiteSpace())),
                      Times.Once());
        }

        [Test]
        public void should_notify_on_volume_folder_creation()
        {
            Subject.MoveChapterFile(_chapterFile, _localChapter);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<ChapterFolderCreatedEvent>(It.Is<ChapterFolderCreatedEvent>(p =>
                      p.VolumeFolder.IsNotNullOrWhiteSpace())),
                      Times.Once());
        }

        [Test]
        public void should_not_notify_if_series_folder_already_exists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_series.Path))
                  .Returns(true);

            Subject.MoveChapterFile(_chapterFile, _localChapter);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<ChapterFolderCreatedEvent>(It.Is<ChapterFolderCreatedEvent>(p =>
                      p.SeriesFolder.IsNotNullOrWhiteSpace())),
                      Times.Never());
        }
    }
}
