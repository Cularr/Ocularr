using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class UpscaleParserFixture : CoreTest
    {
        [TestCase("(一般コミック) [大友克洋] AKIRA 全06巻 (Upscaled)", true)]
        [TestCase("[細田守×貞本義行×優] おおかみこどもの雨と雪 第01巻 Waifu2x", true)]
        [TestCase("[岩永亮太郎] パンプキン・シザーズ 第21巻 - Pumpkin Scissors Vol 21 [waifu2x]", true)]
        [TestCase("ONE PIECE RAW COLORED 1-45 (WAIFU2X ENLARGED)", true)]
        [TestCase("Series.Title.Ch.009.UPSCALE.Scan.FHD-zebra", true)]
        [TestCase("다른 작품 03권_WAIFU2X_NOISE2_SCALE_X1_4", true)]
        [TestCase("Chainsaw Man v09 (Digital)", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void should_detect_upscaled_title(string title, bool expected)
        {
            UpscaleParser.IsUpscaled(title).Should().Be(expected);
        }

        [TestCase("page01_waifu2x_noise2_scale_x2.png", true)]
        [TestCase("001(noise_scale)(Level2)(x2.000000).png", true)]
        [TestCase("001(scale)(x2.000000).png", true)]
        [TestCase("001.jpg", false)]
        [TestCase("Chainsaw Man - c001 - p001.png", false)]
        public void should_detect_upscaled_page_name(string name, bool expected)
        {
            UpscaleParser.IsUpscaledPage(name).Should().Be(expected);
        }

        [Test]
        public void should_remap_official_sources_to_web_rip()
        {
            UpscaleParser.RemapQuality(Quality.DigitalHQ).Should().Be(Quality.WebRipHQ);
            UpscaleParser.RemapQuality(Quality.HybridMQ).Should().Be(Quality.WebRipMQ);
            UpscaleParser.RemapQuality(Quality.DigitalUHQ).Should().Be(Quality.ScanUHQ);
            UpscaleParser.RemapQuality(Quality.Master).Should().Be(Quality.ScanUHQ);
        }

        [Test]
        public void should_keep_non_official_and_vector_sources()
        {
            UpscaleParser.RemapQuality(Quality.RetailHQ).Should().Be(Quality.RetailHQ);
            UpscaleParser.RemapQuality(Quality.ScanUHQ).Should().Be(Quality.ScanUHQ);
            UpscaleParser.RemapQuality(Quality.WebRipMQ).Should().Be(Quality.WebRipMQ);
            UpscaleParser.RemapQuality(Quality.CamMQ).Should().Be(Quality.CamMQ);
            UpscaleParser.RemapQuality(Quality.DigitalVector).Should().Be(Quality.DigitalVector);
            UpscaleParser.RemapQuality(Quality.Unknown).Should().Be(Quality.Unknown);
        }

        [TestCase("Choujin X v07 Digital FHD Upscaled", "Choujin X v07 Digital FHD")]
        [TestCase("Choujin X v07 Digital UHQ Upscaled", "Choujin X v07 Digital UHQ")]
        [TestCase("Choujin X v07 Retail FHD Upscaled", "Choujin X v07 Retail FHD")]
        public void should_keep_original_source_when_parsing_quality(string title, string unmarked)
        {
            QualityParser.ParseQuality(title).Quality.Should().Be(QualityParser.ParseQuality(unmarked).Quality);
        }

        [Test]
        public void should_remap_parsed_upscaled_release_quality()
        {
            var parsed = Parser.Parser.ParseTitle("Choujin X v07 Digital FHD Upscaled");
            var original = parsed.Quality.Quality;

            UpscaleParser.RemapReleaseQuality(parsed);

            parsed.Quality.Quality.Source.Should().Be(QualitySource.WebRip);
            parsed.Quality.Quality.Should().Be(UpscaleParser.RemapQuality(original));
        }

        [Test]
        public void should_not_remap_parsed_release_without_marker()
        {
            var parsed = Parser.Parser.ParseTitle("Choujin X v07 Digital FHD");
            var original = parsed.Quality.Quality;

            UpscaleParser.RemapReleaseQuality(parsed);

            parsed.Quality.Quality.Should().Be(original);
        }

        [TestCase("Choujin X v07 [waifu2x]")]
        [TestCase("Choujin X v07 (Upscaled)")]
        public void should_set_upscaled_and_clean_series_title(string title)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.Upscaled.Should().BeTrue();
            result.SeriesTitle.Should().Be("Choujin X");
        }

        [TestCase("Look Back Fan TL Upscaled")]
        [TestCase("Look Back Upscaled MTL")]
        public void should_remove_combined_trailing_markers_from_volume_title(string title)
        {
            Parser.Parser.ParseVolumeTitle(title).SeriesTitle.Should().Be("Look Back");
        }

        [TestCase("Choujin X Fan TL Upscaled c059")]
        [TestCase("Choujin X Waifu2x MTL c059")]
        public void should_remove_combined_trailing_markers_from_series_name(string title)
        {
            Parser.Parser.ParseTitle(title).SeriesTitle.Should().Be("Choujin X");
        }

        [Test]
        public void should_detect_marker_dropped_by_title_cleanup()
        {
            Parser.Parser.ParseTitle("[GM-Team][国漫][Sequential Title][Upscaled][2019][234][Scan]").Upscaled.Should().BeTrue();
        }

        [Test]
        public void should_remove_upscale_marker_from_volume_title()
        {
            var result = Parser.Parser.ParseVolumeTitle("Look Back (Upscaled)");

            result.Upscaled.Should().BeTrue();
            result.SeriesTitle.Should().Be("Look Back");
        }
    }
}
