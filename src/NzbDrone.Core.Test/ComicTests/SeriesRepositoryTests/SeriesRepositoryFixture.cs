using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ComicTests.SeriesRepositoryTests
{
    [TestFixture]

    public class SeriesRepositoryFixture : DbTest<SeriesRepository, Series>
    {
        [Test]
        public void should_lazyload_quality_profile()
        {
            var profile = new QualityProfile
            {
                Items = Qualities.QualityFixture.GetDefaultQualities(Quality.HybridHQ, Quality.RetailLQ, Quality.ScanMQ),

                Cutoff = Quality.HybridHQ.Id,
                Name = "TestProfile"
            };

            Mocker.Resolve<QualityProfileRepository>().Insert(profile);

            var series = Builder<Series>.CreateNew().BuildNew();
            series.QualityProfileId = profile.Id;

            Subject.Insert(series);

            StoredModel.QualityProfile.Should().NotBeNull();
        }

        private void GivenSeries()
        {
            var series = Builder<Series>.CreateListOfSize(2)
                .All()
                .With(a => a.Id = 0)
                .TheFirst(1)
                .With(x => x.CleanTitle = "crown")
                .TheNext(1)
                .With(x => x.CleanTitle = "crownextralong")
                .BuildList();

            Subject.InsertMany(series);
        }

        [TestCase("crow")]
        [TestCase("rownc")]
        public void should_find_no_inexact_matches(string cleanTitle)
        {
            GivenSeries();

            var found = Subject.FindByTitleInexact(cleanTitle);
            found.Should().BeEmpty();
        }

        [TestCase("crowna")]
        [TestCase("acrown")]
        [TestCase("acrowna")]
        public void should_find_one_inexact_match(string cleanTitle)
        {
            GivenSeries();

            var found = Subject.FindByTitleInexact(cleanTitle);
            found.Should().HaveCount(1);
            found.First().CleanTitle.Should().Be("crown");
        }

        [TestCase("crownextralong")]
        [TestCase("crownextralonga")]
        [TestCase("acrownextralong")]
        [TestCase("acrownextralonga")]
        public void should_find_two_inexact_matches(string cleanTitle)
        {
            GivenSeries();

            var found = Subject.FindByTitleInexact(cleanTitle);
            found.Should().HaveCount(2);
            found.Select(x => x.CleanTitle).Should().BeEquivalentTo(new[] { "crown", "crownextralong" });
        }

        private void GivenSeriesWithOriginalTitles()
        {
            var series = Builder<Series>.CreateListOfSize(3)
                .All()
                .With(a => a.Id = 0)
                .TheFirst(1)
                .With(x => x.CleanTitle = "attackontitan")
                .With(x => x.CleanOriginalTitle = "shingekinokyojin")
                .TheNext(1)
                .With(x => x.CleanTitle = "shingekinokyojin")
                .With(x => x.CleanOriginalTitle = null)
                .TheNext(1)
                .With(x => x.CleanTitle = "fullmetalalchemist")
                .With(x => x.CleanOriginalTitle = "haganenorenkinjutsushi")
                .BuildList();

            Subject.InsertMany(series);
        }

        [Test]
        public void should_return_foreign_series_ids_by_series_id()
        {
            var series = Builder<Series>.CreateNew().With(s => s.ForeignSeriesId = Guid.NewGuid()).BuildNew();
            Subject.Insert(series);

            Subject.AllSeriesForeignSeriesIds().Should().Equal(new Dictionary<int, Guid> { { series.Id, series.ForeignSeriesId } });
        }

        [Test]
        public void should_find_series_by_original_title()
        {
            GivenSeriesWithOriginalTitles();

            Subject.FindAllByTitle("haganenorenkinjutsushi").Should().ContainSingle().Which.CleanTitle.Should().Be("fullmetalalchemist");
        }

        [Test]
        public void should_prefer_clean_title_over_original_title_match()
        {
            GivenSeriesWithOriginalTitles();

            Subject.FindAllByTitle("shingekinokyojin").Should().ContainSingle().Which.CleanTitle.Should().Be("shingekinokyojin");
        }

        [Test]
        public void should_find_inexact_match_by_original_title()
        {
            GivenSeriesWithOriginalTitles();

            var found = Subject.FindByTitleInexact("haganenorenkinjutsushiv01");

            found.Should().ContainSingle().Which.CleanTitle.Should().Be("fullmetalalchemist");
        }

        [Test]
        public void should_find_all_series_with_an_ambiguous_title()
        {
            var series = Builder<Series>.CreateListOfSize(2)
                .All()
                .With(a => a.Id = 0)
                .With(a => a.CleanTitle = "breakingbad")
                .With(a => a.Year = 2008)
                .BuildList();

            Subject.InsertMany(series);

            Subject.FindAllByTitle("breakingbad").Should().HaveCount(2);
            Subject.FindAllByTitle("breakingbad", 2008).Should().HaveCount(2);
        }
    }
}
