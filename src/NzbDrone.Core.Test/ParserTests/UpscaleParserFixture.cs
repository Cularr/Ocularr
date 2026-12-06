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
        [TestCase("(一般コミック) [山田一郎] SERIES TITLE 全06巻 (Upscaled)", true)]
        [TestCase("[田中誠×鈴木一男×花] シリーズタイトル 第01巻 Waifu2x", true)]
        [TestCase("[小林健太郎] シリーズタイトル 第21巻 - Alternate Title Vol 21 [waifu2x]", true)]
        [TestCase("SERIES TITLE RAW COLORED 1-45 (WAIFU2X ENLARGED)", true)]
        [TestCase("Series.Title.Ch.009.UPSCALE.Scan.FHD-zebra", true)]
        [TestCase("시리즈 제목 03권_WAIFU2X_NOISE2_SCALE_X1_4", true)]
        [TestCase("Series Title v09 (Digital)", false)]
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
        [TestCase("Series Title - c001 - p001.png", false)]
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

        [TestCase("Series Title v07 Digital FHD Upscaled", "Series Title v07 Digital FHD")]
        [TestCase("Series Title v07 Digital UHQ Upscaled", "Series Title v07 Digital UHQ")]
        [TestCase("Series Title v07 Retail FHD Upscaled", "Series Title v07 Retail FHD")]
        public void should_keep_original_source_when_parsing_quality(string title, string unmarked)
        {
            QualityParser.ParseQuality(title).Quality.Should().Be(QualityParser.ParseQuality(unmarked).Quality);
        }

        [Test]
        public void should_remap_parsed_upscaled_release_quality()
        {
            var parsed = Parser.Parser.ParseTitle("Series Title v07 Digital FHD Upscaled");
            var original = parsed.Quality.Quality;

            UpscaleParser.RemapReleaseQuality(parsed);

            parsed.Quality.Quality.Source.Should().Be(QualitySource.WebRip);
            parsed.Quality.Quality.Should().Be(UpscaleParser.RemapQuality(original));
        }

        [Test]
        public void should_not_remap_parsed_release_without_marker()
        {
            var parsed = Parser.Parser.ParseTitle("Series Title v07 Digital FHD");
            var original = parsed.Quality.Quality;

            UpscaleParser.RemapReleaseQuality(parsed);

            parsed.Quality.Quality.Should().Be(original);
        }

        [TestCase("Series Title v07 [waifu2x]")]
        [TestCase("Series Title v07 (Upscaled)")]
        public void should_set_upscaled_and_clean_series_title(string title)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.Upscaled.Should().BeTrue();
            result.SeriesTitle.Should().Be("Series Title");
        }

        [TestCase("Series Title Fan TL Upscaled")]
        [TestCase("Series Title Upscaled MTL")]
        public void should_remove_combined_trailing_markers_from_volume_title(string title)
        {
            Parser.Parser.ParseVolumeTitle(title).SeriesTitle.Should().Be("Series Title");
        }

        [TestCase("Series Title Fan TL Upscaled c059")]
        [TestCase("Series Title Waifu2x MTL c059")]
        public void should_remove_combined_trailing_markers_from_series_name(string title)
        {
            Parser.Parser.ParseTitle(title).SeriesTitle.Should().Be("Series Title");
        }

        [Test]
        public void should_detect_marker_dropped_by_title_cleanup()
        {
            Parser.Parser.ParseTitle("[GM-Team][国漫][Series Title][Upscaled][2019][234][Scan]").Upscaled.Should().BeTrue();
        }

        [Test]
        public void should_remove_upscale_marker_from_volume_title()
        {
            var result = Parser.Parser.ParseVolumeTitle("Series Title (Upscaled)");

            result.Upscaled.Should().BeTrue();
            result.SeriesTitle.Should().Be("Series Title");
        }
    }
}
