using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class VolumeTitleYearParserFixture : CoreTest
    {
        [TestCase("Series-Title by Leopard Thyme - The Complete Collection (2021) (Digital) (danke-Empire).cbz", "Series-Title by Leopard Thyme - The Complete Collection", 2021)]
        [TestCase("Series Title (Digital) (1r0n).cbz", "Series Title", 0)]
        public void should_parse_year_of_volume_title(string title, string seriesTitle, int year)
        {
            var result = Parser.Parser.ParseVolumeTitle(title);

            result.SeriesTitle.Should().Be(seriesTitle);
            result.SeriesTitleInfo.Year.Should().Be(year);
        }
    }
}
