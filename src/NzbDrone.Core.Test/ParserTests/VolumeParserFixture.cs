using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class VolumeParserFixture : CoreTest
    {
        [TestCase("30.Series.Volume.04.ScanSD-DIMENSION", "30 Series", 4)]
        [TestCase("Sonarr.and.Series.V02.ScanHD-DIMENSION", "Sonarr and Series", 2)]
        [TestCase("The.Series.US.V03.720p-DIMENSION", "The Series US", 3)]
        [TestCase(@"Series.of.Sonarr.V03.ScanHD.Retail-CLUE\REWARD", "Series of Sonarr", 3)]
        [TestCase("Series Time V02 ScanHD Scan-CRON", "Series Time", 2)]
        [TestCase("Series.2021.V04.iNTERNAL.RetailSD-VCDVaULT", "Series 2021", 4)]
        [TestCase("Series Five 0 V01 ScanHD Digital", "Series Five 0", 1)]
        [TestCase("30 Series V03 720p Digital", "30 Series", 3)]
        [TestCase("The Series Volume 4 ScanSD Digital", "The Series", 4)]
        [TestCase("Series Volume 1 ScanHD Digital", "Series", 1)]
        [TestCase("The Series Volume4 ScanSD Digital", "The Series", 4)]
        [TestCase("Series V 01 ScanHD Digital", "Series", 1)]
        [TestCase("Series Confidential   Volume 3", "Series Confidential", 3)]
        [TestCase("Series.V01.ScanHD.Digital-NTb", "Series", 1)]
        [TestCase("Series.Makes.It.Right.V02.ScanHD-NOGRP", "Series Makes It Right", 2)]
        [TestCase("Series.Volume3.VOSTFR.ScanSD-NOTAG", "Series", 3)]
        [TestCase("Series.Volume.1.VFQ.ScanSD-ACC-ROLLED", "Series", 1)]
        [TestCase("Series Title - Volume 1 (1970) Scan", "Series Title", 1)]
        [TestCase("SeriesTitle.V03.ScanSD.Digital-RTN", "SeriesTitle", 3)]
        [TestCase("Series.Title.V01.ScanSD.Retail-HiSD", "Series Title", 1)]
        [TestCase("Series.Volume.3.ScanSD-NOTAG", "Series", 3)]
        [TestCase("Series.Volume.3.ScanSD-NOTAG", "Series", 3)]
        [TestCase("Series No More V01 2023 ScanFHD Digital-ZR-", "Series No More", 1)]
        [TestCase("[hchcsen] Mobile Series 00 V01 [Retail ScanFHD] (Kidou Senshi Gundam 00 Volume 1)", "Mobile Series 00", 1)]
        [TestCase("[HorribleRips] Mobile Series 00 Volume 1 [ScanFHD]", "Mobile Series 00", 1)]
        [TestCase("[Zoombie] Series 100: Bucket List V01 [Digital][CBZ][ScanFHD]", "Series 100: Bucket List", 1)]
        [TestCase("[GROUP] Series: Title (2023) (Volume 1) [Retail] [ScanFHD] (serie) (Batch)", "Series: Title (2023)", 1)]
        [TestCase("[GROUP] Series: Title (2023) (Volume 1) [Retail] [ScanFHD] (serie) (Batch)", "Series: Title (2023)", 1)]
        [TestCase("Seriesless (2016/V01/Digital/ScanFHD)", "Seriesless", 1)]
        [TestCase("Series (1994) - Volume 10", "Series (1994)", 10)]
        [TestCase("Series V01 ScanFHD Digital", "Series", 1)]
        [TestCase("Series V01 ScanUHD Digital", "Series", 1)]
        [TestCase("[Judas] Series E (Series J) (Volume 04) [Retail ScanFHD] (Batch)", "Series E (Series J)", 4)]
        [TestCase("1234 [Volume 3] [Digital] [ScanFHD]", "1234", 3)]

        // Japanese native volume markers (巻 = volume, 第XX巻 = volume XX)
        [TestCase("ワンピース 第108巻", "ワンピース", 108)]
        [TestCase("進撃の巨人 34巻", "進撃の巨人", 34)]
        [TestCase("[RAW] 呪術廻戦 第29巻", "呪術廻戦", 29)]

        // Korean native volume markers (권 = volume)
        [TestCase("원피스 108권", "원피스", 108)]
        [TestCase("나 혼자만 레벨업 14권", "나 혼자만 레벨업", 14)]
        [TestCase("신의 탑 3권", "신의 탑", 3)]

        // Chinese native volume markers (卷 = volume, 册 = volume)
        [TestCase("海贼王 第108卷", "海贼王", 108)]
        [TestCase("进击的巨人 卷34", "进击的巨人", 34)]
        [TestCase("火影忍者 第72册", "火影忍者", 72)]

        // Thai native volume markers (เล่ม = volume)
        [TestCase("วันพีซ เล่ม 108", "วันพีซ", 108)]
        [TestCase("นารูโตะ เล่มที่ 72", "นารูโตะ", 72)]

        // Russian native volume markers (Том = volume)
        [TestCase("Ван Пис Том 108", "Ван Пис", 108)]
        [TestCase("Наруто Тома 72", "Наруто", 72)]
        public void should_parse_full_volume_release(string postTitle, string title, int volume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumber.Should().Be(volume);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeTrue();
        }

        [TestCase("Acropolis Series V05 EXTRAS RetailSD-RUNNER", "Acropolis Series", 5)]
        [TestCase("Punky Series V01 EXTRAS RetailSD-RUNNER", "Punky Series", 1)]
        [TestCase("Instant Series V03 EXTRAS RetailSD-OSiTV", "Instant Series", 3)]
        [TestCase("The.Series.V03.Extras.01.Deleted.Pages.ScanHD", "The Series", 3)]
        [TestCase("The.Series.V03.Extras.02.ScanHD", "The Series", 3)]
        public void should_parse_volume_extras(string postTitle, string title, int volume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumber.Should().Be(volume);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeTrue();
            result.IsVolumeExtra.Should().BeTrue();
        }

        [TestCase("Series.to.Me.V03.SUBPACK.RetailSD-REWARD", "Series to Me", 3)]
        [TestCase("The.Series.V02.SUBPACK.RetailSD-REWARD", "The Series", 2)]
        [TestCase("Series.V11.SUBPACK.RetailSD-REWARD", "Series", 11)]
        public void should_parse_volume_subpack(string postTitle, string title, int volume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumber.Should().Be(volume);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeTrue();
            result.IsVolumeExtra.Should().BeTrue();
        }

        [TestCase("The.Series.2016.V02.Part.1.ScanFHD.Digital-NTb", "The Series 2016", 2, 1)]
        [TestCase("The.Series.V07.Part.1.ScanFHD.Digital-NTb", "The Series", 7, 1)]
        [TestCase("The.Series.V06.P1.ScanFHD.Retail", "The Series", 6, 1)]
        public void should_parse_partial_volume_release(string postTitle, string title, int volume, int volumePart)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumber.Should().Be(volume);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
            result.IsPartialVolume.Should().BeTrue();
            result.VolumePart.Should().Be(volumePart);
        }

        [TestCase("The Series V01-05 Retail-REWARD-No Rars", "The Series", new[] { 1, 2, 3, 4, 5 })]
        [TestCase("Series.Title.V01-V09.ScanFHD.Digital-NTb", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 })]
        [TestCase("Series Title V01 - V07 Retail ScanFHD REPACK -SacReD", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Series Title Volume 01-07 Retail ScanFHD REPACK -SacReD", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Series Title Volume 01 - Volume 07 Retail ScanFHD REPACK -SacReD", "Series Title", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        [TestCase("Series Title Complete Series V01 V04 (ScanFHD Retail)", "Series Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Series Title V01 V04 (ScanFHD Retail)", "Series Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Series Title V01 04 (ScanFHD Retail)", "Series Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Series Title V01 V02 V03 V04", "Series Title", new[] { 1, 2, 3, 4 })]
        [TestCase("Series Title V01 V03 V04", "Series Title", new[] { 1, 3, 4 })]
        [TestCase("Series Title V01 V04", "Series Title", new[] { 1, 2, 3, 4 })]

        // Japanese native multi-volume markers (第XX-YY巻 = volume XX-YY)
        [TestCase("ワンピース 第1-10巻", "ワンピース", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })]
        [TestCase("進撃の巨人 第1~34巻", "進撃の巨人", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34 })]
        public void should_parse_multi_volume_release(string postTitle, string title, int[] expectedVolumes)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeTrue();
            result.IsPartialVolume.Should().BeFalse();
            result.IsMultiVolume.Should().BeTrue();
            result.VolumeNumbers.Should().Equal(expectedVolumes);
        }

        [TestCase("30.Series.Volume.04.ScanSD-DIMENSION", 4)]
        [TestCase("Sonarr.and.Series.V02.ScanHD-DIMENSION", 2)]
        public void should_not_be_multi_volume_for_a_single_volume_release(string postTitle, int volume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.IsMultiVolume.Should().BeFalse();
            result.VolumeNumbers.Should().Equal(volume);
        }

        [Test]
        public void should_not_parse_volume_folders()
        {
            var result = Parser.Parser.ParseTitle("Volume 3");
            result.Should().BeNull();
        }
    }
}
