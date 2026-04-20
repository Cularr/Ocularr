using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SequentialMetadataParserFixture : CoreTest
    {
        [TestCase("[danke-Empire]_Sakamoto_Days_031_(Digital_ScanHD)_[6B7FD717]", "danke-Empire", "6B7FD717")]
        [TestCase("[Aquila]_Gachiakuta_-_100_[ScanHD][859EEAFA]", "Aquila", "859EEAFA")]
        [TestCase("[1r0n]_Blue_Lock_-_264_(Digital)_[5C7BC4F9]", "1r0n", "5C7BC4F9")]
        [TestCase("[Rillant]_Goblin_Slayer_-_033_[Digital]", "Rillant", "")]
        [TestCase("[SubsPlease] Witch Hat Atelier - 079 [ScanHD].cbz", "SubsPlease", "")]
        [TestCase("[1r0n].Jujutsu.Kaisen.v15.Ch.128.[Digital].[C65D4B1F].cbz", "1r0n", "C65D4B1F")]
        [TestCase("[1r0n].Jujutsu.Kaisen.v15.Ch.128[Digital].[C65D4B1F]", "1r0n", "C65D4B1F")]
        [TestCase("[1r0n].Jujutsu.Kaisen.v15.Ch.128.[Digital].cbz", "1r0n", "")]
        [TestCase("[K-F] Edens Zero 214", "K-F", "")]
        [TestCase("[K-F] Edens Zero Ch.14 214", "K-F", "")]
        [TestCase("[K-F] Edens Zero v10c14 214", "K-F", "")]
        [TestCase("[K-F] Edens Zero 214 v10c14", "K-F", "")]
        [TestCase("Choujin X - Ch.059 - Awakening [Lunar].cbz", "Lunar", "")]
        [TestCase("[Aquila]Dungeon Builder Ch.001 Demon King's Labyrinth [nao] [9C57891E].cbz", "Aquila", "9C57891E")]
        [TestCase("[S-T-D] Blue Box! - 172 (Digital ScanHD) [59B3F2EA].cbz", "S-T-D", "59B3F2EA")]

        // These tests are dupes of the above, except with parenthesized hashes instead of square bracket
        [TestCase("[danke-Empire]_Sakamoto_Days_031_(Digital_ScanHD)_(6B7FD717)", "danke-Empire", "6B7FD717")]
        [TestCase("[Aquila]_Gachiakuta_-_100_[ScanHD](859EEAFA)", "Aquila", "859EEAFA")]
        [TestCase("[1r0n]_Blue_Lock_-_264_(Digital)_(5C7BC4F9)", "1r0n", "5C7BC4F9")]
        [TestCase("[Rillant]_Goblin_Slayer_-_033_[Digital]", "Rillant", "")]
        [TestCase("[SubsPlease] Witch Hat Atelier - 079 [ScanHD].cbz", "SubsPlease", "")]
        [TestCase("[1r0n].Jujutsu.Kaisen.v15.Ch.128.[Digital].(C65D4B1F).cbz", "1r0n", "C65D4B1F")]
        [TestCase("[1r0n].Jujutsu.Kaisen.v15.Ch.128[Digital].(C65D4B1F)", "1r0n", "C65D4B1F")]
        [TestCase("[1r0n].Jujutsu.Kaisen.v15.Ch.128.[Digital].cbz", "1r0n", "")]
        [TestCase("[K-F] Edens Zero 214", "K-F", "")]
        [TestCase("[K-F] Edens Zero Ch.14 214", "K-F", "")]
        [TestCase("[K-F] Edens Zero v10c14 214", "K-F", "")]
        [TestCase("[K-F] Edens Zero 214 v10c14", "K-F", "")]
        [TestCase("Choujin X - Ch.059 - Awakening [Lunar].cbz", "Lunar", "")]
        [TestCase("[Aquila]Dungeon Builder Ch.001 Demon King's Labyrinth [nao] (9C57891E).cbz", "Aquila", "9C57891E")]
        [TestCase("[S-T-D] Blue Box! - 172 (Digital ScanHD) (59B3F2EA).cbz", "S-T-D", "59B3F2EA")]
        public void should_parse_releasegroup_and_hash(string postTitle, string subGroup, string hash)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ReleaseGroup.Should().Be(subGroup);
            result.ReleaseHash.Should().Be(hash);
        }

        [TestCase("[danke-Empire] Series Title! - Ch.031 (ScanHD 10bit) [8B00F2EA].cbz", "8B00F2EA")]
        [TestCase("[Rillant] Series Title! - Ch.093 (ScanHD 10bit) [10BBF2EA].cbz", "10BBF2EA")]
        [TestCase("[Aquila] Series Title! - Ch.100 (ScanHD 10bit) [008BF28B].cbz", "008BF28B")]
        [TestCase("[1r0n] Series Title! - Ch.264 (ScanHD 10bit) [000BF10B].cbz", "000BF10B")]
        [TestCase("[1r0n] Series Title! - Ch.265 (ScanHD 10bit) [000BF10B].cbz", "000BF10B")]
        [TestCase("[1r0n] Series Title! - CH-265 (ScanHD 10bit) [000BF10B].cbz", "000BF10B")]
        [TestCase("[SubsPlease] Series Title! - Ch.079 (ScanHD 8bit) [8B8BF2EA].cbz", "8B8BF2EA")]
        [TestCase("[nao] Series Title! - Ch.291 (ScanHD 8bit) [10B10BEA].cbz", "10B10BEA")]
        public void should_parse_release_hashes_with_10b_or_8b(string postTitle, string hash)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ReleaseHash.Should().Be(hash);
        }

        [TestCase("[Release] Series 01 (Hi10x264) [HASH].mkv")]
        [TestCase("[Release] Series 01 (10bit HEVC x265) [HASH].mkv")]
        [TestCase("[Release] Series 01 (h264) [HASH].mkv")]
        [TestCase("[Release] Series 01 (h.265) [HASH].mkv")]
        public void should_correctly_parse_real_codec_variants(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull("Title should parse successfully: " + postTitle);
        }
    }
}
