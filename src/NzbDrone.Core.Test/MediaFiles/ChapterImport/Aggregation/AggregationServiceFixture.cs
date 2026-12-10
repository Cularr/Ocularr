using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation
{
    [TestFixture]
    public class AggregationServiceFixture : CoreTest<AggregationService>
    {
        private LocalWork _localWork;
        private Work _chapter;
        private ComicMediaInfoModel _mediaInfo;

        [SetUp]
        public void Setup()
        {
            _chapter = new Work { Id = 123, SeriesId = 1, VolumeNumber = 3, Number = 42 };
            _localWork = new LocalWork
            {
                Path = @"C:\Test\Manga\opaque.cbz".AsOsAgnostic(),
                Series = new Series { Id = 1, Title = "Test Manga", Ordering = Order.Hierarchical }
            };
            _mediaInfo = new ComicMediaInfoModel { Series = "Test Manga", Volume = 3, Number = "42" };
            Mocker.GetMock<IComicFileInfoReader>().Setup(s => s.GetComicInfo(_localWork.Path)).Returns(_mediaInfo);
            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), _localWork.Series, null))
                .Returns<ParsedWorkInfo, Series, SeriesWorks>((info, series, seriesWorks) =>
                    info.VolumeNumbers.SequenceEqual(new[] { 3 }) && info.ChapterNumbers.SequenceEqual(new decimal[] { 42 })
                        ? new List<Work> { _chapter }
                        : new List<Work>());
            Mocker.GetMock<IDownloadTitleParser>()
                  .Setup(s => s.PreferGrabbedWorks(It.IsAny<DownloadClientItem>(), It.IsAny<Series>(), It.IsAny<SeriesWorks>(), It.IsAny<List<Work>>()))
                  .Returns<DownloadClientItem, Series, SeriesWorks, List<Work>>((_, _, _, works) => works);
            Mocker.SetConstant<IEnumerable<IAggregateLocalWork>>(new IAggregateLocalWork[]
            {
                new AggregateChapters(Mocker.GetMock<IParsingService>().Object, Mocker.GetMock<IEvidenceReader>().Object, Mocker.GetMock<IDownloadTitleParser>().Object),
                new AggregateComicInfo()
            });
        }

        [Test]
        public void should_match_chapter_from_embedded_metadata_when_filename_cannot_be_parsed()
        {
            Action augment = () => Subject.Augment(_localWork, null);

            augment.Should().NotThrow();
            Mocker.GetMock<IComicFileInfoReader>().Verify(s => s.GetComicInfo(_localWork.Path), Times.Once());
            _localWork.Works.Should().Equal(_chapter);
        }

        [Test]
        public void should_apply_embedded_chapter_number_before_matching_chapters()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { SeriesTitle = "Test Manga" };

            Subject.Augment(_localWork, null);

            _localWork.Works.Should().Equal(_chapter);
        }

        [Test]
        public void should_preserve_explicit_filename_number_when_embedded_number_disagrees()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { SeriesTitle = "Test Manga", VolumeNumbers = [3], ChapterNumbers = new decimal[] { 42 } };
            _mediaInfo.Number = "43";

            Subject.Augment(_localWork, null);

            _localWork.Works.Should().Equal(_chapter);
            _localWork.FileChapterInfo.ChapterNumbers.Should().Equal(42);
        }

        [Test]
        public void should_not_fail_when_nothing_parses_but_works_were_chosen()
        {
            _mediaInfo.Number = null;
            _localWork.Works = new List<Work> { _chapter };

            Action augment = () => Subject.Augment(_localWork, null);

            augment.Should().NotThrow();
        }

        [Test]
        public void should_fail_when_nothing_parses_and_no_works_were_chosen()
        {
            _mediaInfo.Number = null;

            Action augment = () => Subject.Augment(_localWork, null);

            augment.Should().Throw<AugmentingFailedException>();
        }
    }
}
