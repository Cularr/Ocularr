using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests
{
    [TestFixture]
    public class XmlCleanerFixture : CoreTest
    {
        [TestCase("\U00020BB7野家")]
        [TestCase("Series \U0001F600")]
        public void should_keep_characters_outside_the_basic_plane(string content)
        {
            XmlCleaner.ReplaceUnicode(content).Should().Be(content);
        }

        [TestCase(0x0008)]
        [TestCase(0xD800)]
        [TestCase(0xDC00)]
        [TestCase(0xFFFE)]
        public void should_remove_invalid_xml_characters(int invalid)
        {
            XmlCleaner.ReplaceUnicode("Bad" + (char)invalid + "Char").Should().Be("BadChar");
        }

        [Test]
        public void should_remove_lone_surrogate_at_end()
        {
            XmlCleaner.ReplaceUnicode("End" + (char)0xD842).Should().Be("End");
        }
    }
}
