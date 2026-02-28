using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SequentialVersionFixture : CoreTest
    {
        [TestCase("Sequential Title - Ch.001 - (Digital) [Aquila]", 1)]
        [TestCase("Sequential Title - Ch.001v2 - (Digital) [Aquila]", 2)]
        [TestCase("Sequential Title - Ch.001 v2 - (Digital) [Aquila]", 2)]
        [TestCase("[SubsPlease] Sequential Title - Ch.001 (Digital) [B1F227CF]", 1)]
        [TestCase("[SubsPlease] Sequential Title - Ch.001v2 (Digital) [B1F227CF]", 2)]
        [TestCase("[SubsPlease] Sequential Title - Ch.001 v2 (Digital) [B1F227CF]", 2)]
        public void should_be_able_to_parse_repack(string title, int version)
        {
            var result = QualityParser.ParseQuality(title);
            result.Revision.Version.Should().Be(version);
        }
    }
}
