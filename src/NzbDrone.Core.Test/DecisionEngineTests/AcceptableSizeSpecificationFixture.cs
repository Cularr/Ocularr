using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class AcceptableSizeSpecificationFixture : CoreTest<AcceptableSizeSpecification>
    {
        private RemoteChapter _parseResultMultiSet;
        private RemoteChapter _parseResultMulti;
        private RemoteChapter _parseResultSingle;
        private Series _series;
        private List<Chapter> _chapters;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                    .With(s => s.Volumes = Builder<Volume>.CreateListOfSize(2).Build().ToList())
                                    .With(c => c.QualityProfile = (LazyLoaded<QualityProfile>)new QualityProfile
                                    {
                                        Cutoff = Quality.ScanSD.Id,
                                        Items = new List<QualityProfileQualityItem>
                                        {
                                            new QualityProfileQualityItem
                                            {
                                                Quality = Quality.ScanSD,
                                                MinSize = 2,
                                                MaxSize = 10
                                            },
                                            new QualityProfileQualityItem
                                            {
                                                Quality = Quality.ScanFHD,
                                                MinSize = 2,
                                                MaxSize = null
                                            },
                                            new QualityProfileQualityItem
                                            {
                                                Name = "WEB 720p",
                                                Items = new List<QualityProfileQualityItem>
                                                {
                                                    new QualityProfileQualityItem
                                                    {
                                                        Quality = Quality.RetailHD,
                                                        MinSize = 2,
                                                        MaxSize = 20,
                                                    },
                                                    new QualityProfileQualityItem
                                                    {
                                                        Quality = Quality.WebRipHD,
                                                        MinSize = 2,
                                                        MaxSize = 20,
                                                    }
                                                }
                                            }
                                        }
                                    })
                                    .Build();

            _chapters = Builder<Chapter>.CreateListOfSize(10)
                .All()
                .With(s => s.VolumeNumber = 1)
                .With(s => s.PageCount = 30)
                .BuildList();

            _parseResultMultiSet = new RemoteChapter
            {
                Series = _series,
                Release = new ReleaseInfo(),
                ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.ScanSD, new Revision(version: 2)) },
                Chapters = Builder<Chapter>.CreateListOfSize(6)
                                            .All()
                                            .With(s => s.VolumeNumber = 1)
                                            .With(s => s.PageCount = 30)
                                            .BuildList()
            };

            _parseResultMulti = new RemoteChapter
            {
                Series = _series,
                Release = new ReleaseInfo(),
                ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.ScanSD, new Revision(version: 2)) },
                Chapters = Builder<Chapter>.CreateListOfSize(2)
                                            .All()
                                            .With(s => s.VolumeNumber = 1)
                                            .With(s => s.PageCount = 30)
                                            .BuildList()
            };

            _parseResultSingle = new RemoteChapter
            {
                Series = _series,
                Release = new ReleaseInfo(),
                ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.ScanSD, new Revision(version: 2)) },
                Chapters = new List<Chapter>
                                        {
                                            Builder<Chapter>.CreateNew()
                                                .With(s => s.VolumeNumber = 1)
                                                .With(s => s.ChapterNumber = 1)
                                                .With(s => s.PageCount = 30)
                                                .Build()
                                        }
            };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<IChapterService>().Setup(
                s => s.GetChaptersByVolume(It.IsAny<int>(), It.IsAny<int>()))
                .Returns(_chapters);
        }

        private void WithSize(int? minSize, int? maxSize)
        {
            _series.QualityProfile.Value.Items[0].MinSize = minSize;
            _series.QualityProfile.Value.Items[0].MaxSize = maxSize;
        }

        [TestCase(30, 50, false)]
        [TestCase(30, 250, true)]
        [TestCase(30, 500, false)]
        [TestCase(60, 100, false)]
        [TestCase(60, 500, true)]
        [TestCase(60, 1000, false)]
        public void single_chapter(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _series.PagesPerChapter = runtime;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultSingle.Chapters.First().Id = 5;
            _parseResultSingle.Chapters.First().PageCount = runtime;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(expectedResult);
        }

        [TestCase(30, 250, true)]
        [TestCase(30, 1000, false)]
        [TestCase(60, 250, true)]
        [TestCase(60, 2000, false)]
        public void should_return_expected_result_for_first_chapter_of_volume(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _series.PagesPerChapter = runtime;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultSingle.Chapters.First().Id = _chapters.First().Id;
            _parseResultSingle.Chapters.First().PageCount = _chapters.First().PageCount;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(expectedResult);
        }

        [TestCase(30, 250, true)]
        [TestCase(30, 1000, false)]
        [TestCase(60, 250, true)]
        [TestCase(60, 2000, false)]
        public void should_return_expected_result_for_last_chapter_of_volume(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _series.PagesPerChapter = runtime;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultSingle.Chapters.First().Id = _chapters.Last().Id;
            _parseResultSingle.Chapters.First().PageCount = _chapters.First().PageCount;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(expectedResult);
        }

        [TestCase(30, 50 * 2, false)]
        [TestCase(30, 250 * 2, true)]
        [TestCase(30, 500 * 2, false)]
        [TestCase(60, 100 * 2, false)]
        [TestCase(60, 500 * 2, true)]
        [TestCase(60, 1000 * 2, false)]
        public void multi_chapter(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _series.PagesPerChapter = runtime;
            _parseResultMulti.Series = _series;
            _parseResultMulti.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultMulti.Chapters.ForEach(e => e.PageCount = runtime);

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().Be(expectedResult);
        }

        [TestCase(30, 50 * 6, false)]
        [TestCase(30, 250 * 6, true)]
        [TestCase(30, 500 * 6, false)]
        [TestCase(60, 100 * 6, false)]
        [TestCase(60, 500 * 6, true)]
        [TestCase(60, 1000 * 6, false)]
        public void multiset_chapter(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _series.PagesPerChapter = runtime;
            _parseResultMultiSet.Series = _series;
            _parseResultMultiSet.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultMultiSet.Chapters.ForEach(e => e.PageCount = runtime);

            Subject.IsSatisfiedBy(_parseResultMultiSet, new()).Accepted.Should().Be(expectedResult);
        }

        [Test]
        public void should_return_true_if_size_is_zero()
        {
            WithSize(10, 20);

            _series.PagesPerChapter = 30;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = 0;
            _parseResultSingle.Chapters.First().PageCount = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_unlimited_30_minute()
        {
            WithSize(2, null);

            _series.PagesPerChapter = 30;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = 18457280000;
            _parseResultSingle.Chapters.First().PageCount = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_unlimited_60_minute()
        {
            WithSize(2, null);

            _series.PagesPerChapter = 60;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = 36857280000;
            _parseResultSingle.Chapters.First().PageCount = 60;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_treat_daily_series_as_single_chapter()
        {
            _series.PagesPerChapter = 60;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Series.Ordering = Order.Chronological;
            _parseResultSingle.Release.Size = 300.Megabytes();
            _parseResultSingle.Chapters.First().PageCount = 60;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_use_grouped_quality_limits()
        {
            _parseResultSingle.ParsedChapterInfo.Quality = new QualityModel(Quality.RetailHD);

            _series.PagesPerChapter = 30;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Series.Ordering = Order.Chronological;
            _parseResultSingle.Release.Size = 500.Megabytes();
            _parseResultSingle.Chapters.First().PageCount = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_RAWHD()
        {
            _parseResultSingle.ParsedChapterInfo.Quality = new QualityModel(Quality.ScanFHD);

            _series.PagesPerChapter = 45;
            _parseResultSingle.Series = _series;
            _parseResultSingle.Series.Ordering = Order.Chronological;
            _parseResultSingle.Release.Size = 8000.Megabytes();
            _parseResultSingle.Chapters.First().PageCount = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_for_special()
        {
            _parseResultSingle.ParsedChapterInfo.Special = true;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        // TODO: Re-enable when metadata server provides page count data within 24 hours of release.
        // Currently disabled because we default to 30 pages when page count is unknown, which is acceptable.
        // [Test]
        // public void should_return_false_if_series_page_count_is_zero_and_single_chapter_is_not_from_first_volume()
        // {
        //     _series.PagesPerChapter = 0;
        //     _parseResultSingle.Series = _series;
        //     _parseResultSingle.Chapters.First().Id = 5;
        //     _parseResultSingle.Release.Size = 200.Megabytes();
        //     _parseResultSingle.Chapters.First().VolumeNumber = 2;
        //     _parseResultSingle.Chapters.First().PageCount = 0;
        //
        //     Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(false);
        // }

        // TODO: Re-enable when metadata server provides page count data within 24 hours of release.
        // Currently disabled because we default to 30 pages when page count is unknown, which is acceptable.
        // [Test]
        // public void should_return_false_if_series_page_count_is_zero_and_single_chapter_released_more_than_24_hours_after_first_released_chapter()
        // {
        //     _series.PagesPerChapter = 0;
        //
        //     _parseResultSingle.Series = _series;
        //     _parseResultSingle.Release.Size = 200.Megabytes();
        //     _parseResultSingle.Chapters.First().Id = 5;
        //     _parseResultSingle.Chapters.First().VolumeNumber = 1;
        //     _parseResultSingle.Chapters.First().ChapterNumber = 2;
        //     _parseResultSingle.Chapters.First().ReleaseDateUtc = _chapters.First().ReleaseDateUtc.Value.AddDays(7);
        //     _parseResultSingle.Chapters.First().PageCount = 0;
        //
        //     Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(false);
        // }

        [Test]
        public void should_return_true_if_series_page_count_is_zero_and_single_chapter_released_less_than_24_hours_after_first_released_chapter()
        {
            _series.PagesPerChapter = 0;

            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = 200.Megabytes();
            _parseResultSingle.Chapters.First().Id = 5;
            _parseResultSingle.Chapters.First().VolumeNumber = 1;
            _parseResultSingle.Chapters.First().ChapterNumber = 2;
            _parseResultSingle.Chapters.First().ReleaseDateUtc = _chapters.First().ReleaseDateUtc.Value.AddHours(1);
            _parseResultSingle.Chapters.First().PageCount = 0;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(true);
        }

        // TODO: Re-enable when metadata server provides page count data within 24 hours of release.
        // Currently disabled because we default to 30 pages when page count is unknown, which is acceptable.
        // [Test]
        // public void should_return_false_if_series_page_count_is_zero_and_multi_chapter_is_not_from_first_volume()
        // {
        //     _series.PagesPerChapter = 0;
        //     _parseResultMulti.Series = _series;
        //     _parseResultMulti.Release.Size = 200.Megabytes();
        //     _parseResultMulti.Chapters.ForEach(e =>
        //     {
        //         e.VolumeNumber = 2;
        //         e.PageCount = 0;
        //     });
        //
        //     Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().Be(false);
        // }

        // TODO: Re-enable when metadata server provides page count data within 24 hours of release.
        // Currently disabled because we default to 30 pages when page count is unknown, which is acceptable.
        // [Test]
        // public void should_return_false_if_series_page_count_is_zero_and_multi_chapter_released_more_than_24_hours_after_first_released_chapter()
        // {
        //     var releaseDateUtc = _chapters.First().ReleaseDateUtc.Value.AddDays(7);
        //
        //     _series.PagesPerChapter = 0;
        //
        //     _parseResultMulti.Series = _series;
        //     _parseResultMulti.Release.Size = 200.Megabytes();
        //     _parseResultMulti.Chapters.ForEach(e =>
        //     {
        //         e.VolumeNumber = 1;
        //         e.ReleaseDateUtc = releaseDateUtc;
        //         e.PageCount = 0;
        //     });
        //
        //     Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().Be(false);
        // }

        [Test]
        public void should_return_true_if_series_page_count_is_zero_and_multi_chapter_released_less_than_24_hours_after_first_released_chapter()
        {
            var releaseDateUtc = _chapters.First().ReleaseDateUtc.Value.AddHours(1);

            _series.PagesPerChapter = 0;

            _parseResultMulti.Series = _series;
            _parseResultMulti.Release.Size = 200.Megabytes();
            _parseResultMulti.Chapters.ForEach(e =>
            {
                e.VolumeNumber = 1;
                e.ReleaseDateUtc = releaseDateUtc;
                e.PageCount = 0;
            });

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().Be(true);
        }

        [Test]
        public void should_use_series_page_count_if_chapter_page_count_is_not_set()
        {
            var releaseDateUtc = _chapters.First().ReleaseDateUtc.Value.AddHours(1);

            _series.PagesPerChapter = 30;

            _parseResultSingle.Series = _series;
            _parseResultSingle.Release.Size = 200.Megabytes();
            _parseResultSingle.Chapters.ForEach(e =>
            {
                e.VolumeNumber = 1;
                e.ReleaseDateUtc = releaseDateUtc;
                e.PageCount = 0;
            });

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(true);
        }
    }
}
