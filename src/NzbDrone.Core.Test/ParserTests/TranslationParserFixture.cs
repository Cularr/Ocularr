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
        [TestCase("Choujin X v07 Ch.059.1 (HD SCANlation)", TranslationType.Fan)]
        [TestCase("Killing Bites Vol. 0001 Ch. 0001 - Galactica Scanlations (gb)", TranslationType.Fan)]
        [TestCase("Solo Leveling (Scanlated) (Flame Comics) (Void) | Completed", TranslationType.Fan)]
        [TestCase("Adachi and Shimamura (Light Novel) v09 (Fan TL) | 安達としまむら | Adachi to Shimamura", TranslationType.Fan)]
        [TestCase("The Eminence in Shadow [LN] [Volume 5 & 6] [Fan-TL] [Epub]", TranslationType.Fan)]
        [TestCase("Unlimited Fafnir Light Novels (Complete) Fan TLed | Juuou Mujin no Fafnir", TranslationType.Fan)]
        [TestCase("You're Under Arrest! c001-029 (Taiho Shichauzo), (Rosario Scans) (Fan Translation)", TranslationType.Fan)]
        [TestCase("Hakaijuu Vol. 1-6 (fan-translations)", TranslationType.Fan)]
        [TestCase("Kingdom (dmntsf.net) Scanned and Fan Translated", TranslationType.Fan)]
        [TestCase("Hakaijuu_Vol._1-6_(fan-translations).cbz", TranslationType.Fan)]
        [TestCase("Shiotaiou no Sato-san ga Ore ni dake Amai - Chapter 81 [MTL]", TranslationType.Machine)]
        [TestCase("Madan no Ou to Michelia [LN ~ v01-09; MTL] (Lord Marksman and Michelia)", TranslationType.Machine)]
        [TestCase("Otherside Picnic / Urasekai Picnic Novel Volume 10 - Iori Miyazawa (Unofficial AI Translation)", TranslationType.Machine)]
        [TestCase("異世界トリップしたTL小説愛好家、閨の記録係になる。 第01-03巻", TranslationType.Unknown)]
        [TestCase("Nano Machine - c.332", TranslationType.Unknown)]
        [TestCase("Tatami Time Machine Blues - Yojouhan Time Machine Blues [Mochiguma Translations].epub", TranslationType.Unknown)]
        [TestCase("Chainsaw Man v09 (Digital)", TranslationType.Unknown)]
        [TestCase("Chainsaw Man (Official Colored) v01", TranslationType.Unknown)]
        [TestCase("", TranslationType.Unknown)]
        [TestCase(null, TranslationType.Unknown)]
        public void should_parse_translation_type(string title, TranslationType expected)
        {
            TranslationParser.ParseTranslationType(title).Should().Be(expected);
        }

        [TestCase("Choujin X v07 Ch.059.1 (HD SCANlation)", TranslationType.Fan)]
        [TestCase("Shiotaiou no Sato-san ga Ore ni dake Amai - Chapter 81 [MTL]", TranslationType.Machine)]
        [TestCase("Chainsaw Man v09 (Digital)", TranslationType.Unknown)]
        public void should_set_translation_type_when_parsing_title(string title, TranslationType expected)
        {
            Parser.Parser.ParseTitle(title).TranslationType.Should().Be(expected);
        }

        [TestCase("Choujin X Fan TL v07", "Choujin X", TranslationType.Fan)]
        [TestCase("Choujin X MTL v07", "Choujin X", TranslationType.Machine)]
        [TestCase("Choujin X [Fan-TL] v07", "Choujin X", TranslationType.Fan)]
        [TestCase("The Scanlated Series 012", "The Scanlated Series", TranslationType.Fan)]
        public void should_remove_translation_marker_from_series_title(string title, string seriesTitle, TranslationType expected)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.SeriesTitle.Should().Be(seriesTitle);
            result.TranslationType.Should().Be(expected);
        }

        [TestCase("Look Back Fan TL", "Look Back", TranslationType.Fan)]
        [TestCase("Look Back MTL", "Look Back", TranslationType.Machine)]
        public void should_remove_translation_marker_from_volume_title(string title, string seriesTitle, TranslationType expected)
        {
            var result = Parser.Parser.ParseVolumeTitle(title);

            result.SeriesTitle.Should().Be(seriesTitle);
            result.TranslationType.Should().Be(expected);
        }

        [TestCase("Look_Back_MTL.cbz", "Look_Back.cbz", TranslationType.Machine)]
        [TestCase("Look_Back_Fan_TL.cbz", "Look_Back.cbz", TranslationType.Fan)]
        public void should_remove_underscored_translation_marker_from_volume_title(string title, string unmarked, TranslationType expected)
        {
            var result = Parser.Parser.ParseVolumeTitle(title);

            result.SeriesTitle.Should().Be(Parser.Parser.ParseVolumeTitle(unmarked).SeriesTitle);
            result.TranslationType.Should().Be(expected);
        }
    }
}
