using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class PublisherParserFixture : CoreTest
    {
        [TestCase("Series Title Vol 03-05 (Dark Horse) (Digital).cbz", "Dark Horse")]
        [TestCase("Yen.Press-Series.Title.v01.HYBRID.COMIC-GROUP", "Yen Press")]
        [TestCase("Yen.Press.-.Series.Title.Vol.13.Comic.2025.Retail.Comic.eBook-BitBook", "Yen Press")]
        [TestCase("Series Title v01 (2020) (Digital) (Viz) (danke-Empire).cbz", "Viz")]
        [TestCase("Series Title v01 (Seven_Seas) (Digital).cbz", "Seven Seas")]
        public void should_parse_publisher(string title, string publisher)
        {
            Parser.Parser.ParseTitle(title).Publisher.Should().Be(publisher);
        }

        [TestCase("Series Title v01 c001 (2003) (Digital) (danke-Empire).cbz")]
        [TestCase("Series.Title.v04.Ch.013.Digital.FHD-Cyphanix")]
        [TestCase("Denpa Series to Title v01 (Digital).cbz")]
        [TestCase("Denpa.Series.to.Title.v01.Digital.HD-GROUP")]
        public void should_not_parse_publisher_when_title_has_none(string title)
        {
            Parser.Parser.ParseTitle(title).Publisher.Should().BeNull();
        }

        [TestCase("Series Title Vol 03-05 (Dark Horse) (Digital).cbz", null)]
        [TestCase("Series Title v01 c001 (2003) (Digital) (danke-Empire).cbz", "danke-Empire")]
        public void should_not_take_publisher_as_release_group(string title, string releaseGroup)
        {
            Parser.Parser.ParseTitle(title).ReleaseGroup.Should().Be(releaseGroup);
        }
    }
}
