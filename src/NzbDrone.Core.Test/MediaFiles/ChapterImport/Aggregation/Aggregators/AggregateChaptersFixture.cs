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
using NzbDrone.Core.Works;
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

            var augmenters = new List<Mock<IAggregateLocalWork>>
                             {
                                 new Mock<IAggregateLocalWork>()
                             };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), _series, null))
                  .Returns(Builder<Work>.CreateListOfSize(1).BuildList());

            Mocker.SetConstant(augmenters.Select(c => c.Object));
        }

        [Test]
        public void should_not_use_folder_for_full_volume()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01\Series.Title.V01C01.cbz".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(fileChapterInfo, _series, null), Times.Once());
        }

        [Test]
        public void should_map_chapters_with_series_works_of_the_import()
        {
            var seriesWorks = new SeriesWorks();
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01C01.cbz".AsOsAgnostic(),
                Series = _series,
                SeriesWorks = seriesWorks
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(fileChapterInfo, _series, seriesWorks))
                  .Returns(Builder<Work>.CreateListOfSize(1).BuildList());

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(fileChapterInfo, _series, seriesWorks), Times.Once());
            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.IsAny<ParsedWorkInfo>(), It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_not_use_folder_when_it_contains_more_than_one_valid_video_file()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01\Series.Title.V01C01.cbz".AsOsAgnostic(),
                Series = _series,
                OtherMediaFiles = true
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(fileChapterInfo, _series, null), Times.Once());
        }

        [Test]
        public void should_not_use_folder_name_if_file_name_is_scene_name()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01C01\Series.Title.V01C01.Digital-Ocularr.cbz".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(fileChapterInfo, _series, null), Times.Once());
        }

        [Test]
        public void should_use_folder_when_only_one_video_file()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01C01\Series.Title.V01C01.cbz".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(folderChapterInfo, _series, null), Times.Once());
        }

        [Test]
        public void should_use_file_when_folder_is_absolute_and_file_is_not()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.001");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.001\Series.Title.V01C01.cbz".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(fileChapterInfo, _series, null), Times.Once());
        }

        [Test]
        public void should_use_special_info_when_not_null()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("V00C01");
            var specialChapterInfo = fileChapterInfo.JsonClone();

            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                Path = @"C:\Test\Series\Series\Specials\V00C01.cbz".AsOsAgnostic(),
                Series = _series
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(fileChapterInfo, _series, null))
                  .Returns(new List<Work>());

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.ParseSpecialChapterTitle(fileChapterInfo, It.IsAny<string>(), _series))
                  .Returns(specialChapterInfo);

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(specialChapterInfo, _series, null), Times.Once());
        }
    }
}
