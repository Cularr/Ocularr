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
    public class AggregateReleaseHashFixture : CoreTest<AggregateReleaseHash>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().Build();
        }

        [Test]
        public void should_prefer_file()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("[DHD] Series Title! - 08 (1280x720 10bit AAC) [ABCDEF01]");
            var folderChapterInfo = Parser.Parser.ParseTitle("[DHD] Series Title! - 08 [12345678]");
            var downloadClientChapterInfo = Parser.Parser.ParseTitle("[DHD] Series Title! - 08 (1280x720 10bit AAC) [ABCD1234]");
            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                DownloadClientChapterInfo = downloadClientChapterInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.mkv".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localChapter, null);

            localChapter.ReleaseHash.Should().Be("ABCDEF01");
        }

        [Test]
        public void should_fallback_to_downloadclient()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("[DHD] Series Title! - 08 (1280x720 10bit AAC)");
            var downloadClientChapterInfo = Parser.Parser.ParseTitle("[DHD] Series Title! - 08 (1280x720 10bit AAC) [ABCD1234]");
            var folderChapterInfo = Parser.Parser.ParseTitle("[DHD] Series Title! - 08 [12345678]");
            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                DownloadClientChapterInfo = downloadClientChapterInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localChapter, null);

            localChapter.ReleaseHash.Should().Be("ABCD1234");
        }

        [Test]
        public void should_fallback_to_folder()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("[DHD] Series Title! - 08 (1280x720 10bit AAC)");
            var downloadClientChapterInfo = Parser.Parser.ParseTitle("[DHD] Series Title! - 08 (1280x720 10bit AAC)");
            var folderChapterInfo = Parser.Parser.ParseTitle("[DHD] Series Title! - 08 [12345678]");
            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                DownloadClientChapterInfo = downloadClientChapterInfo,
                Path = @"C:\Test\Unsorted TV\Series.Title.S01\Series.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localChapter, null);

            localChapter.ReleaseHash.Should().Be("12345678");
        }
    }
}
