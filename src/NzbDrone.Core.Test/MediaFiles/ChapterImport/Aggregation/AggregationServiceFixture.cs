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
        private LocalWork _localWork;
        private Chapter _chapter;
        private ComicMediaInfoModel _mediaInfo;

        [SetUp]
        public void Setup()
        {
            _chapter = new Chapter { Id = 123, SeriesId = 1, VolumeNumber = 3, ChapterNumber = 42 };
            _localWork = new LocalWork
            {
                Path = @"C:\Test\Manga\opaque.cbz".AsOsAgnostic(),
                Series = new Series { Id = 1, Title = "Test Manga", Ordering = Order.Hierarchical }
            };
            _mediaInfo = new ComicMediaInfoModel { Series = "Test Manga", Volume = 3, Number = "42" };
            Mocker.GetMock<IComicFileInfoReader>().Setup(s => s.GetComicInfo(_localWork.Path)).Returns(_mediaInfo);
            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetChapters(It.IsAny<ParsedWorkInfo>(), _localWork.Series, false, null))
                .Returns<ParsedWorkInfo, Series, bool, SearchCriteriaBase>((info, series, scene, criteria) =>
                    info.VolumeNumber == 3 && info.ChapterNumbers.SequenceEqual(new decimal[] { 42 })
                        ? new List<Chapter> { _chapter }
                        : new List<Chapter>());
            Mocker.SetConstant<IEnumerable<IAggregateLocalWork>>(new IAggregateLocalWork[]
            {
                new AggregateChapters(Mocker.GetMock<IParsingService>().Object),
                new AggregateComicInfo()
            });
        }

        [Test]
        public void should_match_chapter_from_embedded_metadata_when_filename_cannot_be_parsed()
        {
            Action augment = () => Subject.Augment(_localWork, null);

            augment.Should().NotThrow();
            Mocker.GetMock<IComicFileInfoReader>().Verify(s => s.GetComicInfo(_localWork.Path), Times.Once());
            _localWork.Chapters.Should().Equal(_chapter);
        }

        [Test]
        public void should_apply_embedded_chapter_number_before_matching_chapters()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { SeriesTitle = "Test Manga" };

            Subject.Augment(_localWork, null);

            _localWork.Chapters.Should().Equal(_chapter);
        }

        [Test]
        public void should_preserve_explicit_filename_number_when_embedded_number_disagrees()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { SeriesTitle = "Test Manga", VolumeNumber = 3, ChapterNumbers = new decimal[] { 42 } };
            _mediaInfo.Number = "43";

            Subject.Augment(_localWork, null);

            _localWork.Chapters.Should().Equal(_chapter);
            _localWork.FileChapterInfo.ChapterNumbers.Should().Equal(42);
        }
    }
}
