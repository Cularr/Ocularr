using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateReleaseGroupFixture : CoreTest<AggregateReleaseGroup>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().Build();
        }

        [Test]
        public void should_not_use_downloadclient_for_full_volume()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Wizzy");
            var downloadClientChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01.WEB-DL-Viva");
            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileChapterInfo,
                DownloadClientChapterInfo = downloadClientChapterInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localChapter, null);

            localChapter.ReleaseGroup.Should().Be("Wizzy");
        }

        [Test]
        public void should_not_use_folder_for_full_volume()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Wizzy");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01.WEB-DL-Drone");
            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localChapter, null);

            localChapter.ReleaseGroup.Should().Be("Wizzy");
        }

        [Test]
        public void should_prefer_downloadclient()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Wizzy");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Drone");
            var downloadClientChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Viva");
            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                DownloadClientChapterInfo = downloadClientChapterInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localChapter, null);

            localChapter.ReleaseGroup.Should().Be("Viva");
        }

        [Test]
        public void should_prefer_folder()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Wizzy");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Drone");
            var downloadClientChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL");
            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                DownloadClientChapterInfo = downloadClientChapterInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localChapter, null);

            localChapter.ReleaseGroup.Should().Be("Drone");
        }

        [Test]
        public void should_fallback_to_file()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL-Wizzy");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL");
            var downloadClientChapterInfo = Parser.Parser.ParseTitle("Series.Title.S01E01.WEB-DL");
            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                DownloadClientChapterInfo = downloadClientChapterInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.mkv".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localChapter, null);

            localChapter.ReleaseGroup.Should().Be("Wizzy");
        }
    }
}
