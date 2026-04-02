using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common.Categories;

namespace NzbDrone.Core.Test.MetadataSource.SkyHook
{
    [TestFixture]
    [IntegrationTest]
    public class GutterProxyFixture : CoreTest<GutterProxy>
    {
        [SetUp]
        public void Setup()
        {
            UseRealHttp();
        }

        [TestCase("manga", SeriesType.Manga)]
        [TestCase("manhwa", SeriesType.Manhwa)]
        [TestCase("manhua", SeriesType.Manhua)]
        [TestCase("comic", SeriesType.Comic)]
        [TestCase("doujinshi", SeriesType.Doujinshi)]
        [TestCase("oneshot", SeriesType.OneShot)]
        [TestCase("one-shot", SeriesType.OneShot)]
        [TestCase("MaNgA", SeriesType.Manga)]
        [TestCase("  manga  ", SeriesType.Manga)]
        [TestCase("novel", SeriesType.Unknown)]
        [TestCase("", SeriesType.Unknown)]
        [TestCase(null, SeriesType.Unknown)]
        [TestCase("unknown-type", SeriesType.Unknown)]
        public void should_map_series_type_values(string input, SeriesType expected)
        {
            InvokeMapSeriesType(input).Should().Be(expected);
        }

        [TestCase(7423, "MY HERO ACADEMIA")]
        [TestCase(270, "NARUTO")]
        [TestCase(3397, "Solo Leveling")]
        [TestCase(5072, "The Promised Neverland")]
        public void should_be_able_to_get_series_detail(int bakaId, string title)
        {
            var details = Subject.GetSeriesInfo(bakaId);

            ValidateSeries(details.Item1);
            ValidateChapters(details.Item2);

            details.Item1.Title.Should().Be(title);
        }

        [Test]
        public void getting_details_of_invalid_series()
        {
            Assert.Throws<SeriesNotFoundException>(() => Subject.GetSeriesInfo(int.MaxValue));
        }

        [Test]
        public void should_not_have_period_at_start_of_title_slug()
        {
            var details = Subject.GetSeriesInfo(27419);

            details.Item1.TitleSlug.Should().Be("dothack-link");
        }

        private void ValidateSeries(Series series)
        {
            series.Should().NotBeNull();
            series.Title.Should().NotBeNullOrWhiteSpace();
            series.CleanTitle.Should().Be(Parser.Parser.CleanSeriesTitle(series.Title));
            series.SortTitle.Should().Be(SeriesTitleNormalizer.Normalize(series.Title, series.BakaId));
            series.Overview.Should().NotBeNullOrWhiteSpace();
            series.ReleaseSchedule.Should().BeDefined();
            series.FirstReleased.Should().HaveValue();
            series.FirstReleased.Value.Kind.Should().Be(DateTimeKind.Utc);
            series.Images.Should().NotBeEmpty();
            series.SeriesType.Should().NotBe(SeriesType.Unknown);
            series.Publishers.Should().HaveCountGreaterThan(0);
            series.PagesPerChapter.Should().BeGreaterThan(0);
            series.TitleSlug.Should().NotBeNullOrWhiteSpace();

            // series.TvRageId.Should().BeGreaterThan(0);
            series.BakaId.Should().BeGreaterThan(0);
        }

        private void ValidateChapters(List<Chapter> chapters)
        {
            chapters.Should().NotBeEmpty();

            var chapterGroup = chapters.GroupBy(e => e.VolumeNumber.ToString("000") + e.ChapterNumber.ToString("000"));
            chapterGroup.Should().OnlyContain(c => c.Count() == 1);

            chapters.Should().Contain(c => c.VolumeNumber > 0);
            chapters.Should().Contain(c => !string.IsNullOrWhiteSpace(c.Overview));

            foreach (var chapter in chapters)
            {
                ValidateChapter(chapter);

                // if atleast one episdoe has title it means parse it working.
                chapters.Should().Contain(c => !string.IsNullOrWhiteSpace(c.Title));
            }
        }

        private void ValidateChapter(Chapter chapter)
        {
            chapter.Should().NotBeNull();

            // TODO: Is there a better way to validate that chapter number or volume number is greater than zero?
            (chapter.ChapterNumber + chapter.VolumeNumber).Should().NotBe(0);

            chapter.Should().NotBeNull();

            if (chapter.ReleaseDateUtc.HasValue)
            {
                chapter.ReleaseDateUtc.Value.Kind.Should().Be(DateTimeKind.Utc);
            }

            chapter.Images.Any(i => i.CoverType == MediaCoverTypes.Screenshot && i.RemoteUrl.Contains("-940."))
                   .Should()
                   .BeFalse();
        }

        private static SeriesType InvokeMapSeriesType(string input)
        {
            var method = typeof(GutterProxy).GetMethod("MapSeriesType", BindingFlags.NonPublic | BindingFlags.Static);

            method.Should().NotBeNull();

            return (SeriesType)method.Invoke(null, [input]);
        }
    }
}
