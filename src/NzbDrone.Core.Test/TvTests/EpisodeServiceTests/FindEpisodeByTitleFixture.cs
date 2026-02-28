using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ComicTests.ChapterServiceTests
{
    [TestFixture]
    public class FindChapterByTitleFixture : CoreTest<ChapterService>
    {
        private List<Chapter> _chapters;

        [SetUp]
        public void Setup()
        {
            _chapters = Builder<Chapter>.CreateListOfSize(5)
                                        .Build()
                                        .ToList();
        }

        private void GivenChaptersWithTitles(params string[] titles)
        {
            for (var i = 0; i < titles.Length; i++)
            {
                _chapters[i].Title = titles[i];
            }

            Mocker.GetMock<IChapterRepository>()
                  .Setup(s => s.GetChapters(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(_chapters);
        }

        [Test]
        public void should_find_chapter_by_title()
        {
            const string expectedTitle = "The Promised Neverland: Search for Minerva";
            GivenChaptersWithTitles(expectedTitle);

            Subject.FindChapterByTitle(1, 1, "[ScanTeam] The Promised Neverland Ch.037 - Search for Minerva (2020) (Digital)")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [Test]
        public void should_prefer_longer_match()
        {
            const string expectedTitle = "Attack on Titan: The Battle of Trost";
            GivenChaptersWithTitles("Attack on Titan", expectedTitle);

            Subject.FindChapterByTitle(1, 1, "Attack.on.Titan.Ch.007.The.Battle.of.Trost.1080p.Digital-ScanGroup")
                   .Title
                   .Should()
                   .Be(expectedTitle);
        }

        [Test]
        public void should_return_null_when_no_match_is_found()
        {
            GivenChaptersWithTitles();

            Subject.FindChapterByTitle(1, 1, "One.Piece.Ch.1000.The.New.Emperor.1080p.Digital-ScanTeam")
                   .Should()
                   .BeNull();
        }

        [Test]
        public void should_handle_special_chapters()
        {
            const string expectedTitle = "One Piece: Romance Dawn";
            GivenChaptersWithTitles("One Piece", expectedTitle, "One Piece Romance Dawn 2");

            Subject.FindChapterByTitle(1, 1, "One.Piece.Ch.000.Romance.Dawn.1080p.Digital-ScanGroup")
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
            GivenChaptersWithTitles(rejectedTitles.Concat(new[] { expectedTitle }).ToArray());

            var chapter = Subject.FindChapterByTitle(1, 0, releaseTitle);

            chapter.Should().NotBeNull();
            chapter.Title.Should().Be(expectedTitle);
        }

        [Test]
        public void should_handle_special_with_apostrophe_in_title()
        {
            var releaseTitle = "[TeamFR] My Hero Academia T39 Ch.410 - All For One's Downfall (VF) [Retail]";
            var title = "All For One's Downfall";

            GivenChaptersWithTitles(title);

            var chapter = Subject.FindChapterByTitle(1, 0, releaseTitle);

            chapter.Should().NotBeNull();
            chapter.Title.Should().Be(title);
        }
    }
}
