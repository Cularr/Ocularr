using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation
{
    [TestFixture]
    public class AggregationServiceFixture : CoreTest<AggregationService>
    {
        private LocalChapter _localChapter;
        private Chapter _chapter;
        private ComicMediaInfoModel _mediaInfo;

        [SetUp]
        public void Setup()
        {
            _chapter = new Chapter { Id = 123, SeriesId = 1, VolumeNumber = 3, ChapterNumber = 42 };
            _localChapter = new LocalChapter
            {
                Path = @"C:\Test\Manga\opaque.cbz".AsOsAgnostic(),
                Series = new Series { Id = 1, Title = "Test Manga", Ordering = Order.Hierarchical }
            };
            _mediaInfo = new ComicMediaInfoModel { Series = "Test Manga", Volume = 3, Number = "42" };
            Mocker.GetMock<IComicFileInfoReader>().Setup(s => s.GetComicInfo(_localChapter.Path)).Returns(_mediaInfo);
            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetChapters(It.IsAny<ParsedChapterInfo>(), _localChapter.Series, false, null))
                .Returns<ParsedChapterInfo, Series, bool, SearchCriteriaBase>((info, series, scene, criteria) =>
                    info.VolumeNumber == 3 && info.ChapterNumbers.SequenceEqual(new[] { 42 })
                        ? new List<Chapter> { _chapter }
                        : new List<Chapter>());
            Mocker.SetConstant<IEnumerable<IAggregateLocalChapter>>(new IAggregateLocalChapter[]
            {
                new AggregateChapters(Mocker.GetMock<IParsingService>().Object),
                new AggregateComicInfo()
            });
        }

        [Test]
        public void should_match_chapter_from_embedded_metadata_when_filename_cannot_be_parsed()
        {
            Action augment = () => Subject.Augment(_localChapter, null);

            augment.Should().NotThrow();
            Mocker.GetMock<IComicFileInfoReader>().Verify(s => s.GetComicInfo(_localChapter.Path), Times.Once());
            _localChapter.Chapters.Should().Equal(_chapter);
        }

        [Test]
        public void should_apply_embedded_chapter_number_before_matching_chapters()
        {
            _localChapter.FileChapterInfo = new ParsedChapterInfo { SeriesTitle = "Test Manga" };

            Subject.Augment(_localChapter, null);

            _localChapter.Chapters.Should().Equal(_chapter);
        }

        [Test]
        public void should_preserve_explicit_filename_number_when_embedded_number_disagrees()
        {
            _localChapter.FileChapterInfo = new ParsedChapterInfo { SeriesTitle = "Test Manga", VolumeNumber = 3, ChapterNumbers = new[] { 42 } };
            _mediaInfo.Number = "43";

            Subject.Augment(_localChapter, null);

            _localChapter.Chapters.Should().Equal(_chapter);
            _localChapter.FileChapterInfo.ChapterNumbers.Should().Equal(42);
        }
    }
}
