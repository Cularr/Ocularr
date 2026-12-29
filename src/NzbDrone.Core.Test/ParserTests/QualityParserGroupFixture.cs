using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Test.ParserTests
{
    public partial class QualityParserFixture
    {
        [TestCase("Series Title 006 (digital) (Name of Other-Empire) (cbr)")]
        [TestCase("Series Title 009 (Digital) (Na'm-Empire)")]
        [TestCase("Series Title 001 (digital) (AB & Other-Empire)")]
        [TestCase("Series Title 051 (Digital) (Other Name-DCP) (cbz)")]
        [TestCase("Series Title 012 (2026) (Digital) ((Name-DCP)).cbz")]
        [TestCase("Series Title 022 (2026) (Digital) (Name-Empire) 000.cbz")]
        [TestCase("Series Title #1-17 (Digital) (Name-Empire) cbr")]
        [TestCase("SERIES TITLE 01 (of 08) (2013) (Publisher Name) (Name-Empire) CREATOR NAME")]
        [TestCase("Series Title Magazine 012 (2014) (Digital) (n4me Empire).cbr")]
        [TestCase("Series_Title_004__2026___Digital___Name-DCP_")]
        [TestCase("Series_Title_017__2025___digital-name-Empire_")]
        [TestCase("Series_Title_101_2012__Digital__Name_Empire")]
        [TestCase("Series_Title_003_2020_Digital_Name_Empire.cbr")]
        [TestCase("Series_Title_004_(2010)_Name-DCP.cbz")]
        [TestCase("Series Title #01(of4) [2001](name - DCP).cbr")]
        [TestCase("Series Title v07 (2022) (Digital) (Name-Empire).cbz (- Other -)")]
        [TestCase("0-Name 2012.06.25 - \"Series Title 002 (2014) (Digital) (Name-Empire).cbr\"")]
        [TestCase("Series Title (001 - 007 + TPB) (2013 - Ongoing) (Digital) (Empire)")]
        [TestCase("Series Title 01-12 (2005-2008|Digital|Name-Empire)")]
        [TestCase("Series (Publisher Name|2002-2008|Dgtl-HR|Empire)")]
        [TestCase("Series 07 (2007) (All 3 Covers) (Printer Page Order Error Fixed) (Name-DCP).cbr")]
        [TestCase("Series - Title (2005, Digital, Name-Empire)")]
        [TestCase("Series Title (2003) (digital-Empire).cbz")]
        [TestCase("Series Title v01 (Digital) (1r0n) [Name]")]
        [TestCase("[1r0n] Series Title v15 Ch.128 [Digital]")]
        [TestCase("[1r0n].Series.Title.v15.Ch.128.[Digital].cbz")]
        [TestCase("[1r0n]_Series_Title_-_264_(Digital)_(5C7BC4F9)")]
        [TestCase("[Rillant]_Series_Title_-_033_[Digital]")]
        [TestCase("Series Title v01-10 (Digital) (LuCaZ)")]
        [TestCase("Series Title v21-22 (Digital) (Rillant)")]
        [TestCase("Series Title v01-43 (Digital) (danke-Empire, Rillant) (f)")]
        [TestCase("Series Title v01-08 (Digital) (danke-repack+LuCaZ)")]
        [TestCase("Series Title v01 (Digital) (danke-repack)")]
        [TestCase("Series Title 105 (digital) (Minutemen-GroupName) (cbr)")]
        [TestCase("Series Title 106 2013 digital Minutemen-GroupName (cbr)")]
        [TestCase("Series Title 001 (digital) (Minutemen-Other Name)")]
        [TestCase("Series Title 001 (c2c) (digital) (Name-Empire)")]
        [TestCase("Series Title 037 (2013) (Publisher Name) (DCP Digital)")]
        [TestCase("Series Title 015 (2012) (DCP Digital).cbr")]
        [TestCase("Series Title 001 (2018) (Name 2018 PX Other Exclusive Variant) (Digital) (Name-Empire).cbz")]
        public void should_infer_digital_mq_without_claiming_a_resolution(string title)
        {
            var result = QualityParser.ParseQuality(title);
            result.Quality.Should().Be(Quality.DigitalMQ);
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Unknown);
        }

        [Test]
        public void should_read_resolution_after_digital_source_word()
        {
            var result = QualityParser.ParseQuality("Series Title (01-04) (Name) (2017) [Digital-2100] [Manga FR] (TONER-NaMe+)");
            result.Quality.Should().Be(Quality.DigitalHQ);
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Name);
        }

        [TestCase("Series Title Magazine 012 (2014) (n4me Empire).cbr")]
        public void should_fall_back_to_extension_for_space_separated_credit_without_source(string title)
        {
            var result = QualityParser.ParseQuality(title);
            result.Quality.Should().Be(Quality.ScanLQ);
            result.SourceDetectionSource.Should().Be(QualityDetectionSource.Extension);
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Unknown);
        }

        [TestCase("2019-11-01_Empire.pdf")]
        [TestCase("2019-11-01_DCP.pdf")]
        [TestCase("series-title-empire-pdf.pdf")]
        public void should_use_pdf_fallback_for_group_names_in_titles(string title)
        {
            var result = QualityParser.ParseQuality(title);
            result.Quality.Should().Be(Quality.WebRipLQ);
            result.SourceDetectionSource.Should().Be(QualityDetectionSource.Extension);
        }

        [TestCase("Series Title 973 (2017) (Webrip) (The Name-DCP) cbr")]
        [TestCase("Series Title (2025) (DCP Webrips).cbr")]
        public void should_keep_webrip_source_with_known_group(string title)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, false);
        }

        [TestCase("Series Title 003 (hybrid) (ABC-Empire)")]
        [TestCase("Series.Title.Vol.111.2026.HYBRiD.MANGA.eBook-PNLS")]
        [TestCase("VIZ.Media.Series.Title.Vol.01.2021.MANGA.eBook-PNLS")]
        [TestCase("Series.Title.Vol.15.2017.HYBRiD.COMiC.eBook-PRiNTER")]
        public void should_keep_hybrid_source_with_known_group(string title)
        {
            ParseAndVerifyQuality(title, Quality.HybridMQ, false);
        }

        [TestCase("Series Title 015 (c2c) (theName-Novus) (cbr)")]
        [TestCase("Series Title 015 2013 c2c theName-Novus (cbr)")]
        [TestCase("Series Title 1 of 4(1995)(AB-DCP)(C2C) (cbr)")]
        [TestCase("Marvel Series Title 026 (c2c) (AB-DCP)")]
        [TestCase("Series Title #509 (Minutemen-A.B.)")]
        [TestCase("09 Series 512 2012 2 covers Minutemen-A.B.cbr")]
        [TestCase("11 Series 514 2012 Minutemen-AName .cbr")]
        [TestCase("07 Series 510 2012 2 covers Minutemen-A.B. .cbr")]
        [TestCase("Series_Title___Chapter_Special_01__2012___Minutemen_Name")]
        [TestCase("Series_-_Title_01__2010___Minutemen-A.B.Name_.cbr")]
        [TestCase("Series Title - Name Other _2008_ _Minutemen-The Name Group_.cbr")]
        [TestCase("Series Title 12 (2003) (c2c) (GroupName and OtherName)-DCP.cbz")]
        [TestCase("Series Title 065 (1980) (c2c) (DCP).cbr")]
        [TestCase("Series V4 008 (2003) (c2ce-dcp).cbr")]
        [TestCase("Series.Vol.1.No.69.Nov.2005.Comic.eBook-iNTENSiTY.1")]
        [TestCase("Series.Vol.1.No.69.Nov.2005.Comic.eBook-iNTENSiTY.2")]
        [TestCase("Series.Title.Vol.1.No.2.Sep.2005.Comic.eBook-iNTENSiTY.webp.cbz")]
        [TestCase("Series.Title.Vol.1.No.13.Sep.2005.Comic.eBook-iNTENSiTY.pdf.webp.cbz")]
        [TestCase("Series.Title.Vol.1.No.2.Sep.2005.Comic.eBook-iNTENSiTY (1).pdf")]
        [TestCase("Series.Title.Vol.1.No.1.Jul.2005.Comic.eBook-iNTENSiTY.1.pdf")]
        [TestCase("Series.Vol.1.No.1.Aug.2012.SCAN.Comic.eBook.iNTENSiTY.pdf")]
        [TestCase("Series Title Vol 1 No 1 Feb 2011 Comic eBook iNTENSiTY(site.info)")]
        [TestCase("Series Title 006 (1975) (c2c) (Name2a8-DCP & Other).cbr")]
        [TestCase("Series Title v2 009 (1995) (c2c) (name-dcp & other).cbr")]
        [TestCase("Series Title 013 (c2c) (2016) (Empire-Name).cbr")]
        [TestCase("Series Title 001 (c2c) (2013) (Empire_Name)")]
        [TestCase("Series Title 01 (2010) (Minutemen - GroupName).cbr")]
        [TestCase("Series Title - Book 01 (2009) (Hardcover) (Minutemen-Name &a")]
        [TestCase("Series Title 275 (1985) (1200px) (Name-DCP) [CV25260].cbr")]
        [TestCase("Series Title 028 (July 1986) c2c {Name-DCP}.cbr")]
        [TestCase("Series Title 662 - Minutemen-ABs")]
        [TestCase("Series Title 661 Minutemen-ABs")]
        [TestCase("Series Title 001 (1997) (3 Covers) (noads) (Name & Other-DCP).cbz")]
        [TestCase("Series Title 01 (2007) (no ads) (Name-DCP).cbr")]
        [TestCase("Series 01 (of 06) (2011) (2 covers - noads) (Name-DCP).cbr")]
        [TestCase("Series_006__2009___noads___Name-DCP_.cbr")]
        [TestCase("Series Title (2013) (c2c) (Somename Empire)")]
        [TestCase("Series Title 128 (2007) c2c (Name-Group DCP).cbr")]
        [TestCase("Series Title 851 (2009) (both covers) (Name of DCP & Minutemen).cbr")]
        public void should_infer_scan_mq_from_release_group(string title)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, false);
        }

        [TestCase("Series Title 2012 (900-1200px) (compiled by Name-Novus).cbz")]
        public void should_infer_scan_mq_from_group_without_treating_a_pixel_range_as_width(string title)
        {
            var result = QualityParser.ParseQuality(title);
            result.Quality.Should().Be(Quality.ScanMQ);
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Unknown);
        }

        [TestCase("Series Title 289-290 (2003) (908px) [CV128964].cbr")]
        [TestCase("Series Title 509 36p ctc")]
        public void should_infer_scan_lq_without_known_group(string title)
        {
            ParseAndVerifyQuality(title, Quality.ScanLQ, false);
        }

        [TestCase("Series 034 (Publisher.Name.1949) (no.ads) (name).cbr")]
        [TestCase("Series 68 (of 89) (1994) (Publisher Name) (no-ads).cbz")]
        [TestCase("Series 68 (of 89) (1994) (Publisher Name) (no_ads).cbz")]
        public void should_infer_scan_from_no_ads_marker_without_known_group(string title)
        {
            var result = QualityParser.ParseQuality(title);
            result.Quality.Should().Be(Quality.ScanLQ);
            result.SourceDetectionSource.Should().Be(QualityDetectionSource.Name);
        }

        [TestCase("Series Title 001A (1997) (Cover Only) (1280px) (GroupName) [CV197056].cbr")]
        [TestCase("Series Title 002 (1982) (1300px) (Name-DCP) [CV979769].cbr")]
        [TestCase("Series Title - 07 (Name-Group)[1600px] (cbz)")]
        [TestCase("Series Title 100 (c2c) (2048px) (Minutemen).cbz")]
        [TestCase("Series Title 100 (c2c) (1440px)")]
        [TestCase("Series Title 001 (c2c-1920px)")]
        [TestCase("Series Title 105 (1440 and 2048pxHD) (c2c) (Minutemen-Name)")]
        [TestCase("Series.Title.114.(2013).(c2c).(2048px).(Minutemen-Name).part2")]
        [TestCase("Series Title 01 (c2c) (2 Covers) (NAME-Novus-HD)")]
        [TestCase("Series Title 12 (2012) (1440 px) (Two Covers) (Name-ABC-DCP).cbr")]
        [TestCase("Series Title v2 01 (2013) (3 Covers) (Novus-HD).cbr")]
        public void should_parse_high_resolution_scan(string title)
        {
            var result = QualityParser.ParseQuality(title);
            result.Quality.Should().Be(Quality.ScanHQ);
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Name);
        }

        [TestCase("[Series Title][电子版][2400px][6.04G][cbz][site.Com]")]
        public void should_keep_digital_edition_source_with_pixel_width(string title)
        {
            ParseAndVerifyQuality(title, Quality.DigitalUHQ, false);
        }

        [TestCase("Series Title 001 (Digital) (1280px) (Name-Empire)")]
        [TestCase("Series Title 003 (2026) (digital) (1920px) (Name-Empire)")]
        [TestCase("Series Title 001 (digital-Novus-HD)")]
        public void should_parse_digital_hq_with_known_group(string title)
        {
            ParseAndVerifyQuality(title, Quality.DigitalHQ, false);
        }

        [TestCase("Series Title v90 (Digital) (cbz)")]
        [TestCase("Series Title v40 (Digital) (name).cbz")]
        [TestCase("Series Title - Minutemen 001 (2012) (Digital)")]
        [TestCase("[Artist Name (Circle Empire)] Title (Other Title) [English] [Scanlator] [Digital]")]
        public void should_keep_digital_lq_without_known_group(string title)
        {
            ParseAndVerifyQuality(title, Quality.DigitalLQ, false);
        }

        [TestCase("Series Title: Minutemen")]
        [TestCase("Series Title - Minutemen")]
        [TestCase("Series-Title--Minutemen-02-(2012)")]
        [TestCase("Series-Empire-001-(2017)")]
        [TestCase("Series Title (Series Empire #0-10)")]
        [TestCase("Series Title Collection (Series: Other Empire #1-6)")]
        [TestCase("Series Title 2017 (Other Empire)")]
        public void should_ignore_group_names_in_titles_and_contents(string title)
        {
            ParseAndVerifyQuality(title, Quality.Unknown, false);
        }
    }
}
