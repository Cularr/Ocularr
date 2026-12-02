using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class EditedParserFixture : CoreTest
    {
        [TestCase("Death Note (2005-2007) (Digital) (KG Manga) (ED)", true)]
        [TestCase("Hibiki's Magic v01-02 (Digital) (rocky93) (ED)", true)]
        [TestCase("Kingdom v01-12 (2025-2026) (Digital) (1r0n, Bingbong) (ED-Japanese Names)", true)]
        [TestCase("Crazy For You (2015) (KG Manga) (ED)", true)]
        [TestCase("Death Note (2005-2007) (Digital) (KG Manga)", false)]
        [TestCase("Spoil Me Plzzz, Hinamori-san! v01 (2024) (Digital) (PRE) (LuCaZ)", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void should_detect_edited(string title, bool expected)
        {
            EditedParser.IsEdited(title).Should().Be(expected);
        }

        [Test]
        public void should_set_edited_without_changing_title_or_group()
        {
            var result = Parser.Parser.ParseTitle("Cat Companions Maruru and Hachi v01-06 (2024-2026) (Digital) (1r0n, Rillant) (ED)");

            result.Edited.Should().BeTrue();
            result.SeriesTitle.Should().Be("Cat Companions Maruru and Hachi");
            result.ReleaseGroup.Should().Be("1r0n, Rillant");
        }

        [Test]
        public void should_not_set_edited_on_unedited_release()
        {
            Parser.Parser.ParseTitle("Hibiki's Magic v01-02 (Digital) (rocky93)").Edited.Should().BeFalse();
        }
    }
}
