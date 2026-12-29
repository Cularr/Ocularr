using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class RunNumberParserFixture : CoreTest
    {
        [TestCase("Series Title... v1 09 Issue Title During The 1950's", 9)]
        [TestCase("Series Title v1 012 Issue Title", 12)]
        [TestCase("Series Title v1 029 36p ctc (01-1955)", 29)]
        public void should_read_issue_after_run_before_text(string title, int issue)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be("Series Title");
            result.VolumeNumbers.Should().Equal(0);
            result.AbsoluteChapterNumbers.Should().Equal(issue);
            result.RunNumber.Should().Be(1);
        }

        [TestCase("Series Title v1 #019", 1)]
        [TestCase("Series Title v2 #019", 2)]
        [TestCase("Series Title v3 019 2016", 3)]
        [TestCase("Series Title v02 019 (2011) (Digital) (Group)", 2)]
        public void should_read_run_number(string title, int run)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be("Series Title");
            result.AbsoluteChapterNumbers.Should().Equal(19);
            result.RunNumber.Should().Be(run);
        }

        [Test]
        public void should_not_set_run_number_without_run()
        {
            Parser.Parser.ParseTitle("Series Title #019").RunNumber.Should().BeNull();
        }
    }
}
