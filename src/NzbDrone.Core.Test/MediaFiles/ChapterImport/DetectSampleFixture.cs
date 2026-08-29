using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class DetectSampleFixture : CoreTest<DetectSample>
    {
        private Series _series;
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Ordering = Order.Hierarchical)
                                     .With(s => s.PagesPerChapter = 30)
                                     .Build();

            var chapters = Builder<Work>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.VolumeNumber = 1)
                                        .Build()
                                        .ToList();

            _localWork = new LocalWork
            {
                Path = @"C:\Test\30 Rock\30.rock.v01c01.pdf",
                Works = chapters,
                Series = _series,
                Quality = new QualityModel(Quality.ScanMQ),
            };
        }

        private void GivenPageCount(int pages)
        {
            Mocker.GetMock<IComicFileInfoReader>()
                  .Setup(s => s.GetPageCount(It.IsAny<string>()))
                  .Returns(pages);

            _localWork.MediaInfo = Builder<ComicMediaInfoModel>.CreateNew().With(m => m.PageCount = pages).Build();
        }

        [Test]
        public void should_return_false_if_volume_zero()
        {
            _localWork.Works[0].VolumeNumber = 0;

            Subject.IsSample(_localWork.Series,
                _localWork.Path,
                _localWork.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_false_for_flv()
        {
            _localWork.Path = @"C:\Test\some.show.v01c01.flv";

            Subject.IsSample(_localWork.Series,
                _localWork.Path,
                _localWork.IsSpecial).Should().Be(DetectSampleResult.NotSample);

            Mocker.GetMock<IComicFileInfoReader>().Verify(c => c.GetPageCount(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_return_false_for_strm()
        {
            _localWork.Path = @"C:\Test\some.show.v01c01.strm";

            Subject.IsSample(_localWork.Series,
                _localWork.Path,
                _localWork.IsSpecial).Should().Be(DetectSampleResult.NotSample);

            Mocker.GetMock<IComicFileInfoReader>().Verify(c => c.GetPageCount(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_page_count()
        {
            GivenPageCount(25);

            Subject.IsSample(_localWork.Series,
                             _localWork.Path,
                             _localWork.IsSpecial);

            Mocker.GetMock<IComicFileInfoReader>().Verify(v => v.GetPageCount(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_not_treat_split_part_as_sample()
        {
            GivenPageCount(5);
            _localWork.FileChapterInfo = new ParsedWorkInfo { IsSplitChapter = true, SplitPart = 1, SplitTotal = 4 };

            Subject.IsSample(_localWork).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_true_if_page_count_is_less_than_minimum()
        {
            GivenPageCount(5);

            Subject.IsSample(_localWork.Series,
                _localWork.Path,
                _localWork.IsSpecial).Should().Be(DetectSampleResult.Sample);
        }

        [Test]
        public void should_return_false_if_page_count_greater_than_minimum()
        {
            GivenPageCount(25);

            Subject.IsSample(_localWork.Series,
                _localWork.Path,
                _localWork.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_false_if_page_count_greater_than_short_chapter_minimum()
        {
            _series.PagesPerChapter = 6;
            GivenPageCount(5);

            Subject.IsSample(_localWork.Series,
                _localWork.Path,
                _localWork.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_false_if_page_count_greater_than_very_short_minimum()
        {
            _series.PagesPerChapter = 2;
            GivenPageCount(2);

            Subject.IsSample(_localWork.Series,
                _localWork.Path,
                _localWork.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_true_if_page_count_less_than_very_short_minimum()
        {
            _series.PagesPerChapter = 10;
            GivenPageCount(2);

            Subject.IsSample(_localWork.Series,
                _localWork.Path,
                _localWork.IsSpecial).Should().Be(DetectSampleResult.Sample);
        }

        [Test]
        public void should_return_indeterminate_if_mediainfo_result_is_null()
        {
            Mocker.GetMock<IComicFileInfoReader>()
                  .Setup(s => s.GetPageCount(It.IsAny<string>()))
                  .Returns((int?)null);

            Subject.IsSample(_localWork.Series,
                             _localWork.Path,
                             _localWork.IsSpecial).Should().Be(DetectSampleResult.Indeterminate);

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_treat_daily_chapter_a_special()
        {
            GivenPageCount(25);
            _series.Ordering = Order.Chronological;
            _localWork.Works[0].VolumeNumber = 0;

            Subject.IsSample(_localWork.Series,
                _localWork.Path,
                _localWork.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_return_false_for_sequential_special()
        {
            _series.Ordering = Order.Sequential;
            _localWork.Works[0].VolumeNumber = 0;

            Subject.IsSample(_localWork.Series,
                _localWork.Path,
                _localWork.IsSpecial).Should().Be(DetectSampleResult.NotSample);
        }

        [Test]
        public void should_use_page_count_from_media_info()
        {
            GivenPageCount(5);

            _localWork.Series.PagesPerChapter = 30;
            _localWork.Works.First().PageCount = 30;

            Subject.IsSample(_localWork).Should().Be(DetectSampleResult.Sample);

            Mocker.GetMock<IComicFileInfoReader>().Verify(v => v.GetPageCount(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_page_count_from_chapter_over_series()
        {
            GivenPageCount(5);

            _localWork.Series.PagesPerChapter = 5;
            _localWork.Works.First().PageCount = 30;

            Subject.IsSample(_localWork).Should().Be(DetectSampleResult.Sample);
        }

        [Test]
        public void should_default_to_30_pages_if_page_count_is_zero()
        {
            GivenPageCount(5);

            _localWork.Series.PagesPerChapter = 0;
            _localWork.Works.First().PageCount = 0;

            Subject.IsSample(_localWork).Should().Be(DetectSampleResult.Sample);
        }
    }
}
