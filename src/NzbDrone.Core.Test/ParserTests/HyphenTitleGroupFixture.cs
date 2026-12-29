using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class HyphenTitleGroupFixture : CoreTest
    {
        [Test]
        public void should_keep_hyphenated_title_word_out_of_group()
        {
            var result = Parser.Parser.ParseTitle("Series Roi-Démon T01");

            result.SeriesTitle.Should().Be("Series Roi-Démon");
            result.VolumeNumbers.Should().Equal(1);
            result.ReleaseGroup.Should().BeNull();
        }

        [Test]
        public void should_read_group_after_volume()
        {
            ReleaseGroupParser.ParseReleaseGroup("Series Title T01-Group").Should().Be("Group");
        }
    }
}
