using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AugmentChaptersFixture : CoreTest<AggregateChapters>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().Build();

            var augmenters = new List<Mock<IAggregateLocalChapter>>
                             {
                                 new Mock<IAggregateLocalChapter>()
                             };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetChapters(It.IsAny<ParsedChapterInfo>(), _series, It.IsAny<bool>(), null))
                  .Returns(Builder<Chapter>.CreateListOfSize(1).BuildList());

            Mocker.SetConstant(augmenters.Select(c => c.Object));
        }

        [Test]
        public void should_not_use_folder_for_full_volume()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01");
            var localChapter = new LocalChapter
                               {
                                   FileChapterInfo = fileChapterInfo,
                                   FolderChapterInfo = folderChapterInfo,
                                   Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.mkv".AsOsAgnostic(),
                                   Series = _series
                               };

            Subject.Aggregate(localChapter, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetChapters(fileChapterInfo, _series, localChapter.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_not_use_folder_when_it_contains_more_than_one_valid_video_file()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01");
            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.mkv".AsOsAgnostic(),
                Series = _series,
                OtherVideoFiles = true
            };

            Subject.Aggregate(localChapter, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetChapters(fileChapterInfo, _series, localChapter.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_not_use_folder_name_if_file_name_is_scene_name()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01E01\Series.Title.S01E01.720p.HDTV-Sonarr.mkv".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localChapter, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetChapters(fileChapterInfo, _series, localChapter.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_use_folder_when_only_one_video_file()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01E01\Series.Title.S01E01.mkv".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localChapter, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetChapters(folderChapterInfo, _series, localChapter.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_use_file_when_folder_is_absolute_and_file_is_not()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.01");
            var localChapter = new LocalChapter
                               {
                                   FileChapterInfo = fileChapterInfo,
                                   FolderChapterInfo = folderChapterInfo,
                                   Path = @"C:\Test\Unsorted TV\Series.Title.101\Series.Title.S01E01.mkv".AsOsAgnostic(),
                                   Series = _series
                               };

            Subject.Aggregate(localChapter, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetChapters(fileChapterInfo, _series, localChapter.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_use_special_info_when_not_null()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("S00E01");
            var specialChapterInfo = fileChapterInfo.JsonClone();

            var localChapter = new LocalChapter
                               {
                                   FileChapterInfo = fileChapterInfo,
                                   Path = @"C:\Test\TV\Series\Specials\S00E01.mkv".AsOsAgnostic(),
                                   Series = _series
                               };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetChapters(fileChapterInfo, _series, It.IsAny<bool>(), null))
                  .Returns(new List<Chapter>());

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.ParseSpecialChapterTitle(fileChapterInfo, It.IsAny<string>(), _series))
                  .Returns(specialChapterInfo);

            Subject.Aggregate(localChapter, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetChapters(specialChapterInfo, _series, localChapter.SceneSource, null), Times.Once());
        }
    }
}
