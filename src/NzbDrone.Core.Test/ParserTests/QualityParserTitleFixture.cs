using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Test.ParserTests
{
    public partial class QualityParserFixture
    {
        [TestCase("Series Title Trash v01 (2026) (Digital)")]
        [TestCase("Vector Title v01 (2026) (Digital)")]
        [TestCase("Title HD v01 (2026) (Digital)")]
        public void should_not_read_quality_from_series_title(string title)
        {
            Parser.Parser.ParseTitle(title).Quality.Quality.Should().Be(Quality.DigitalLQ);
        }

        [TestCase("Master Title v01 (2026)", QualitySource.Master)]
        [TestCase("Hybrid Title v01 (2026)", QualitySource.Hybrid)]
        [TestCase("[Group Name][Master Title][第42話].cbz", QualitySource.Master)]
        public void should_not_read_source_from_series_title(string title, QualitySource source)
        {
            Parser.Parser.ParseTitle(title).Quality.Quality.Source.Should().NotBe(source);
        }

        [TestCase("[Digital Vector] Series Title v01", "Digital Vector")]
        [TestCase("Series Title v01 (Digital) (Trash)", "Scan ELQ")]
        [TestCase("Series Title - Digital Colored Comics v01 (2022) (Group Name)", "Digital LQ")]
        [TestCase("시리즈 제목(스캔) 17권", "Scan LQ")]
        [TestCase("シリーズタイトル（電子版） 第01巻.cbz", "Digital LQ")]
        [TestCase("Series Title Digital HQ-RlsGrp (2016) #001.cbz", "Digital HQ")]
        public void should_keep_quality_tags_outside_series_title(string title, string quality)
        {
            Parser.Parser.ParseTitle(title).Quality.Quality.Name.Should().Be(quality);
        }

        [TestCase("Series Title v01 (Digital) (UHQ) (LQ)")]
        [TestCase("Series Title v01 (Digital) (LQ) (UHQ)")]
        [TestCase("Series Title v01 (Digital) (4K) (720p)")]
        public void should_take_lowest_size_word(string title)
        {
            QualityParser.ParseQuality(title).Quality.Should().Be(Quality.DigitalLQ);
        }

        [TestCase("Series Title v01 (Digital) (1000x1400) (2560px) (x3648) (UHQ)", "Digital MQ")]
        [TestCase("Series Title v01 (Digital) (1000px) (x3648) (UHQ)", "Digital MQ")]
        [TestCase("Series Title v01 (Digital) (x1600) (UHQ)", "Digital MQ")]
        public void should_prefer_pixel_sizes_over_size_words(string title, string quality)
        {
            QualityParser.ParseQuality(title).Quality.Name.Should().Be(quality);
        }

        [TestCase("Series Title v01 (Digital) (x1600)", "Digital MQ")]
        [TestCase("Series Title v01 (Digital) (x2400)", "Digital HQ")]
        [TestCase("Series Title v01 (Digital) [x3648]", "Digital UHQ")]
        public void should_read_page_height_tag(string title, string quality)
        {
            var result = QualityParser.ParseQuality(title);

            result.Quality.Name.Should().Be(quality);
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Name);
        }

        [TestCase("Series Title v01 (x2400)")]
        [TestCase("Series Title v01 [x2400]")]
        [TestCase("Series Title - Chapter 021 (Digital) [x2400] [English].cbz")]
        public void should_not_read_page_height_tag_as_release_group_or_scan(string title)
        {
            var result = Parser.Parser.ParseTitle(title);

            result.ReleaseGroup.Should().BeNull();
            result.Quality.Quality.Source.Should().NotBe(QualitySource.Scan);
        }

        [TestCase("Series Title v01 (Digital) (Name-Empire) [x2400].cbz", "Name-Empire")]
        [TestCase("Series Title v01 (Digital) (x2400) (Name-Empire).cbz", "Name-Empire")]
        [TestCase("Series Title 052 (2008) (c2c) (Name-DCP) (x2400).cbz", "Name-DCP")]
        [TestCase("Series Title 001 (2016) Digital HQ-Name-Empire [x2400].cbz", "Name-Empire")]
        [TestCase("Series.Title.v01.[Digital].[GroupName].[x2400].cbz", "GroupName")]
        [TestCase("シリーズタイトル 第01‐03巻 [コミック][EPUB][DL版] [x2400] - GroupName", "GroupName")]
        [TestCase("Series Title v01 (Digital) (2560px) (GroupName)", "GroupName")]
        [TestCase("Series Title v01 (Digital) (GroupName) (2560px).cbz", "GroupName")]
        public void should_keep_release_group_around_page_height_tag(string title, string group)
        {
            Parser.ReleaseGroupParser.ParseReleaseGroup(title).Should().Be(group);
        }
    }
}
