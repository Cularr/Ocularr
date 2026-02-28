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
        [TestCase("My.Series.2014.ScanHD-ME", "My Series", 2014)]
        [TestCase("Series.Volume3.VOSTFR.ScanSD-NOTAG", "Series", 3)]
        [TestCase("Series.Volume.1.VFQ.ScanSD-ACC-ROLLED", "Series", 1)]
        [TestCase("Series Title - Volume 1 (1970) Scan", "Series Title", 1)]
        [TestCase("SeriesTitle.V03.ScanSD.Digital-RTN", "SeriesTitle", 3)]
        [TestCase("Series.Title.V01.ScanSD.Retail-HiSD", "Series Title", 1)]
        [TestCase("Series.Volume.3.ScanSD-NOTAG", "Series", 3)]
        [TestCase("Series.Volume.3.ScanSD-NOTAG", "Series", 3)]
        [TestCase("Series No More V01 2023 ScanFHD Digital-ZR-", "Series No More", 1)]
        [TestCase("Series Title / Ch01-8 of 8 [2024, Digital ScanFHD] + Original + RUS", "Series Title", 1)]
        [TestCase("Series Title / Ch01-16 of 16 [2022, Digital] RUS", "Series Title", 2)]
        [TestCase("[hchcsen] Mobile Series 00 V01 [Retail ScanFHD] (Kidou Senshi Gundam 00 Volume 1)", "Mobile Series 00", 1)]
        [TestCase("[HorribleRips] Mobile Series 00 Volume 1 [ScanFHD]", "Mobile Series 00", 1)]
        [TestCase("[Zoombie] Series 100: Bucket List V01 [Digital][CBZ][ScanFHD]", "Series 100: Bucket List", 1)]
        [TestCase("[GROUP] Series: Title (2023) (Volume 1) [Retail] [ScanFHD] (serie) (Batch)", "Series: Title (2023)", 1)]
        [TestCase("[GROUP] Series: Title (2023) (Volume 1) [Retail] [ScanFHD] (serie) (Batch)", "Series: Title (2023)", 1)]
        [TestCase("Seriesless (2016/V01/Digital/ScanFHD)", "Seriesless (2016)", 1)]
        [TestCase("Series (1994) - Volume 10", "Series (1994)", 10)]
        [TestCase("Series V01 ScanFHD Digital", "Series", 1)]
        [TestCase("Series V01 ScanUHD Digital", "Series", 1)]
        [TestCase("[Judas] Series E (Series J) (Volume 04) [Retail ScanFHD] (Batch)", "Series E (Series J)", 4)]
        [TestCase("1234 [Volume 3] [Digital] [ScanFHD]", "1234", 3)]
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
        [TestCase("The.Series.V07.Vol.1.ScanFHD.Digital-NTb", "The Series", 7, 1)]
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
