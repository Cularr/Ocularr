using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkTitlesFixture : CoreTest
    {
        private Work _work;

        [SetUp]
        public void Setup()
        {
            _work = new Work
            {
                MainTitle = "Plain",
                Titles = new List<WorkTitle>
                {
                    new() { Language = Language.Japanese, Title = "Japanese" },
                    new() { Language = Language.English, Title = "English" },
                    new() { Language = Language.German, Title = "German" }
                }
            };
        }

        [Test]
        public void should_pick_selected_language()
        {
            _work.PickTitle(Language.German, Language.Japanese).Should().Be("German");
        }

        [Test]
        public void should_pick_title_that_is_also_in_selected_language()
        {
            _work.Titles[0].AlsoIn = new List<Language> { Language.French };

            _work.PickTitle(Language.French, Language.Korean).Should().Be("Japanese");
        }

        [Test]
        public void should_fall_back_to_english()
        {
            _work.PickTitle(Language.French, Language.Japanese).Should().Be("English");
        }

        [Test]
        public void should_fall_back_to_original_language()
        {
            _work.Titles.RemoveAll(t => t.Language == Language.English);

            _work.PickTitle(Language.French, Language.Japanese).Should().Be("Japanese");
        }

        [Test]
        public void should_fall_back_to_main_title()
        {
            _work.PickTitle(Language.French, Language.Korean).Should().Be("English");

            _work.Titles.Clear();

            _work.PickTitle(Language.French, Language.Korean).Should().Be("Plain");
        }

        [Test]
        public void should_list_every_title_once()
        {
            _work.Title = "German";

            _work.AllTitles.Should().Equal("German", "Plain", "Japanese", "English");
        }
    }
}
