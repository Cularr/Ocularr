using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public partial class QualityParserFixture : CoreTest
    {
        public static object[] SelfQualityParserCases =
        {
            new object[] { Quality.CamELQ },
            new object[] { Quality.CamLQ },
            new object[] { Quality.CamMQ },
            new object[] { Quality.WebRipELQ },
            new object[] { Quality.WebRipLQ },
            new object[] { Quality.WebRipMQ },
            new object[] { Quality.WebRipHQ },
            new object[] { Quality.ScanELQ },
            new object[] { Quality.ScanLQ },
            new object[] { Quality.ScanMQ },
            new object[] { Quality.ScanHQ },
            new object[] { Quality.ScanUHQ },
            new object[] { Quality.RetailLQ },
            new object[] { Quality.RetailMQ },
            new object[] { Quality.RetailHQ },
            new object[] { Quality.RetailUHQ },
            new object[] { Quality.HybridLQ },
            new object[] { Quality.HybridMQ },
            new object[] { Quality.HybridHQ },
            new object[] { Quality.HybridUHQ },
            new object[] { Quality.DigitalLQ },
            new object[] { Quality.DigitalMQ },
            new object[] { Quality.DigitalHQ },
            new object[] { Quality.DigitalUHQ },
            new object[] { Quality.DigitalVector },
            new object[] { Quality.Master },
            new object[] { Quality.MasterVector },
        };

        public static object[] OtherSourceQualityParserCases =
        {
            new object[] { "Scan ELQ", Quality.ScanELQ },
            new object[] { "Scan LQ", Quality.ScanLQ },
            new object[] { "Scan MQ", Quality.ScanMQ },
            new object[] { "Scan HQ", Quality.ScanHQ },
            new object[] { "Scan UHQ", Quality.ScanUHQ },
            new object[] { "Retail LQ", Quality.RetailLQ },
            new object[] { "Retail SD", Quality.RetailLQ },
            new object[] { "Retail MQ", Quality.RetailMQ },
            new object[] { "Retail HQ", Quality.RetailHQ },
            new object[] { "Retail UHQ", Quality.RetailUHQ },
            new object[] { "Hybrid LQ", Quality.HybridLQ },
            new object[] { "Hybrid MQ", Quality.HybridMQ },
            new object[] { "Hybrid HQ", Quality.HybridHQ },
            new object[] { "Hybrid UHQ", Quality.HybridUHQ },
            new object[] { "Digital LQ", Quality.DigitalLQ },
            new object[] { "Digital MQ", Quality.DigitalMQ },
            new object[] { "Digital HQ", Quality.DigitalHQ },
            new object[] { "Digital UHQ", Quality.DigitalUHQ },
            new object[] { "Digital Vector", Quality.DigitalVector },
            new object[] { "WebRip ELQ", Quality.WebRipELQ },
            new object[] { "WebRip LQ", Quality.WebRipLQ },
            new object[] { "WebRip MQ", Quality.WebRipMQ },
            new object[] { "WebRip HQ", Quality.WebRipHQ },
            new object[] { "Master", Quality.Master },
            new object[] { "Master Vector", Quality.MasterVector },
        };

        [TestCase("[nao] Series Title Ch.023 (Scan CAM)", false)]
        [TestCase("Series.Title.Ch.001.Scan.CAM-CtrlSD", false)]
        [TestCase("[iNTENSiTY] Series Title - Ch.059.1 (CAM Scan)[ADE35E38]", false)]
        [TestCase("Series.Title.Ch.013.Camera.Scan-TLA", false)]
        [TestCase("[HorribleSubs] Series Title! Vol.01 [Scan][CAM]", false)]
        [TestCase("Series.Title.Ch.264.Cam.Scan-DIMENSION", false)]
        [TestCase("[Aquila] Series Title's Chapter Title Ch.100 [CAM Scan]", false)]
        [TestCase("Series.Title.Ch.004.Scan.Cam.480i-LQ", false)]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [CAM]", false)]
        public void should_parse_cam_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.CamELQ, proper);
        }

        [TestCase("[BitBook] Series Title - Ch.001 (Scan SD)", false)]
        [TestCase("[nao] Series Title Ch.023 (Scan LQ)", false)]
        [TestCase("[iNTENSiTY] Series Title - Ch.059.1 (SD Scan)[ADE35E38]", false)]
        [TestCase("[Rillant] Series Title - Ch.264 (540p Scan)", false)]
        [TestCase("[Aquila] Series Title's Chapter Title Ch.100 [LQ Scan]", false)]
        [TestCase("Series.Title.Ch.001.Scan.SD-CtrlSD", false)]
        [TestCase("Series Title Ch.148 PROPER Scan SD Aquila", true)]
        [TestCase("Series.Title.Ch.243.Scan.SD-TLA", false)]
        [TestCase("Series.Title.Ch.243.Scan.SD.REPACK-TLA", true)]
        [TestCase("Series.Title.Ch.147.Scan.SD-LOL", false)]
        [TestCase("Series.Title.Ch.271.Scan.SD", false)]
        [TestCase("Series.Title.Ch.228.Scan.SD-WiDE", false)]
        [TestCase("Series.Title.Ch.010.Scan.SD-danke-Empire", false)]
        [TestCase("Comics.FR.-.AP.Series.Title.07.Scan.SD-FoX-momorfle", false)]
        [TestCase("[iNTENSiTY] Series Title - 032 [Scan SD]", false)]
        [TestCase("[CR] Series Title - 004 [Scan SD][48CE2D0F]", false)]
        [TestCase("[SubsPlease] Series Title (Scan SD) [AB649D32].cbz", false)]
        [TestCase("[Erai-raws] Series Title [Scan LQ][Multiple Subtitle].cbz", false)]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Digital] [Scan]", false)]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Scan] [Digital]", false)]
        [TestCase("Series Title - Ch. 1100 [WebRip] [EN] [Scan]", false)]
        public void should_parse_scan_lq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanLQ, proper);
        }

        [TestCase("[iNTENSiTY] Series Title - Ch.100 (Scan HD) [859EEAFA]", false)]
        [TestCase("[nao] Series Title - Ch.239 (HD Scan)", false)]
        [TestCase("[BitBook] Series Title - Ch.291 (Scan HD)", false)]
        [TestCase("Series Title v07 Ch.059.1 (HD SCANlation)", false)]
        [TestCase("[The K-Team] Series Title - Ch.147 (Scan HD)", false)]
        [TestCase("[iNTENSiTY] Series Title - Ch.224 (Scan HD) [27AAA0A0]", false)]
        [TestCase("[iNTENSiTY] Series Title - Ch.243 (Scan HD) REPACK", true)]
        [TestCase("Series Title - Ch.001 - Title [Scan-HD]", false)]
        [TestCase("Series.Title.Ch.264.Scan.HD-DIMENSION", false)]
        [TestCase("Series.Title.Ch.243.Scan.HD", false)]
        [TestCase("Series.Title.Ch.006.Scan.HD-Rillant", false)]
        [TestCase("[Kaos].Series.Title.X.21.Scan.HD.[76EA1C53].cbz", false)]
        [TestCase("Series Title Ch.147 Scan HD", false)]
        [TestCase("[iNTENSiTY] Series Title - 10 [Scan HD][10B23BD8]", false)]
        public void should_parse_scan_mq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[iNTENSiTY] Series Title - Ch.307 (Scan FHD)", false)]
        [TestCase("[BitBook] Series Title - Ch.228 (FHD Scan)", false)]
        [TestCase("[mhastream.com] Series Title - Ch.271 FHD Scan", false)]
        [TestCase("[iNTENSiTY] Series Title - Ch.093 PROPER (FHD Scan)", true)]
        [TestCase("Series Title Ch.001 (Scan FHD)", false)]
        [TestCase("[iNTENSiTY] Series Title Ch.258 (Scan FHD)", false)]
        [TestCase("Series.Title.Ch.148.Scan.FHD-QCF", false)]
        [TestCase("Series.Title.Ch.148.Scan.FHD.proper-QCF", true)]
        [TestCase("Series Title - Ch.001 - Title [Scan-FHD]", false)]
        [TestCase("Series.Title.Ch.148.FHD.Scan.cbz", false)]
        [TestCase("[Miaou] Series Title 02 FHD Scan", false)]
        [TestCase("Series.Title.Ch.011.Scan.FHD-TrollHD", false)]
        [TestCase("Series.Title.Ch.011.Scan.FHD-NTb", false)]
        [TestCase("Series.Title.Ch.009.UPSCALE.Scan.FHD-zebra", false)]
        public void should_parse_scan_hq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanHQ, proper);
        }

        [TestCase("[iNTENSiTY] Series Title - Ch.149 (4K UHD Scan)", false)]
        [TestCase("[BitBook] Series Title Ch.001 (Scan UHD 2160p)", false)]
        [TestCase("[iNTENSiTY] Series Title - 059.1 (Scan 4k)[76EA1C53]", false)]
        [TestCase("Series Title - Ch.001 - Title [4k Scan]", false)]
        [TestCase("Series Title - Ch.001 - Title [4K UHD Scan]", false)]
        [TestCase("Series Title - Ch.001 - Title [Scan UHD 2160p]", false)]
        [TestCase("[GM-Team][Series Title][2022][19][4K]", false)]
        [TestCase("(画集・設定資料集) [Leaf-Star] Series Title material XIII [Scan UHD]", false)]
        public void should_parse_scan_uhq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanUHQ, proper);
        }

        [TestCase("[LuCaZ] Series Title - Ch.142 (Retail SD)", false)]
        [TestCase("[FroZen] Series Title - 291 [Retail SD][7F6170E6]", false)]
        [TestCase("Series.Title.Ch.013.Retail.SD-CtrlSD", false)]
        [TestCase("Series.Title.Ch.006.Retail.SD-WiDE", false)]
        [TestCase("Series.Title.Ch.006.Retail.SD.cbz-WiDE", false)]
        [TestCase("[AniDL] Series Title - 26 [Retail LQ]", false)]
        [TestCase("[HorribleSubs] Series Title! Vol.01 [Retail SD]", false)]
        [TestCase("Series.Title.Ch.011.Retail.SD-4SF", false)]
        public void should_parse_retail_lq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailLQ, proper);
        }

        [TestCase("Publisher.Name.-.Series.Title.Vol.13.2026.Retail.Comic.eBook-BitBook", false)]
        [TestCase("Publisher.Name.-.Series.Title.Vol.14.2025.Retail.Comic.eBook-BitBook", false)]
        [TestCase("Publisher.Name.-.Series.Title.Vol.08.2018.Retail.Comic.eBook-BitBook", false)]
        [TestCase("Publisher.Name.-.Series.Title.Book.One.Title.2021.Retail.Comic.eBook-BitBook", false)]
        [TestCase("[danke-Empire] Series Title - Ch.231 (Retail HD)", false)]
        [TestCase("[BitBook] Series Title v17 Ch.142 (Retail HD)", false)]
        [TestCase("[danke-Empire] Series Title v17 Ch.148 Retail HD-aAF", false)]
        [TestCase("Series.Title.Ch.023.RetailHD-Kaos", false)]
        [TestCase("Series.Title.Ch.008.Retail.HD.German.DL-danke-Empire", false)]
        [TestCase("[HorribleSubs] Series Title! Vol.01 [Retail HD]", false)]
        [TestCase("Series.Title.Ch.013.960p.Retail-squalor", false)]
        [TestCase("Series.Title.Ch.005.Retail.HD.German.DL-4SF", false)]
        [TestCase("Yen.Press.-.Series.Title.Vol.03.Series.2026.Retail.HD.Comic.eBook-BitBook", false)]
        [TestCase("[danke-Empire] Series Title - Ch.228 (1080p Retail) PROPER", true)]
        [TestCase("[LuCaZ] Series Title - 001 (Retail 1080p)", false)]
        [TestCase("Series Title Ch.003 1080p Retail DL", false)]
        [TestCase("Series.Title.Ch.001.1080p.Retail.DL-SURFER", false)]
        [TestCase("Series.Title.Ch.022.1080p.Retail.DL-EbP.cbz", false)]
        [TestCase("Series.Title.Vol.04.1080p.Retail-P2PACK", false)]
        [TestCase("Series.Title.Ch.008.1080p.Retail.proper", true)]
        [TestCase("This is a Series Easter Egg Ch.003 1080p Retail DL REPACK", true)]
        [TestCase("Series.Title.Ch.009.1080p.Retail.DL-ECI", false)]
        [TestCase("Series.Title.Vol.01.1080p.Retail.DL-BitBook", false)]
        [TestCase("Series Title Ch.008 1080p Retail-EXCLUSIVE", false)]
        [TestCase("Series Title Ch.008 No One PROPER 1080p Retail-EXCLUSIVE", true)]
        [TestCase("Series.Title.Ch.021.1080p.Retail-NTb", false)]
        [TestCase("[LostYears] Series Title - 01-17 (Retail 1080p)", false)]
        [TestCase("Series.Title.Ch.003.1080p.Retail-NTb", false)]
        public void should_parse_retail_mq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailMQ, proper);
        }

        [TestCase("[danke-Empire] Series Title - Ch.243 (Retail FHD)", false)]
        [TestCase("[danke-Empire] Series Title v20 Ch.180 (Retail FHD)", false)]
        [TestCase("[danke-Empire] Series Title - 069.2 (Retail FHD)", false)]
        [TestCase("[danke-Empire] Series Title Ch.110 (FHD Retail)", false)]
        [TestCase("Series.Title.Ch.006.Retail.FHD-Rillant", false)]
        [TestCase("Series Title Volume 2 [Retail FullHD] [Netaro]", false)]
        [TestCase("Series Title Volume 2 (Retail FHD) [Netaro]", false)]
        [TestCase("Series.Title.Ch.004.Retail.FHD.DL-GROUP", false)]
        [TestCase("Series.Title.Ch.011.Retail.FHD", false)]
        [TestCase("[danke-Empire] Series Title - Ch.228 (Retail HQ)", false)]
        public void should_parse_retail_hq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailHQ, proper);
        }

        [TestCase("[danke-Empire] Series Title Ch.291 (Retail UHD)", false)]
        [TestCase("[danke-Empire] Series Title - Ch.264 (Retail 2160p)", false)]
        [TestCase("[LuCaZ] Series Title - Ch.243 (Retail 4K)", false)]
        [TestCase("Series.Title.2016.Ch.014.2160p.Retail-Rillant", false)]
        [TestCase("Series.Title.2016.Ch.014.2160p.Retail-1r0n", false)]
        [TestCase("Series.Title.2016.Ch.014.2160p.Retail.PROPER-danke-Empire", true)]
        [TestCase("House.of.Series.Ch.013.4K.UHD.Retail.DL", false)]
        [TestCase("House.of.Series.Ch.013.UHD.4K.Retail.DL", false)]
        [TestCase("[HorribleSubs] Series Title! Vol.01 [Retail][2160p]", false)]
        [TestCase("Series Title Vol.02 2013 Retail 4k-Aquila", false)]
        [TestCase("Series.Title.Ch.002.2160p.Retail", false)]
        [TestCase("Series.Title.Ch.004.2160p.Retail-GROUP", false)]
        [TestCase("Series.Vol.01.MULTi.2160p.Retail-FRESH", false)]
        public void should_parse_retail_uhq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailUHQ, proper);
        }

        [TestCase("Series Title Ch.271 (Hybrid SD)", false)]
        [TestCase("[Aquila] Series Title - Ch.307 (Hybrid SD Restored)[0BB96AD8]", false)]
        [TestCase("MANGA.Ch.001-006.DUAL.Hybrid.REPACK-danke-Empire", true)]
        [TestCase("Series.Title.Ch.005.576p.Hybrid-HiSD", false)]
        [TestCase("MANGA.Ch.001-006.DUAL.Hybrid.Repack-danke-Empire", true)]
        public void should_parse_hybrid_lq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridLQ, proper);
        }

        [TestCase("Publisher.Name.-.Series.Title.One.Shot.2025.Hybrid.Comic.eBook-BitBook", false)]
        [TestCase("Publisher.Name.-.Series.Title.Special.One.Shot.No.01.2025.Hybrid.Comic.eBook-BitBook", false)]
        [TestCase("Publisher.Name.-.Series.Title.Collection.2022.Hybrid.Comic.eBook-BitBook", false)]
        [TestCase("Publisher.Name-Series.Title.Vol.07.2023.Hybrid.Comic.eBook-BitBook", false)]
        [TestCase("Publisher.Name-Series.Title.Vol.02.Volume.Title.2022.Hybrid.Comic.eBook-BitBook", false)]
        [TestCase("The.Series.Title.and.The.Other.Series.T05.2025.FRENCH.HYBRiD.COMiC.eBook-TONER", false)]
        [TestCase("[Aquila] Series Title Ch.148 (Hybrid HD)[043EA407]", false)]
        [TestCase("[Aquila] Series Title v07 Ch.059.1 (Hybrid HD)[B7EEE164]", false)]
        [TestCase("[iNTENSiTY] Series Title Ch.172 (Hybrid HD)", false)]
        [TestCase("Series.Title.Ch.007.RERIP.Hybrid.HD-DEMAND", true)]
        [TestCase("Series.Title.ITA.Hybrid.HD-NovaRip", false)]
        [TestCase("Series.Hunter.Vol.02.Hybrid.HD.Repack-SiCFoI", true)]
        [TestCase("[Aquila] Series Title - Ch.138 (Hybrid HD)[FFF]", false)]
        [TestCase("[Aquila] Series Title Ch.229 [HB HD Hybrid][0BB96AD8]", false)]
        public void should_parse_hybrid_mq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridMQ, proper);
        }

        [TestCase("[Aquila] Series Title - Ch.147 (Hybrid FHD)[FFF]", false)]
        [TestCase("[Aquila] Series Title Ch.181 (Hybrid FHD) [7AE12174]", false)]
        [TestCase("Series Title Ch.239 (Hybrid FHD)", false)]
        [TestCase("Series - Ch.003 - Come Fly With Me - Hybrid FHD.cbz", false)]
        [TestCase("Series.Ch.002.Chained.[HybridFHD].cbz", false)]
        [TestCase("[FFF] Series no Muromi-san - 10 [Hybrid][FHD][0C4091AF]", false)]
        [TestCase("[Kaylith] Series Friends Specials - 01 [Hybrid FHD][429FD8C7].cbz", false)]
        [TestCase("[Zurako] Log Series - 01 - The Title (Hybrid FHD) [7AE12174].cbz", false)]
        [TestCase("MANGA.Ch.001-006.Hybrid.FHD-danke-Empire", false)]
        [TestCase("Series Away(2001) Hybrid Repack FHD.cbz", true)]
        [TestCase("Fall.Of.The.Release.Groups.Ch.013.Hybrid.FHD-AVCDVD", false)]
        [TestCase("Series.Title.2011.Hybrid.FHD.Repack-CtrlHD.cbz", true)]
        public void should_parse_hybrid_hq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridHQ, proper);
        }

        [TestCase("[Aquila] Series Title - Ch.264 [Hybrid UHD]", false)]
        [TestCase("[Aquila] Series Title Ch.148 [4K Hybrid]", false)]
        [TestCase("[Aquila] Series Title v17 (2160p Hybrid UHD)", false)]
        [TestCase("Series.Title.Ch.013.4K.UHD.Hybrid", false)]
        [TestCase("Series.Title.Ch.013.UHD.4K.Hybrid", false)]
        [TestCase("[DameDesuYo] Series Bundle - Part 1 (Hybrid 4K)", false)]
        [TestCase("Series.Title.2014.2160p.UHD.Hybrid-IAMABLE.cbz", false)]
        [TestCase("Series.Title.Ch.001.2160p.Hybrid-Markll", false)]
        public void should_parse_hybrid_uhq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridUHQ, proper);
        }

        [TestCase("[Name-Empire] Series Title - Ch.147 (Digital SD)", false)]
        [TestCase("Series.Title.Ch.001.Digital.SD-Zone-Empire", false)]
        [TestCase("[sandoe41] Series Title Vol. 01 (Digital) (DigitalSeriesFan)", false)]
        [TestCase("The Series Title's Chapter Title 001-028 (Digital) (Aquila)", false)]
        [TestCase("[20210104][一般コミック][山本タロウ] シリーズタイトル 10 [ステップコミックスDIGITAL][AVIF][DL版] - MangaRoo", false)]
        [TestCase("シリーズタイトル 第01‐03巻 [コミック][EPUB][DL版] - MangaEpub", false)]
        [TestCase("シリーズタイトル 第05巻 [電子版]", false)]
        [TestCase("[Quillmark] Series Title - #1100 [Digital].cbz", false)]
        [TestCase("[MangaDex] Series Title - #1100 [Digital].cbz", false)]
        [TestCase("[Name-Empire] Series Title - Ch.147 (Digital HD 720p)", false)]
        public void should_parse_digital_lq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalLQ, proper);
        }

        [TestCase("Series Title (2024) (Digital) (1r0n)", false)]
        [TestCase("Series Title v01-17 + 148-224 (2022-2026) (Digital) (1r0n)", false)]
        [TestCase("Series_Title_s_Chapter_Title_v01__2026___digital___Name-Empire_", false)]
        [TestCase("Series Title 265 (2024) (Digital) (danke-Empire)", false)]
        [TestCase("Series_Title_004__2026___Digital___Name-Empire_", false)]
        [TestCase("Series Title v01-04 + 036-043 (2025-2026) (Digital) (1r0n)", false)]
        [TestCase("Series Title Vol.01-29 (2021-2026) (Digital) (1r0n)", false)]
        [TestCase("The Series Title - Chapter Title v01-12 (Digital-Compilation) (danke-Empire, Rillant, Other)", false)]
        [TestCase("[Group Name] Series Title: Alternate Title v01-31 (2022-2025) (Digital) (danke-Empire, Other, Rillant)", false)]
        [TestCase("Series_Title_Volume_One_02__of_04___2025___digital___Name_of_Other-Empire_", false)]
        [TestCase("Series_Title_By_Creator_Name_v03__2026___digital___Name-Empire_", false)]
        [TestCase("[Kileko-Empire] Series Title - Ch.148 [Digital HD]", false)]
        [TestCase("Series_Title_Special_2025_001__2025___One_Shot___Digital-HD___LeDuch_", false)]
        [TestCase("Series_Title_-_Volume_Title__2025___One-Shot___Digital-HD___LeDuch_", false)]
        [TestCase("Series_Title__2025___One_Shot___PEN_Studios___Digital-HD___webp___LeDuch_", false)]
        [TestCase("Series_Title_Special_2025_001__2025___One_Shot___Quarrystone_Entertainment___Digital-HD___webp___LeDuch_", false)]
        [TestCase("Series.Title.Ch.001.Digital.HD-Salem-Empire", false)]
        [TestCase("Series_Title_005__Legacy_465__-_Chapter_Title__2026___2_covers___digital-HD___Salem-Empire_", false)]
        [TestCase("[Kileko-Empire] Series Title - Ch.243 (Digital 1080p)", false)]
        [TestCase("Series.Title.Ch.008.Digital.1080p-FraMeSToR", false)]
        [TestCase("Series.Title.Ch.001.1080p.Digital-FraMeSToR", false)]
        [TestCase("Series Title Volume 2 (Digital 1080p) [Netaro]", false)]
        [TestCase("[Vodes] Series Title (2020) [Digital 1080p]", false)]
        [TestCase("Series Title Vol.01 2018 1080p Digital-ZR-", false)]
        [TestCase("Series.Title.Vol.01.2018.1080p.Digital-ZR-", false)]
        [TestCase("[Name_of_Group-Empire] Series Title - Ch.228 Digital.FHD.1080p", false)]
        [TestCase("Series.Title.2x11.Digital.FHD.1080p.ITA", false)]
        [TestCase("Series.Title.Ch.008.Digital.FHD.1080p-FraMeSToR", false)]
        [TestCase("Series.Title.Ch.008.Digital.HQ.1080p-FraMeSToR", false)]
        public void should_parse_digital_mq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[Name-Empire] Series Title - Ch.147 (Digital FHD)", false)]
        [TestCase("[Name-Empire] Series Title - Ch.271 (Digital FHD)", false)]
        [TestCase("[Kileko-Empire] Series Title - Ch.148 [Digital FHD]", false)]
        [TestCase("Series!!! on ICE - Ch.012[JP Digital FHD]", false)]
        public void should_parse_digital_hq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalHQ, proper);
        }

        [TestCase("[Name-Empire] Series Title Ch.243 Digital.UHD.2160p", false)]
        [TestCase("[Kileko-Empire] Series Title Ch.264 [Digital UHD]", false)]
        [TestCase("[Kileko-Empire] Series Title - Ch.148 [Digital 2160p]", false)]
        [TestCase("Series!!! on ICE - Ch.012[JP Digital 2160p]", false)]
        [TestCase("Series.Title.Ch.008.Digital.2160p-FraMeSToR", false)]
        [TestCase("Series.Title.2x11.Digital.UHD.2160p.ITA", false)]
        [TestCase("Series.Title.2x11.Digital.UHQ.2160p.ITA", false)]
        [TestCase("Series.Title.Vol.07.MULTi.UHD.Digital-NoTag", false)]
        [TestCase("Series Title Vol.01 2018 2160p Digital-ZR-", false)]
        [TestCase("Series.Title.Vol.01.2018.2160p.Digital-ZR-", false)]
        public void should_parse_digital_uhq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalUHQ, proper);
        }

        [TestCase("[Name-Empire] Series Title Ch.001 (Digital Vector)", false)]
        [TestCase("Series.Title.Ch.012.Digital.Vector-Empire", false)]
        [TestCase("Series Title Vol.03 (Digital Vector) (danke-Empire)", false)]
        [TestCase("[LuCaZ] Series Title - 042 [Digital Vector][SVG]", false)]
        [TestCase("Series.Title.Vol.05.Vector.Digital-BitBook", false)]
        public void should_parse_digital_vector_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalVector, proper);
        }

        [TestCase("[SeriesDex] Series Title - Ch.147 (WebRip ELQ)", false)]
        [TestCase("Series.Title.Ch.010.WebRip.ELQ-Puffin", false)]
        [TestCase("Series.Title.Ch.014.WEBRip.ELQ-SEA", false)]
        [TestCase("[SeriesDex] Series Title - Ch.001 (ELQ WebRip)", false)]
        [TestCase("Series.Title.Ch.004.ITA.WEBRip.ELQ-NovaRip", false)]
        public void should_parse_webrip_elq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipELQ, proper);
        }

        [TestCase("Series Title Ch.001 WEBMux SD", false)]
        [TestCase("[SeriesDex] Series Title - Ch.147 (SD WebRip)", false)]
        [TestCase("Series Title Ch.001 MD SD", false)]
        [TestCase("Series.Title.Ch.010.WEBRip.SD-Puffin", false)]
        [TestCase("Series.Title.Ch.014.WEBRip.SD-SEA", false)]
        [TestCase("Series.Title.Ch.004.ITA.WEBMux-NovaRip", false)]
        [TestCase("Series.Title.Ch.001.WEBRip.SD-SeriesDex", false)]
        [TestCase("[SeriesDex] Series Title - 004 [WebRip SD][48CE2D0F]", false)]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Lantern scan]", false)]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Moth Scanlation]", false)]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Master Heron Scans]", false)]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Digital Heron]", false)]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Digital]", false)]
        [TestCase("Series Title - Ch. 1100 (WebRip) [EN] [Master]", false)]
        [TestCase("Series Title - Ch. 1100 [WebRip] [EN] [Digital]", false)]
        [TestCase("Series Title - Ch. 1100 [WebRip] [EN] [Master]", false)]
        [TestCase("Series.Title.Ch.1100.(WebRip).[EN].[Digital].[Lantern.scan].cbz", false)]
        [TestCase("Series.Title.Ch.1100.(WebRip).[Digital].[EN].cbz", false)]
        public void should_parse_webrip_lq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipLQ, proper);
        }

        [TestCase("Series Title Ch.001 WEBMux HD", false)]
        [TestCase("Series Title Ch.147 MD HD", false)]
        [TestCase("Series.Title.Ch.001.WEBRip.HD-NFRiP", false)]
        [TestCase("Series.Title.Ch.007.WEBRip.HD-NTb", false)]
        [TestCase("Series.Title.Ch.001.WEBRip.HD-SeriesDex", false)]
        [TestCase("Series.Title.Ch.004.ITA.WEBMux.HD-NovaRip", false)]
        public void should_parse_webrip_mq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, proper);
        }

        [TestCase("[SeriesDex] Series Title - Ch.100 (WebRip FHD)", false)]
        [TestCase("Series Title Ch.001 WEBMux FHD", false)]
        [TestCase("Series Title Ch.147 MD FHD", false)]
        [TestCase("[SeriesDex] Series Title - Ch.239 (WebRip FHD)", false)]
        [TestCase("Series.Title.Ch.001.iNTERNAL.WEBRip.FHD-QRUS", false)]
        [TestCase("Series.Title.Ch.020.WEBRip.FHD-ViSUM", false)]
        [TestCase("Series.Title.Ch.009.WEBRip.FHD-ViSUM", false)]
        [TestCase("Series Title 42 Ch.013 WEB-RIP FHD 2019", false)]
        [TestCase("Series.Title.Ch.004.ITA.WEBMux.FHD-NovaRip", false)]
        [TestCase("Series.Title.Vol.01.WEB-Rip.FHD-Telly", false)]
        [TestCase("Series Title - Ch. 1100 (WebRip 1600x2400) [EN] [Lantern scan]", false)]
        public void should_parse_webrip_hq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipHQ, proper);
        }

        [TestCase("[danke-Empire] Series Title Vol.01 (Master Edition)", false)]
        [TestCase("Series.Title.Vol.03.Master.2160p-BitBook", false)]
        [TestCase("[LuCaZ] Series Title - Ch.042 (Master UHD)", false)]
        [TestCase("Series.Title.Ch.001.Master.4K-FraMeSToR", false)]
        [TestCase("Series Title Vol.01-12 (Master) (danke-Empire)", false)]
        [TestCase("Series.Title.Vol.05.Master-Rillant", false)]
        [TestCase("[Aquila] Series Title v01 [Master 2160p]", false)]
        public void should_parse_master_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.Master, proper);
        }

        [TestCase("[danke-Empire] Series Title Vol.01 (Master Vector)", false)]
        [TestCase("Series.Title.Vol.03.Master.Vector-BitBook", false)]
        [TestCase("[LuCaZ] Series Title - Ch.042 (Master Vector SVG)", false)]
        [TestCase("Series.Title.Ch.001.MasterVector-FraMeSToR", false)]
        [TestCase("Series Title Vol.01-12 (Master Vector) (danke-Empire)", false)]
        public void should_parse_master_vector_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.MasterVector, proper);
        }

        [TestCase("[ScanGroup] Series Title Ch.001 (640x480) [Scan]", false)]
        [TestCase("[ScanGroup] Series Title Ch.001 (848x480) [Scan]", false)]
        [TestCase("[ScanGroup] シリーズタイトル Ch.271 (640x480) [スキャン]", false)]
        [TestCase("[스캔팀] 시리즈 제목 Ch.1120 (848x480) [스캔]", false)]
        [TestCase("[ScanGroup] Series Title Ch.001 (1280x720) [Scan]", false)]
        public void should_parse_scan_eql_from_wxh_height_measured(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanELQ, proper);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (764x1200) [Scan]", false)]
        [TestCase("[ScanGroup] Series Title Vol.05 (800x1280) [Scan]", false)]
        [TestCase("[翻訳組] シリーズタイトル Vol.29 (800x1200) [スキャン]", false)]
        [TestCase("[스캔팀] 시리즈 제목 Vol.108 (800x1280) [스캔]", false)]
        [TestCase("[ทีมแปล] ชื่อซีรีส์ Vol.108 (764x1200) [สแกน]", false)]
        [TestCase("[扫描组] 系列标题 Vol.29 (800x1200) [扫描]", false)]
        [TestCase("[ScanGroup] Series Title Ch.001 (1920x1080) [Scan]", false)]
        public void should_parse_scan_lq_from_wxh_height_measured(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanLQ, proper);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (1100x1650) [Scan]", false)]
        [TestCase("[翻訳組] シリーズタイトル Vol.21 (1100x1650) [スキャン]", false)]
        [TestCase("[스캔팀] 시리즈 제목 Vol.108 (1100x1650) [스캔]", false)]
        [TestCase("[สแกนไทย] ชื่อซีรีส์ Vol.108 (1100x1650) [สแกน]", false)]
        [TestCase("[扫描组] 系列标题 Vol.29 (1100x1650) [扫描]", false)]
        [TestCase("[ScanGroup] Series Title Ch.001 (2560x1440) [Scan]", false)]
        public void should_parse_scan_mq_from_wxh_height_measured(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (1600x2400) [Retail]", false)]
        [TestCase("[翻訳組] シリーズタイトル Vol.29 (1600x2400) [公式版]", false)]
        [TestCase("[스캔팀] Series Title Vol.14 (1600x2400) [리테일]", false)]
        [TestCase("[ทีมแปล] ชื่อซีรีส์ Vol.72 (1600x2400) [ขายปลีก]", false)]
        [TestCase("[扫图组] 系列标题 Vol.108 (1600x2400) [正版]", false)]
        public void should_parse_retail_hq_from_wxh_height_measured(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailHQ, proper);
        }

        [TestCase("[ScanGroup] Series Title Vol.01 (2480x3508) [Master]", false)]
        [TestCase("[翻訳組] シリーズタイトル Vol.72 (2480x3508) [マスター]", false)]
        [TestCase("[한국팀] 시리즈 제목 Vol.108 (2480x3508) [마스터]", false)]
        [TestCase("[TH-Scans] ชื่อซีรีส์ Vol.108 (2480x3508) [มาสเตอร์]", false)]
        [TestCase("[翻译组] 系列标题 Vol.108 (2480x3508) [原版]", false)]
        public void should_parse_master_from_wxh_uhq_height_measured(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.Master, proper);
        }

        [TestCase("[WebGroup] Manhwa Title Ch.001 (400x2000) [WebRip]", false)]
        public void should_parse_webrip_eql_from_webtoon_strip(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipELQ, proper);
        }

        [TestCase("[WebGroup] Manhwa Title Ch.001 (400x2000) [cam]", false)]
        public void should_parse_cam_eql_from_webtoon_strip(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.CamELQ, proper);
        }

        [TestCase("[WebGroup] 시리즈 제목 Ch.600 (720x5000) [WebRip]", false)]
        [TestCase("[SeriesDex] Series Title Ch.600 (720x5000) [WebRip]", false)]
        [TestCase("[ทีมแปล] Manhwa Title Ch.001 (720x4000) [เว็บริป]", false)]
        public void should_parse_webrip_lq_from_webtoon_strip(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipLQ, proper);
        }

        [TestCase("[WebGroup] 시리즈 제목 Ch.200 (1000x4000) [WebRip]", false)]
        [TestCase("[SeriesDex] Series Title Ch.200 (1000x4000) [WebRip]", false)]
        public void should_parse_webrip_mq_from_webtoon_strip(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, proper);
        }

        [TestCase("[WebGroup] Manhwa Title Ch.001 (1800x6000) [Digital]", false)]
        public void should_parse_digital_hq_from_webtoon_strip(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalHQ, proper);
        }

        [TestCase("[翻訳組] シリーズタイトル Vol.29 Ch.271 (デジタル)", false)]
        [TestCase("[翻訳組] シリーズタイトル Vol.72 (デジタル SD)", false)]
        public void should_parse_japanese_digital_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalLQ, proper);
        }

        [TestCase("[スキャン組] シリーズタイトル Vol.72 (デジタル HD)", false)]
        [TestCase("シリーズタイトル Vol.108 (デジタル HD) (danke-Empire)", false)]
        [TestCase("[翻訳組] シリーズタイトル Vol.34 (Digital HD)", false)]
        public void should_parse_japanese_digital_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[翻訳組] シリーズタイトル Vol.23 (デジタル FHD)", false)]
        public void should_parse_japanese_digital_hq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalHQ, proper);
        }

        [TestCase("[翻訳組] シリーズタイトル Vol.01 (デジタル UHD)", false)]
        [TestCase("シリーズタイトル Vol.108 デジタル 2160p (danke-Empire)", false)]
        public void should_parse_japanese_digital_uhq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalUHQ, proper);
        }

        [TestCase("[スキャン組] シリーズタイトル Vol.34 (スキャン SD)", false)]
        public void should_parse_japanese_scan_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanLQ, proper);
        }

        [TestCase("[スキャン組] シリーズタイトル Vol.34 (スキャン HD)", false)]
        [TestCase("[スキャン] シリーズタイトル Vol.17 (Scan HD)", false)]
        [TestCase("シリーズタイトル Vol.29 (スキャン HD) [ScanGroup]", false)]
        public void should_parse_japanese_scan_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("シリーズタイトル Vol.23 スキャン FHD (ScanGroup)", false)]
        public void should_parse_japanese_scan_hq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanHQ, proper);
        }

        [TestCase("[スキャン組] シリーズタイトル Vol.108 (スキャン UHD)", false)]
        [TestCase("シリーズタイトル Vol.34 スキャン 2160p (ScanGroup)", false)]
        public void should_parse_japanese_scan_uhq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanUHQ, proper);
        }

        [TestCase("[翻訳組] シリーズタイトル Vol.21 (公式版 SD)", false)]
        public void should_parse_japanese_retail_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailLQ, proper);
        }

        [TestCase("[翻訳組] シリーズタイトル Vol.21 (公式版 HD)", false)]
        [TestCase("[グループ] SERIES×TITLE Vol.13 (Retail HD)", false)]
        [TestCase("シリーズタイトル Vol.29 (公式版 HD) [ScanGroup]", false)]
        public void should_parse_japanese_retail_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailMQ, proper);
        }

        [TestCase("シリーズタイトル Vol.01 公式版 FHD (ScanGroup)", false)]
        public void should_parse_japanese_retail_hq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailHQ, proper);
        }

        [TestCase("[翻訳組] シリーズタイトル Vol.108 (公式版 UHD)", false)]
        [TestCase("シリーズタイトル Vol.72 公式版 4K (ScanGroup)", false)]
        public void should_parse_japanese_retail_uhq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailUHQ, proper);
        }

        [TestCase("[グループ] シリーズタイトル Vol.37 (ハイブリッド HD)", false)]
        [TestCase("シリーズタイトル Vol.74 ハイブリッド 1080p (ScanGroup)", false)]
        public void should_parse_japanese_hybrid_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridMQ, proper);
        }

        [TestCase("シリーズタイトル Vol.74 ハイブリッド FHD (ScanGroup)", false)]
        public void should_parse_japanese_hybrid_hq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridHQ, proper);
        }

        [TestCase("[グループ] シリーズタイトル Vol.72 (マスター)", false)]
        [TestCase("シリーズタイトル Vol.34 マスター 2160p (ScanGroup)", false)]
        public void should_parse_japanese_master(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.Master, proper);
        }

        [TestCase("[グループ] シリーズタイトル Vol.108 (ウェブリップ SD)", false)]
        public void should_parse_japanese_webrip_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipLQ, proper);
        }

        [TestCase("[グループ] シリーズタイトル Vol.108 (ウェブリップ HD)", false)]
        public void should_parse_japanese_webrip_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, proper);
        }

        [TestCase("[翻译组] 系列标题 Vol.72 (数字版)", false)]
        public void should_parse_chinese_digital_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalLQ, proper);
        }

        [TestCase("[扫图组] 系列标题 Vol.108 (数字版 HD)", false)]
        [TestCase("[中文组] 系列标题 Vol.35 (數位版 HD)", false)]
        public void should_parse_chinese_digital_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[扫描组] 系列标题 Vol.29 (扫描 SD)", false)]
        [TestCase("[扫图组] 系列标题 Vol.37 (掃描 720p)", false)]
        public void should_parse_chinese_scan_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanLQ, proper);
        }

        [TestCase("[扫描组] 系列标题 Vol.29 (扫描 HD)", false)]
        [TestCase("[扫图组] 系列标题 Vol.37 (掃描 HD)", false)]
        public void should_parse_chinese_scan_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[翻译组] 系列标题 Vol.21 (正版 HD)", false)]
        public void should_parse_chinese_retail_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailMQ, proper);
        }

        [TestCase("[扫图组] 系列标题 Vol.108 (混合版 HD)", false)]
        public void should_parse_chinese_hybrid_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridMQ, proper);
        }

        [TestCase("[翻译组] 系列标题 Vol.31 (原版 2160p)", false)]
        [TestCase("系列标题 Vol.108 原版 (ScanCN)", false)]
        public void should_parse_chinese_master(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.Master, proper);
        }

        [TestCase("[翻译组] 系列标题 Vol.29 (网络版 HD)", false)]
        public void should_parse_chinese_webrip_md(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, proper);
        }

        [TestCase("[한국팀] 시리즈 제목 Vol.10 (디지털)", false)]
        public void should_parse_korean_digital_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalLQ, proper);
        }

        [TestCase("[스캔팀] 시리즈 제목 Vol.14 (디지털 HD)", false)]
        public void should_parse_korean_digital_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[스캔팀] 시리즈 제목 Vol.108 (스캔 HD)", false)]
        public void should_parse_korean_scan_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[스캔팀] 시리즈 제목 Vol.21 (리테일 HD)", false)]
        public void should_parse_korean_retail_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailMQ, proper);
        }

        [TestCase("[스캔팀] 시리즈 제목 Vol.29 (하이브리드 HD)", false)]
        public void should_parse_korean_hybrid_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridMQ, proper);
        }

        [TestCase("[한국팀] 시리즈 제목 Vol.108 (마스터 2160p)", false)]
        [TestCase("시리즈 제목 Vol.72 마스터 (KR-Scans)", false)]
        public void should_parse_korean_master(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.Master, proper);
        }

        [TestCase("[스캔팀] 시리즈 제목 Vol.74 (웹립 HD)", false)]
        public void should_parse_korean_webrip_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, proper);
        }

        [TestCase("[ทีมแปล] ชื่อซีรีส์ Vol.108 (ดิจิทัล)", false)]
        public void should_parse_thai_digital_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalLQ, proper);
        }

        [TestCase("[ทีมแปล] ชื่อซีรีส์ Vol.108 (ดิจิทัล HD)", false)]
        public void should_parse_thai_digital_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[สแกนไทย] ชื่อซีรีส์ Vol.29 (สแกน HD)", false)]
        public void should_parse_thai_scan_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[ทีมแปล] ชื่อซีรีส์ Vol.72 (ขายปลีก HD)", false)]
        public void should_parse_thai_retail_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailMQ, proper);
        }

        [TestCase("[ทีมแปล] ชื่อซีรีส์ Vol.108 (ไฮบริด HD)", false)]
        public void should_parse_thai_hybrid_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridMQ, proper);
        }

        [TestCase("[TH-Scans] ชื่อซีรีส์ Vol.108 (มาสเตอร์ 2160p)", false)]
        [TestCase("ชื่อซีรีส์ Vol.72 มาสเตอร์ (ThaiScans)", false)]
        public void should_parse_thai_master(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.Master, proper);
        }

        [TestCase("[ทีมแปล] ชื่อซีรีส์ Vol.23 (เว็บริป HD)", false)]
        public void should_parse_thai_webrip_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, proper);
        }

        [TestCase("[ScanDE] Series Title Band 34 (Einzelhandel HD)", false)]
        [TestCase("Series.Title.Bd.39.Einzelhandel.HD.Comic.eBook-ScanGroup", false)]
        public void should_parse_german_retail_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailMQ, proper);
        }

        [TestCase("Series.Title.Bd.39.Einzelhandel.HQ.Comic.eBook-ScanGroup", false)]
        [TestCase("[ScanDE] Series Title Band 34 (Einzelhandel FHD)", false)]
        public void should_parse_german_retail_hq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailHQ, proper);
        }

        [TestCase("[Spring] Series Title T21 (Numérique HD)", false)]
        public void should_parse_french_digital_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[TeamFR] The Series Title T39 (Numérisation HD)", false)]
        [TestCase("[TeamFR] The Series Title T39 (Numérisation MQ)", false)]
        [TestCase("[ScanFR] Series Title T108 (Scan HD)", false)]
        public void should_parse_french_scan_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[Writercomics] Series Title Vol.21 (Digitale HD)", false)]
        public void should_parse_italian_digital_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("Series.Title.Ch.001", false)]
        [TestCase("Series Title - Ch.147", false)]
        [TestCase("Series.Title.Ch.243", false)]
        [TestCase("Series.Title.Ch.031", false)]
        [TestCase("Series Title - 11x11 - Title", false)]
        [TestCase("SERIES TITLE SEASON ONE", false)]
        [TestCase("SERIESTITLE - TWO CHAPTER TITLES SERIESTITLE", false)]
        public void quality_parse(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.Unknown, proper);
        }

        [Test]
        [TestCaseSource(nameof(SelfQualityParserCases))]
        public void parsing_our_own_quality_enum_name(Quality quality)
        {
            var fileName = string.Format("My Series Ch.001 [{0}]", quality.Name);
            var result = QualityParser.ParseQuality(fileName);
            result.Quality.Should().Be(quality);
        }

        [Test]
        [TestCaseSource(nameof(OtherSourceQualityParserCases))]
        public void should_parse_quality_from_other_source(string qualityString, Quality quality)
        {
            foreach (var c in new char[] { '-', '.', ' ', '_' })
            {
                var title = string.Format("My Series Ch.001 {0}", qualityString.Replace(' ', c));
                ParseAndVerifyQuality(title, quality, false);
            }
        }

        [TestCase("Series.Title.Ch.001.Scan.HD")]
        [TestCase("Series.Title.Ch.001.Retail.FHD")]
        [TestCase("Series.Title.Ch.001.Hybrid.HD")]
        [TestCase("Series.Title.Ch.001.Digital.HD")]
        [TestCase("Series.Title.Ch.001.Digital.HQ")]
        [TestCase("Series.Title.Ch.001.Digital.ELQ")]
        [TestCase("Series.Title.Ch.001.Master.UHD")]
        [TestCase("Series.Title.Ch.001.Hybrid.SD")]
        [TestCase("Series.Title.Ch.001.Hybrid.UHD")]
        public void should_parse_full_quality_from_name(string title)
        {
            var result = QualityParser.ParseQuality(title);
            result.SourceDetectionSource.Should().Be(QualityDetectionSource.Name);
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Name);
        }

        [TestCase("[CR] Series Title - 001 Scan REPACK-TLA")]
        [TestCase("Series.Title.Ch.001.Retail")]
        [TestCase("Series.Title.Ch.001.Hybrid")]
        [TestCase("Series.Title.Ch.001.Cam")]
        [TestCase("Series.Title.Ch.001.Camera")]
        [TestCase("Series.Title.Ch.001.Digital")]
        [TestCase("Series.Title.Ch.001.WebRip")]
        [TestCase("Series.Title.Ch.001.Master")]
        public void should_parse_source_from_name(string title)
        {
            var result = QualityParser.ParseQuality(title);
            result.SourceDetectionSource.Should().Be(QualityDetectionSource.Name);
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Unknown);
        }

        // Comic archive formats - ScanSD
        [TestCase("Series.Title.Ch.002.cbz", "Scan LQ")]
        [TestCase("Series - Ch.001.cbz", "Scan LQ")]
        [TestCase("Series.Title.Ch.018.cbz", "Scan LQ")]
        [TestCase("[CR] Series Title - 004 [48CE2D0F].cbz", "Scan LQ")]
        [TestCase("Series.Title.Ch.002.cbr", "Scan LQ")]
        [TestCase("Series.Title.Ch.002.cb7", "Scan LQ")]
        [TestCase("Series.Title.Ch.002.cbt", "Scan LQ")]
        [TestCase("Series.Title.Ch.002.cba", "Scan LQ")]
        [TestCase("Series.Title.Ch.002.ace", "Scan LQ")]

        // WebRip formats - WebRipSD
        [TestCase("Series.Title.Ch.002.cbf", "WebRip LQ")]
        [TestCase("Series.Title.Ch.002.pdf", "WebRip LQ")]
        [TestCase("Series.Title.Ch.002.zip", "WebRip LQ")]
        [TestCase("Series.Title.Ch.002.rar", "WebRip LQ")]
        [TestCase("Series.Title.Ch.002.7z", "WebRip LQ")]
        [TestCase("Series.Title.Ch.002.tar", "WebRip LQ")]

        // Digital formats - DigitalSD
        [TestCase("Series.Title.Ch.002.epub", "Digital LQ")]
        [TestCase("Series.Title.Ch.002.mobi", "Digital LQ")]
        [TestCase("Series.Title.Ch.002.azw", "Digital LQ")]
        [TestCase("Series.Title.Ch.002.azw3", "Digital LQ")]
        public void should_parse_quality_from_extension(string title, string expectedQuality)
        {
            var result = QualityParser.ParseQuality(title);
            result.Quality.ToString().Should().Be(expectedQuality);
            result.SourceDetectionSource.Should().Be(QualityDetectionSource.Extension);
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Unknown);
        }

        [TestCase("Series.Title.Ch.002.1080p.cbz")]
        [TestCase("Series - Ch.001.720p.cbz")]
        public void should_parse_resolution_from_name_when_both_name_and_extension_present(string title)
        {
            var result = QualityParser.ParseQuality(title);
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Name);
        }

        [TestCase("Series Title Ch.243 REPACK 720p Scan HD-aAF", true, 2)]
        [TestCase("Series.Title.Ch.243.REPACK.720p.Scan.HD-aAF", true, 2)]
        [TestCase("Series Title.Ch.243.REPACK2.720p.Scan.HD-aAF", true, 3)]
        [TestCase("Series.Title.Ch.243.PROPER.720p.Scan.HD-aAF", false, 2)]
        [TestCase("Series Title.Ch.147.RERIP.Hybrid.HD.720p-DEMAND", true, 2)]
        [TestCase("Series.Title.Ch.147.RERIP2.Hybrid.HD.720p-DEMAND", true, 3)]
        [TestCase("[Group] Title - 05v3 REPACK [ABCD1234]", true, 4)]
        public void should_be_able_to_parse_repack(string title, bool isRepack, int version)
        {
            var result = QualityParser.ParseQuality(title);
            result.Revision.Version.Should().Be(version);
            result.Revision.IsRepack.Should().Be(isRepack);
        }

        [TestCase("[Aquila] Series TITLE - Ch.147 [Retail FHD v2]", 2)]
        [TestCase("[Group] Title - 05 v2 [ABCD1234]", 2)]
        public void should_be_able_to_parse_sequential_version(string title, int version)
        {
            var result = QualityParser.ParseQuality(title);
            result.Revision.Version.Should().Be(version);
        }

        [TestCase("Series No. 3 v01 (2021) (Digital) (1r0n) (f).cbz", 2)]
        [TestCase("Series Title 1 v01 (2021) (Digital) (danke-Empire) (F).cbz", 2)]
        [TestCase("Series Title (2006-2009) (Digital) (Rillant) (f)", 2)]
        [TestCase("Series Title - Volume Title's Title v01 (2021) (Digital) (1r0n) (f2).cbz", 3)]
        [TestCase("Series Title (2019) (Digital) (XRA-Empire) [F2]", 3)]
        [TestCase("[0v3r] Series Title v05 (F2) (2020) (Digital) (0v3r)", 3)]
        [TestCase("Series No. 3 v01 (2021) (Digital) (1r0n).cbz", 1)]
        public void should_parse_fixed_upload_as_revision(string title, int version)
        {
            var result = QualityParser.ParseQuality(title);
            result.Revision.Version.Should().Be(version);
            result.Revision.IsRepack.Should().BeFalse();
        }

        [TestCase("Series Title, Alternate-Title! v01 (2024) (Digital) (PRE) (LuCaZ)")]
        [TestCase("Series, Title!! / Alternate Title's, Title! Title! v01 (2023) (PRE) (Digital) [nao]")]
        [TestCase("Series Title v33 (2019) (PRE) (digital) (aKraa)")]
        [TestCase("Series Title, Alternate-Title! v01 (2024) (Digital) (PRE2) (LuCaZ)")]
        public void should_parse_pre_release_below_final_release(string title)
        {
            var result = QualityParser.ParseQuality(title);
            result.Revision.Version.Should().Be(0);
            result.Revision.Should().BeLessThan(new Revision());
        }

        [TestCase("Series Title - Chapter 1-117 (Manga Plus)")]
        [TestCase("SERIES TITLE (Alternate Title) - Ch. 01-46 (2024) [MANGA Plus]")]
        [TestCase("Series Title & Alternate Title Ch1.1-4.2 [Comikey] [Pa1n]")]
        [TestCase("A Series Title | 시리즈 제목 Season 1 - Season 2 (Ongoing) [Official] [Tapas]")]
        [TestCase("Series Title [Lezhin] [Complete]")]
        public void should_parse_official_platform_as_digital(string title)
        {
            QualityParser.ParseQuality(title).Quality.Source.Should().Be(QualitySource.Digital);
        }

        private void ParseAndVerifyQuality(string title, Quality quality, bool proper)
        {
            var result = QualityParser.ParseQuality(title);
            result.Quality.Should().Be(quality);

            var version = proper ? 2 : 1;
            result.Revision.Version.Should().Be(version);
        }
    }
}
