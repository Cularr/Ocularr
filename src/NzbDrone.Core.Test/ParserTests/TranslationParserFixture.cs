using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class TranslationParserFixture : CoreTest
    {
        [TestCase("Series Title v07 Ch.059.1 (HD SCANlation)", TranslationType.Fan)]
        [TestCase("Series Title Vol. 0001 Ch. 0001 - Galactica Scanlations (gb)", TranslationType.Fan)]
        [TestCase("Series Title (Scanlated) (Flame Comics) (Void) | Completed", TranslationType.Fan)]
        [TestCase("Series Title (Light Novel) v09 (Fan TL) | シリーズタイトル | Alternate Title", TranslationType.Fan)]
        [TestCase("The Series Title [LN] [Volume 5 & 6] [Fan-TL] [Epub]", TranslationType.Fan)]
        [TestCase("Series Title Light Novels (Complete) Fan TLed | Alternate Title", TranslationType.Fan)]
        [TestCase("Series Title's Chapter Title! c001-029 (Solid Quartzite), (Rosario Scans) (Fan Translation)", TranslationType.Fan)]
        [TestCase("Series Title Vol. 1-6 (fan-translations)", TranslationType.Fan)]
        [TestCase("Series Title (dmntsf.net) Scanned and Fan Translated", TranslationType.Fan)]
        [TestCase("Series_Title_Vol._1-6_(fan-translations).cbz", TranslationType.Fan)]
        [TestCase("Series Title - Chapter 81 [MTL]", TranslationType.Machine)]
        [TestCase("Series Title [LN ~ v01-09; MTL] (Alternate Title)", TranslationType.Machine)]
        [TestCase("Series Title / Alternate Title Novel Volume 10 - Volume Title (Unofficial AI Translation)", TranslationType.Machine)]
        [TestCase("シリーズタイトル。 第01-03巻", TranslationType.Unknown)]
        [TestCase("Series Title - c.332", TranslationType.Unknown)]
        [TestCase("Series Title - Alternate Title [Mochiguma Translations].epub", TranslationType.Unknown)]
        [TestCase("Series Title v09 (Digital)", TranslationType.Unknown)]
        [TestCase("Series Title (Official Colored) v01", TranslationType.Unknown)]
        [TestCase("", TranslationType.Unknown)]
        [TestCase(null, TranslationType.Unknown)]
        public void should_parse_translation_type(string title, TranslationType expected)
        {
            TranslationParser.ParseTranslationType(title).Should().Be(expected);
        }

        [TestCase("Series Title v07 Ch.059.1 (HD SCANlation)", TranslationType.Fan)]
        [TestCase("Series Title - Chapter 81 [MTL]", TranslationType.Machine)]
        [TestCase("Series Title v09 (Digital)", TranslationType.Unknown)]
        public void should_set_translation_type_when_parsing_title(string title, TranslationType expected)
        {
            Parser.Parser.ParseTitle(title).TranslationType.Should().Be(expected);
        }

        [TestCase("Series Title Fan TL v07", "Series Title", TranslationType.Fan)]
        [TestCase("Series Title MTL v07", "Series Title", TranslationType.Machine)]
        [TestCase("Series Title [Fan-TL] v07", "Series Title", TranslationType.Fan)]
        [TestCase("The Scanlated Series 012", "The Scanlated Series", TranslationType.Fan)]
        public void should_remove_translation_marker_from_series_title(string title, string seriesTitle, TranslationType expected)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be(seriesTitle);
            result.TranslationType.Should().Be(expected);
        }

        [TestCase("Series Title Fan TL", "Series Title", TranslationType.Fan)]
        [TestCase("Series Title MTL", "Series Title", TranslationType.Machine)]
        public void should_remove_translation_marker_from_volume_title(string title, string seriesTitle, TranslationType expected)
        {
            var result = Parser.Parser.ParseVolumeTitle(title);

            result.SeriesTitle.Should().Be(seriesTitle);
            result.TranslationType.Should().Be(expected);
        }

        [TestCase("Series_Title_MTL.cbz", "Series_Title.cbz", TranslationType.Machine)]
        [TestCase("Series_Title_Fan_TL.cbz", "Series_Title.cbz", TranslationType.Fan)]
        public void should_remove_underscored_translation_marker_from_volume_title(string title, string unmarked, TranslationType expected)
        {
            var result = Parser.Parser.ParseVolumeTitle(title);

            result.SeriesTitle.Should().Be(Parser.Parser.ParseVolumeTitle(unmarked).SeriesTitle);
            result.TranslationType.Should().Be(expected);
        }
    }
}
