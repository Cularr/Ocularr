using System;
using System.Collections.Generic;
using System.Reflection;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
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

        [TestCase("00000000-0000-0000-0000-000000007423", "MY HERO ACADEMIA")]
        [TestCase("00000000-0000-0000-0000-000000000270", "NARUTO")]
        [TestCase("00000000-0000-0000-0000-000000003397", "Solo Leveling")]
        [TestCase("00000000-0000-0000-0000-000000005072", "The Promised Neverland")]
        public void should_be_able_to_get_series_detail(string foreignSeriesId, string title)
        {
            var details = Subject.GetSeriesInfo(new Guid(foreignSeriesId), Language.English);

            ValidateSeries(details.Series);
            ValidateWorks(details.Works);

            details.Series.Title.Should().Be(title);
        }

        [Test]
        public void getting_details_of_invalid_series()
        {
            Assert.Throws<SeriesNotFoundException>(() => Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-002147483647"), Language.English));
        }

        [Test]
        public void should_not_have_period_at_start_of_title_slug()
        {
            var details = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000027419"), Language.English);

            details.Series.TitleSlug.Should().Be("hack-Link");
        }

        private void ValidateSeries(Series series)
        {
            series.Should().NotBeNull();
            series.Title.Should().NotBeNullOrWhiteSpace();
            series.CleanTitle.Should().Be(Parser.Parser.CleanSeriesTitle(series.Title));
            series.SortTitle.Should().Be(SeriesTitleNormalizer.Normalize(series.Title, series.ForeignSeriesId));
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
            series.ForeignSeriesId.Should().NotBeEmpty();
        }

        private void ValidateWorks(List<Work> works)
        {
            works.Should().NotBeEmpty();
            works.Should().OnlyHaveUniqueItems(w => w.ForeignWorkId);
            works.Should().Contain(w => w.Kind == WorkKind.Chapter || w.Kind == WorkKind.Volume);

            foreach (var work in works)
            {
                work.ForeignWorkId.Should().NotBeEmpty();

                if (work.ReleaseDateUtc.HasValue)
                {
                    work.ReleaseDateUtc.Value.Kind.Should().Be(DateTimeKind.Utc);
                }
            }
        }

        private static SeriesType InvokeMapSeriesType(string input)
        {
            var method = typeof(GutterProxy).GetMethod("MapSeriesType", BindingFlags.NonPublic | BindingFlags.Static);

            method.Should().NotBeNull();

            return (SeriesType)method.Invoke(null, [input]);
        }
    }
}
