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
            const string expectedTitle = "Search for Minerva";
            GivenWorksWithTitles(expectedTitle);

            Subject.FindWorkByTitle(1, "[ScanTeam] The Promised Neverland Ch.037 - Search for Minerva (2020) (Digital)")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [Test]
        public void should_find_work_by_title_in_another_language()
        {
            GivenWorksWithTitles("Die Suche nach Minerva");
            _works[0].Titles = new List<WorkTitle> { new() { Language = Language.English, Title = "Search for Minerva" } };

            Subject.FindWorkByTitle(1, "[ScanTeam] The Promised Neverland Ch.037 - Search for Minerva (2020) (Digital)")
                   .Should()
                   .BeSameAs(_works[0]);
        }

        [Test]
        public void should_ignore_main_works()
        {
            GivenWorksWithTitles("Search for Minerva");
            _works[0].CountType = WorkCountType.Main;

            Subject.FindWorkByTitle(1, "[ScanTeam] The Promised Neverland Ch.037 - Search for Minerva (2020) (Digital)")
                   .Should()
                   .BeNull();
        }

        [Test]
        public void should_prefer_longer_match()
        {
            const string expectedTitle = "The Battle of Trost";
            GivenWorksWithTitles("The Battle", expectedTitle);

            Subject.FindWorkByTitle(1, "Attack.on.Titan.Ch.007.The.Battle.of.Trost.Digital.FHD-ScanGroup")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [Test]
        public void should_return_null_when_no_match_is_found()
        {
            GivenWorksWithTitles();

            Subject.FindWorkByTitle(1, "One.Piece.Ch.1000.The.New.Emperor.Digital.FHD-ScanTeam")
                   .Should()
                   .BeNull();
        }

        [Test]
        public void should_handle_special_works()
        {
            const string expectedTitle = "Romance Dawn";
            GivenWorksWithTitles("Romance", expectedTitle, "Romance Dawn 2");

            Subject.FindWorkByTitle(1, "One.Piece.Ch.000.Romance.Dawn.Digital.FHD-ScanGroup")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [TestCase("[ScanTeam] One Piece Vol.105 Ch.1060 - The New Emperor (French) (Digital)", "The New Emperor", new[] { "The Will of D.", "The Straw Hat Pirates" })]
        [TestCase("Naruto.Tome.72.Ch.700.The.Final.Valley.French.Retail.Comic.eBook-ScanGroup", "The Final Valley", new[] { "The Last Battle" })]
        [TestCase("Dragon.Ball.Super.T21.Ch.088.The.Tournament.of.Power.French.Retail.Comic.eBook-ScanGroup", "The Tournament of Power", new[] { "The Zeno Expo" })]
        [TestCase("Jujutsu.Kaisen.T27.Ch.200.Shibuya.Incident.French.Retail.Comic.eBook-TONER", "Shibuya Incident", new[] { "The Culling Game" })]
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
            var releaseTitle = "[TeamFR] My Hero Academia T39 Ch.410 - All For One's Downfall (VF) [Retail]";
            var title = "All For One's Downfall";

            GivenWorksWithTitles(title);

            var work = Subject.FindWorkByTitle(1, releaseTitle);

            work.Should().NotBeNull();
            work.Title.Should().Be(title);
        }

        [TestCase("[ScanTeam] One Piece Ch.1060 - The New Emperor (Digital FHD)", "The New Emperor")]
        [TestCase("[ScanTeam] One Piece C.1060 - The New Emperor (Digital FHD)", "The New Emperor")]
        [TestCase("[ScanTeam] One Piece Chapter 1060 - The New Emperor (Digital FHD)", "The New Emperor")]
        [TestCase("One.Piece.Ch1060.The.New.Emperor.Digital.FHD-ScanGroup", "The New Emperor")]
        [TestCase("One.Piece.C1060.The.New.Emperor.Digital.FHD-ScanGroup", "The New Emperor")]
        [TestCase("One.Piece.Chapter.1060.The.New.Emperor.Digital.FHD-ScanGroup", "The New Emperor")]
        public void should_handle_all_chapter_abbreviations(string releaseTitle, string expectedTitle)
        {
            GivenWorksWithTitles(expectedTitle, "Wrong Title", "Another Wrong");

            var work = Subject.FindWorkByTitle(1, releaseTitle);

            work.Should().NotBeNull();
            work.Title.Should().Be(expectedTitle);
        }

        [TestCase("[ScanTeam] One Piece Vol.105 Ch.1060 - The New Emperor (Digital FHD)", "The New Emperor")]
        [TestCase("[ScanTeam] One Piece V.105 Ch.1060 - The New Emperor (Digital FHD)", "The New Emperor")]
        [TestCase("[ScanTeam] One Piece Volume 105 Ch.1060 - The New Emperor (Digital FHD)", "The New Emperor")]
        [TestCase("One.Piece.Vol105.Ch1060.The.New.Emperor.Digital.FHD-ScanGroup", "The New Emperor")]
        [TestCase("One.Piece.V105.C1060.The.New.Emperor.Digital.FHD-ScanGroup", "The New Emperor")]
        [TestCase("One.Piece.Volume.105.Chapter.1060.The.New.Emperor.Digital.FHD-ScanGroup", "The New Emperor")]
        public void should_handle_all_volume_abbreviations(string releaseTitle, string expectedTitle)
        {
            GivenWorksWithTitles(expectedTitle, "Wrong Title", "Another Wrong");

            var work = Subject.FindWorkByTitle(1, releaseTitle);

            work.Should().NotBeNull();
            work.Title.Should().Be(expectedTitle);
        }

        [TestCase("[TeamFR] My Hero Academia T39 Ch.410 - Plus Ultra (VF) [Retail FHD]", "Plus Ultra")]
        [TestCase("My.Hero.Academia.Tome.39.Ch.410.Plus.Ultra.Retail.FHD-ScanGroup", "Plus Ultra")]
        [TestCase("My.Hero.Academia.T39.Chapter.410.Plus.Ultra.Retail.FHD-ScanGroup", "Plus Ultra")]
        public void should_handle_french_tome_abbreviations(string releaseTitle, string expectedTitle)
        {
            GivenWorksWithTitles(expectedTitle, "Wrong Title", "Another Wrong");

            var work = Subject.FindWorkByTitle(1, releaseTitle);

            work.Should().NotBeNull();
            work.Title.Should().Be(expectedTitle);
        }
    }
}
