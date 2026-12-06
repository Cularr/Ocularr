using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class FindWorkByTitleFixture : CoreTest<WorkService>
    {
        private List<Work> _works;

        [SetUp]
        public void Setup()
        {
            _works = Builder<Work>.CreateListOfSize(5)
                                  .All()
                                  .With(w => w.CountType = WorkCountType.Extra)
                                  .Build()
                                  .ToList();
        }

        private void GivenWorksWithTitles(params string[] titles)
        {
            for (var i = 0; i < titles.Length; i++)
            {
                _works[i].Title = titles[i];
            }

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetBySeriesId(It.IsAny<int>()))
                  .Returns(_works);
        }

        [Test]
        public void should_find_work_by_title()
        {
            const string expectedTitle = "Search for Chapter Title";
            GivenWorksWithTitles(expectedTitle);

            Subject.FindWorkByTitle(1, "[ScanTeam] The Series Title Ch.037 - Search for Chapter Title (2020) (Digital)")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [Test]
        public void should_find_work_by_title_in_another_language()
        {
            GivenWorksWithTitles("Die Suche nach Alternate Chapter Title DE");
            _works[0].Titles = new List<WorkTitle> { new() { Language = Language.English, Title = "Search for Chapter Title" } };

            Subject.FindWorkByTitle(1, "[ScanTeam] The Series Title Ch.037 - Search for Chapter Title (2020) (Digital)")
                   .Should()
                   .BeSameAs(_works[0]);
        }

        [Test]
        public void should_ignore_main_works()
        {
            GivenWorksWithTitles("Search for Chapter Title");
            _works[0].CountType = WorkCountType.Main;

            Subject.FindWorkByTitle(1, "[ScanTeam] The Series Title Ch.037 - Search for Chapter Title (2020) (Digital)")
                   .Should()
                   .BeNull();
        }

        [Test]
        public void should_prefer_longer_match()
        {
            const string expectedTitle = "The Battle of Chapter Title";
            GivenWorksWithTitles("The Battle", expectedTitle);

            Subject.FindWorkByTitle(1, "Series.Title.Ch.007.The.Battle.of.Chapter.Title.Digital.FHD-ScanGroup")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [Test]
        public void should_return_null_when_no_match_is_found()
        {
            GivenWorksWithTitles();

            Subject.FindWorkByTitle(1, "Series.Title.Ch.1000.The.Chapter.Title.Digital.FHD-ScanTeam")
                   .Should()
                   .BeNull();
        }

        [Test]
        public void should_handle_special_works()
        {
            const string expectedTitle = "Chapter Title";
            GivenWorksWithTitles("Chapter", expectedTitle, "Chapter Title 2");

            Subject.FindWorkByTitle(1, "Series.Title.Ch.000.Chapter.Title.Digital.FHD-ScanGroup")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [TestCase("[ScanTeam] Series Title Vol.105 Ch.1060 - The Chapter Title (French) (Digital)", "The Chapter Title", new[] { "Other Chapter Title.", "The Third Chapter Title" })]
        [TestCase("Series.Title.Tome.72.Ch.700.The.Final.Chapter.Title.French.Retail.Comic.eBook-ScanGroup", "The Final Chapter Title", new[] { "The Other Chapter Title" })]
        [TestCase("Series.Title.T21.Ch.088.The.Tournament.of.Chapter.Title.French.Retail.Comic.eBook-ScanGroup", "The Tournament of Chapter Title", new[] { "The Other Chapter Title" })]
        [TestCase("Series.Title.T27.Ch.200.Chapter.Title.French.Retail.Comic.eBook-TONER", "Chapter Title", new[] { "The Other Chapter Title" })]
        public void should_handle_special(string releaseTitle, string expectedTitle, string[] rejectedTitles)
        {
            GivenWorksWithTitles(rejectedTitles.Concat(new[] { expectedTitle }).ToArray());

            var work = Subject.FindWorkByTitle(1, releaseTitle);

            work.Should().NotBeNull();
            work.Title.Should().Be(expectedTitle);
        }

        [Test]
        public void should_handle_special_with_apostrophe_in_title()
        {
            var releaseTitle = "[TeamFR] Series Title T39 Ch.410 - Chapter Title's End (VF) [Retail]";
            var title = "Chapter Title's End";

            GivenWorksWithTitles(title);

            var work = Subject.FindWorkByTitle(1, releaseTitle);

            work.Should().NotBeNull();
            work.Title.Should().Be(title);
        }

        [TestCase("[ScanTeam] Series Title Ch.1060 - The Chapter Title (Digital FHD)", "The Chapter Title")]
        [TestCase("[ScanTeam] Series Title C.1060 - The Chapter Title (Digital FHD)", "The Chapter Title")]
        [TestCase("[ScanTeam] Series Title Chapter 1060 - The Chapter Title (Digital FHD)", "The Chapter Title")]
        [TestCase("Series.Title.Ch1060.The.Chapter.Title.Digital.FHD-ScanGroup", "The Chapter Title")]
        [TestCase("Series.Title.C1060.The.Chapter.Title.Digital.FHD-ScanGroup", "The Chapter Title")]
        [TestCase("Series.Title.Chapter.1060.The.Chapter.Title.Digital.FHD-ScanGroup", "The Chapter Title")]
        public void should_handle_all_chapter_abbreviations(string releaseTitle, string expectedTitle)
        {
            GivenWorksWithTitles(expectedTitle, "Wrong Title", "Another Wrong");

            var work = Subject.FindWorkByTitle(1, releaseTitle);

            work.Should().NotBeNull();
            work.Title.Should().Be(expectedTitle);
        }

        [TestCase("[ScanTeam] Series Title Vol.105 Ch.1060 - The Chapter Title (Digital FHD)", "The Chapter Title")]
        [TestCase("[ScanTeam] Series Title V.105 Ch.1060 - The Chapter Title (Digital FHD)", "The Chapter Title")]
        [TestCase("[ScanTeam] Series Title Volume 105 Ch.1060 - The Chapter Title (Digital FHD)", "The Chapter Title")]
        [TestCase("Series.Title.Vol105.Ch1060.The.Chapter.Title.Digital.FHD-ScanGroup", "The Chapter Title")]
        [TestCase("Series.Title.V105.C1060.The.Chapter.Title.Digital.FHD-ScanGroup", "The Chapter Title")]
        [TestCase("Series.Title.Volume.105.Chapter.1060.The.Chapter.Title.Digital.FHD-ScanGroup", "The Chapter Title")]
        public void should_handle_all_volume_abbreviations(string releaseTitle, string expectedTitle)
        {
            GivenWorksWithTitles(expectedTitle, "Wrong Title", "Another Wrong");

            var work = Subject.FindWorkByTitle(1, releaseTitle);

            work.Should().NotBeNull();
            work.Title.Should().Be(expectedTitle);
        }

        [TestCase("[TeamFR] Series Title T39 Ch.410 - Chapter Title (VF) [Retail FHD]", "Chapter Title")]
        [TestCase("Series.Title.Tome.39.Ch.410.Chapter.Title.Retail.FHD-ScanGroup", "Chapter Title")]
        [TestCase("Series.Title.T39.Chapter.410.Chapter.Title.Retail.FHD-ScanGroup", "Chapter Title")]
        public void should_handle_french_tome_abbreviations(string releaseTitle, string expectedTitle)
        {
            GivenWorksWithTitles(expectedTitle, "Wrong Title", "Another Wrong");

            var work = Subject.FindWorkByTitle(1, releaseTitle);

            work.Should().NotBeNull();
            work.Title.Should().Be(expectedTitle);
        }
    }
}
