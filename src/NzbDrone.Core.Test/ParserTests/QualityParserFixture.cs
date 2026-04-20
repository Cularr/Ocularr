using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class QualityParserFixture : CoreTest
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
            new object[] { "Scan EQL", Quality.ScanELQ },
            new object[] { "Scan LQ", Quality.ScanLQ },
            new object[] { "Scan MQ", Quality.ScanMQ },
            new object[] { "Scan HQ", Quality.ScanHQ },
            new object[] { "Scan UHQ", Quality.ScanUHQ },
            new object[] { "Retail LQ", Quality.RetailLQ },
            new object[] { "480p Retail", Quality.RetailLQ },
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
            new object[] { "WebRip LQ", Quality.WebRipLQ },
            new object[] { "WebRip MQ", Quality.WebRipMQ },
            new object[] { "WebRip HQ", Quality.WebRipHQ },
            new object[] { "WebRip EQL", Quality.WebRipELQ },
            new object[] { "Master", Quality.Master },
            new object[] { "Master Vector", Quality.MasterVector },
        };

        [TestCase("[nao] Smoking Behind the Supermarket with You Ch.023 (Scan CAM)", false)]
        [TestCase("Series.Title.Ch.001.Scan.CAM-CtrlSD", false)]
        [TestCase("[iNTENSiTY] Choujin X - Ch.059.1 (CAM Scan)[ADE35E38]", false)]
        [TestCase("Series.Title.Ch.013.Camera.Scan-TLA", false)]
        [TestCase("[HorribleSubs] Series Title! Vol.01 [Scan][CAM]", false)]
        [TestCase("Blue.Lock.Ch.264.Cam.Scan-DIMENSION", false)]
        [TestCase("[Aquila] Don't Toy With Me Miss Nagatoro Ch.100 [CAM Scan]", false)]
        [TestCase("Series.Title.Ch.004.Scan.Cam.480i-LQ", false)]
        public void should_parse_scan_cam_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanELQ, proper);
        }

        [TestCase("[BitBook] Dark Gathering - Ch.001 (Scan SD)", false)]
        [TestCase("[nao] Smoking Behind the Supermarket with You Ch.023 (Scan LQ)", false)]
        [TestCase("[iNTENSiTY] Choujin X - Ch.059.1 (SD Scan)[ADE35E38]", false)]
        [TestCase("Karate Survivor in Another World Ch.001 (480p Scan)", false)]
        [TestCase("[Rillant] Blue Lock - Ch.264 (540p Scan)", false)]
        [TestCase("[Aquila] Don't Toy With Me Miss Nagatoro Ch.100 [LQ Scan]", false)]
        [TestCase("[SubsPlease] Wild Strawberry (480p Scan) [AB649D32]", false)]
        [TestCase("Dark.Gathering.Ch.001.Scan.SD-CtrlSD", false)]
        [TestCase("Dandadan Ch.148 PROPER Scan SD Aquila", true)]
        [TestCase("Sakamoto.Days.Ch.243.Scan.SD-TLA", false)]
        [TestCase("Sakamoto.Days.Ch.243.Scan.SD.REPACK-TLA", true)]
        [TestCase("[HorribleSubs] Frieren - 032 [480p]", false)]
        [TestCase("[CR] Series Title - 004 [480p][48CE2D0F]", false)]
        [TestCase("[HorribleSubs] Blue Lock - 03 [360p].cbz", false)]
        [TestCase("[SubsPlease] Kagurabachi (540p) [AB649D32].cbz", false)]
        [TestCase("[Erai-raws] Sakamoto Days [540p][Multiple Subtitle].cbz", false)]
        [TestCase("Frieren.Ch.147.Scan.SD-LOL", false)]
        [TestCase("Jujutsu.Kaisen.Ch.271.Scan.SD", false)]
        [TestCase("Blue.Box.Ch.228.Scan.SD-WiDE", false)]
        [TestCase("Dandadan.Ch.010.Scan.SD-danke-Empire", false)]
        [TestCase("Comics.FR.-.DC.Saga.07.Scan.SD-FoX-momorfle", false)]
        [TestCase("[0002/4678] - \"37C - Complete [Scans] [SD].pdf\"", false)]
        public void should_parse_scan_lq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanLQ, proper);
        }

        [TestCase("[iNTENSiTY] Gachiakuta - Ch.100 (720p Scan HD) [859EEAFA]", false)]
        [TestCase("[nao] Undead Unluck - Ch.239 (HD Scan)", false)]
        [TestCase("[BitBook] Edens Zero - Ch.291 (Scan HD)", false)]
        [TestCase("Choujin X v07 Ch.059.1 (720p SCANlation)", false)]
        [TestCase("[The K-Team] Frieren - Ch.147 (Scan HD)", false)]
        [TestCase("[iNTENSiTY] Dandadan - Ch.224 (720p Scan) [27AAA0A0]", false)]
        [TestCase("[iNTENSiTY] Sakamoto Days - Ch.243 (Scan HD) REPACK", true)]
        [TestCase("Dandadan - Ch.001 - Title [Scan-HD]", false)]
        [TestCase("Dandadan - Ch.001 - Title [Scan-720p]", false)]
        [TestCase("Blue.Lock.Ch.264.720p.Scan-DIMENSION", false)]
        [TestCase("Sakamoto.Days.Ch.243.720p.Scan.HD", false)]
        [TestCase("[Underwater-FFF] Frieren - 01 (720p) [27AAA0A0]", false)]
        [TestCase("[HorribleSubs]_Sakamoto_Days_-_145_[720p]", false)]
        [TestCase("[Eveyuu] Blue Lock - 10 [720x720][10B23BD8]", false)]
        [TestCase("Series.Title.Ch.006.720p.Scan.HD-Rillant", false)]
        [TestCase("[Kaos].Series.Title.X.21.720p.Scan.[76EA1C53].cbz", false)]
        [TestCase("Frieren Ch.147 Scan HD", false)]
        [TestCase("Series.Title.Ch.006.720p.Scan-Rillant", false)]
        public void should_parse_scan_mq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[iNTENSiTY] Mao - Ch.307 (Scan FHD)", false)]
        [TestCase("[nao] Sakamoto Days - Ch.243 (1080p Scan)", false)]
        [TestCase("[BitBook] Blue Box - Ch.228 (FHD Scan)", false)]
        [TestCase("[mhastream.com] Jujutsu Kaisen - Ch.271 FHD Scan", false)]
        [TestCase("[iNTENSiTY] Goblin Slayer - Ch.093 PROPER (FHD 1080p Scan)", true)]
        [TestCase("Record of Ragnarok Ch.001 (Scan FHD 1080p)", false)]
        [TestCase("[iNTENSiTY] Mission Yozakura Family Ch.258 (1080i Scan FHD)", false)]
        [TestCase("Dandadan Ch.148 1080p Scan FHD", false)]
        [TestCase("Dandadan.Ch.148.1080P.Scan.FHD-QCF", false)]
        [TestCase("Dandadan.Ch.148.1080P.Scan.FHD.proper-QCF", true)]
        [TestCase("Dandadan - Ch.001 - Title [Scan-FHD]", false)]
        [TestCase("[HorribleSubs] Sakamoto Days - 32 [1080p]", false)]
        [TestCase("Frieren Ch.147 FRENCH FHD", false)]
        [TestCase("Dandadan.Ch.148.FHD.Scan.cbz", false)]
        [TestCase("[Onii-ChanSub] Kagurabachi - 02 [FHD 1080p].cbz", false)]
        [TestCase("[Miaou] Blue Lock 02 FHD Scan", false)]
        [TestCase("[Kousei]_Series_Title_ - _609_[FHD][648A87C7].cbz", false)]
        [TestCase("Series.Title.Ch.011.1080i.Scan.FHD-TrollHD", false)]
        [TestCase("Series.Title.Ch.011.1080i.Scan.FHD-NTb", false)]
        [TestCase("Series.Title.Ch.009.1080i.UPSCALE.Scan.FHD-zebra", false)]
        public void should_parse_scan_hq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanHQ, proper);
        }

        [TestCase("[iNTENSiTY] Ultraman - Ch.149 (4K UHD Scan)", false)]
        [TestCase("[BitBook] Record of Ragnarok Ch.001 (Scan UHD 2160p)", false)]
        [TestCase("[iNTENSiTY] Choujin X - 059.1 (Scan 4k)[76EA1C53]", false)]
        [TestCase("Series Title - Ch.001 - Title [4k Scan]", false)]
        [TestCase("Series Title - Ch.001 - Title [4K UHD Scan]", false)]
        [TestCase("Series Title - Ch.001 - Title [Scan UHD 2160p]", false)]
        [TestCase("[GM-Team][Series Title][2022][19][4K]", false)]
        [TestCase("(画集・設定資料集) [Type-Moon] Fate Grand Order material XIII [Scan UHD]", false)]
        public void should_parse_scan_uhq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanUHQ, proper);
        }

        [TestCase("[LuCaZ] Ultraman - Ch.142 (Retail SD)", false)]
        [TestCase("[BitBook] Blue Lock - Ch.264 (Retail 480p)", false)]
        [TestCase("[AniDL] Sakamoto Days - 243 [480p Retail][D-A]", false)]
        [TestCase("[FroZen] Edens Zero - 291 [Retail SD][7F6170E6]", false)]
        [TestCase("Yen.Press.-.Slasher.Maidens.Vol.13.2026.Retail.Comic.eBook-BitBook", false)]
        [TestCase("Yen.Press.-.Solo.Leveling.Vol.14.2025.Retail.Comic.eBook-BitBook", false)]
        [TestCase("Seven.Seas.Entertainment.-.Mushoku.Tensei.Vol.08.2018.Retail.Comic.eBook-BitBook", false)]
        [TestCase("Series.Title.Ch.013.Retail.SD-CtrlSD", false)]
        [TestCase("Series.Title.Ch.006.Retail.SD-WiDE", false)]
        [TestCase("Series.Title.Ch.006.Retail.SD.cbz-WiDE", false)]
        [TestCase("[AniDL] Series Title - 26 -[360p][Retail]", false)]
        [TestCase("Series.Title.Ch.010.480p.Retail-mSD", false)]
        [TestCase("Series.Title.Ch.004.480p.Retail.SD-NhaNc3", false)]
        [TestCase("[HorribleSubs] Series Title! Vol.01 [Retail][480p]", false)]
        [TestCase("Series.Title.Ch.011.Retail.SD-4SF", false)]
        [TestCase("Legendary.Comics.-.Lupina.Book.One.Wax.2021.Retail.Comic.eBook-BitBook", false)]
        public void should_parse_retail_lq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailLQ, proper);
        }

        [TestCase("[danke-Empire] Sakamoto Days - Ch.231 (Retail HD)", false)]
        [TestCase("[danke-Empire] Blue Lock - Ch.264 (Retail 720p)", false)]
        [TestCase("[BitBook] Edens Zero v17 Ch.142 (Retail HD)", false)]
        [TestCase("[LuCaZ] Goblin Slayer - Ch.069 (720p Retail)", false)]
        [TestCase("[danke-Empire] Kagurabachi Ch.110 (Retail 720p HD)", false)]
        [TestCase("[danke-Empire] Dandadan v17 Ch.148 Retail HD-aAF", false)]
        [TestCase("Series Title Ch.004 720p Retail", false)]
        [TestCase("Series.Title.Ch.006.720p.Retail-NhaNc3", false)]
        [TestCase("Series.Title.Miami.Ch.025.720p.Retail-Aquila", false)]
        [TestCase("Series.Title.Ch.023.720p.RetailHD-Kaos", false)]
        [TestCase("Series.Title.2016.Ch.014.720p.Retail-Rillant", false)]
        [TestCase("Series.Title.2016.Ch.014.720p.Retail.HD-1r0n", false)]
        [TestCase("Series 2016 Ch.014 720p Retail 1r0n", false)]
        [TestCase("Series.Title.Ch.008.Retail.HD.German.DL.720p-danke-Empire", false)]
        [TestCase("[HorribleSubs] Series Title! Vol.01 [Retail][720p]", false)]
        [TestCase("[HorribleSubs] Series Title! Vol.01 [Retail HD]", false)]
        [TestCase("Series.Title.Ch.013.960p.Retail-squalor", false)]
        [TestCase("Series.Title.Vol.16.Retail.720p-BitBook", false)]
        [TestCase("Series.Title.Ch.005.Retail.HD.German.DL.720p-4SF", false)]
        [TestCase("Yen.Press.-.Victoria.Of.Many.Faces.Vol.03.Series.2026.Retail.HD.Comic.eBook-BitBook", false)]
        public void should_parse_retail_mq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailMQ, proper);
        }

        [TestCase("[danke-Empire] Sakamoto Days - Ch.243 (Retail FHD)", false)]
        [TestCase("[danke-Empire] Blue Box - Ch.228 (1080p Retail) PROPER", true)]
        [TestCase("[danke-Empire] Jujutsu Kaisen v20 Ch.180 (Retail FHD)", false)]
        [TestCase("[LuCaZ] Record of Ragnarok - 001 (Retail 1080p)", false)]
        [TestCase("[danke-Empire] Choujin X - 069.2 (Retail FHD 1080p)", false)]
        [TestCase("[danke-Empire] Kagurabachi Ch.110 (FHD Retail)", false)]
        [TestCase("Series Title Ch.003 1080p Retail DL", false)]
        [TestCase("Series.Title.Ch.001.1080p.Retail.DL-SURFER", false)]
        [TestCase("Series.Title.Ch.022.1080p.Retail.DL-EbP.cbz", false)]
        [TestCase("Series.Title.Vol.04.1080p.Retail-P2PACK", false)]
        [TestCase("Series.Title.Ch.008.1080p.Retail.proper", true)]
        [TestCase("This is a Series Easter Egg Ch.003 1080p Retail DL REPACK", true)]
        [TestCase("Series.Title.Ch.009.1080p.Retail.DL-ECI", false)]
        [TestCase("Series.Title.Ch.006.Retail.FHD.1080p-Rillant", false)]
        [TestCase("Series.Title.Vol.01.1080p.Retail.DL-BitBook", false)]
        [TestCase("Series Title Ch.008 1080p Retail-EXCLUSIVE", false)]
        [TestCase("Series Title Ch.008 No One PROPER 1080p Retail-EXCLUSIVE", true)]
        [TestCase("Series.Title.Ch.021.1080p.Retail-NTb", false)]
        [TestCase("Series Title Volume 2 [Retail FullHD] [Netaro]", false)]
        [TestCase("Series Title Volume 2 (Retail FHD) [Netaro]", false)]
        [TestCase("Series.Title.Ch.004.Retail.FHD.DL.1080p-GROUP", false)]
        [TestCase("[LostYears] Series Title - 01-17 (Retail 1080p)", false)]
        [TestCase("Series.Title.Ch.011.Retail.FHD.1080p", false)]
        [TestCase("Series.Title.Ch.003.1080p.Retail-NTb", false)]
        public void should_parse_retail_hq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailHQ, proper);
        }

        [TestCase("[danke-Empire] Edens Zero Ch.291 (Retail UHD)", false)]
        [TestCase("[danke-Empire] Blue Lock - Ch.264 (Retail 2160p)", false)]
        [TestCase("[LuCaZ] Sakamoto Days - Ch.243 (Retail 4K)", false)]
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

        [TestCase("Jujutsu Kaisen Ch.271 (Hybrid SD)", false)]
        [TestCase("[Aquila] Mao - Ch.307 (Hybrid SD Restored)[0BB96AD8]", false)]
        [TestCase("[danke-Empire] Goblin Slayer - Ch.093 (Hybrid 480p)", false)]
        [TestCase("[iNTENSiTY] Kagurabachi - 110 (480p Hybrid)", false)]
        [TestCase("MANGA.Ch.001-006.DUAL.Hybrid.REPACK-danke-Empire", true)]
        [TestCase("Dynamite.-.Fire.And.Ice.Nekron.One.Shot.2025.Hybrid.Comic.eBook-BitBook", false)]
        [TestCase("Dynamite.-.Gargoyles.Winter.Special.One.Shot.No.01.2025.Hybrid.Comic.eBook-BitBook", false)]
        [TestCase("Andrews.McMeel.-.One.Cup.At.A.Time.A.Cat.s.Cafe.Collection.2022.Hybrid.Comic.eBook-BitBook", false)]
        [TestCase("One.Peace.Ebooks-Multi.Mind.Mayhem.Vol.07.2023.Hybrid.Comic.eBook-BitBook", false)]
        [TestCase("Image.Comics-Excellence.Vol.02.The.Present.Tense.2022.Hybrid.Comic.eBook-BitBook", false)]
        [TestCase("Series.Title.Ch.001.Hybrid.SD.480i-FraMeSToR", false)]
        [TestCase("Series.Title.Ch.005.480p.Hybrid-HiSD", false)]
        [TestCase("Series.Title.Ch.005.576p.Hybrid-HiSD", false)]
        [TestCase("[Doki] Series Title - 02 (548x480 Hybrid) [95360783]", false)]
        [TestCase("Series Title (Hybrid)(640x480) (BATCH 1) (1-13)", false)]
        public void should_parse_hybrid_lq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridLQ, proper);
        }

        [TestCase("[Aquila] Frieren - Ch.138 (Hybrid HD)[FFF]", false)]
        [TestCase("[Aquila] Dandadan Ch.148 [HY 720p Hybrid][043EA407]", false)]
        [TestCase("[Aquila] Choujin X v07 Ch.059.1 [Hybrid 720p][B7EEE164]", false)]
        [TestCase("[Aquila] Mao Ch.229 [HB HD Hybrid][0BB96AD8]", false)]
        [TestCase("[iNTENSiTY] Blue Box Ch.172 720p Hybrid", false)]
        [TestCase("MANGA.Ch.001-006.DUAL.720p.HyBriD-Aquila", false)]
        [TestCase("Series - Ch.003 - Come Fly With Me - 720p Hybrid.cbz", false)]
        [TestCase("Series.Ch.002.Chained.[Hybrid720p].cbz", false)]
        [TestCase("[FFF] DATE A Series Dev - 01 [Hybrid][720p][0601BED4]", false)]
        [TestCase("[coldhell] Series v3 [Hybrid720p][03192D4C]", false)]
        [TestCase("[RandomRemux] Series - 01 [720p Hybrid][043EA407].cbz", false)]
        [TestCase("[Kaylith] Series Friends Specials - 01 [Hybrid 720p][B7EEE164].cbz", false)]
        [TestCase("[Elysium]Lucky.Series.01(Hybrid.720p)[0BB96AD8].cbz", false)]
        [TestCase("Series.Title.Ch.007.RERIP.720p.Hybrid-DEMAND", true)]
        [TestCase("Series.Title.ITA.720p.Hybrid-NovaRip", false)]
        [TestCase("Series.Hunter.Vol.02.720p.Hybrid.Repack-SiCFoI", true)]
        [TestCase("The.One.Hand.and.The.Six.Fingers.T05.2025.FRENCH.HYBRiD.COMiC.eBook-TONER", false)]
        [TestCase("MANGA.Ch.001-006.DUAL.Hybrid.Repack-danke-Empire", true)]
        public void should_parse_hybrid_mq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridMQ, proper);
        }

        [TestCase("[Aquila] Frieren - Ch.147 (Hybrid FHD)[FFF]", false)]
        [TestCase("[Aquila] Gachiakuta Ch.100 [Hybrid 1080p][5A45EABE]", false)]
        [TestCase("[Aquila] Kagurabachi - 057 [Hybrid 1080p][429FD8C7]", false)]
        [TestCase("[Aquila] Sakamoto Days Ch.181 (Hybrid FHD) [7AE12174]", false)]
        [TestCase("Undead Unluck Ch.239 (1080p Hybrid FHD)", false)]
        [TestCase("Series - Ch.003 - Come Fly With Me - 1080p Hybrid.cbz", false)]
        [TestCase("Series.Ch.002.Chained.[Hybrid1080p].cbz", false)]
        [TestCase("[FFF] Series no Muromi-san - 10 [Hybrid][1080p][0C4091AF]", false)]
        [TestCase("[coldhell] Series v2 [Hybrid1080p][5A45EABE].cbz", false)]
        [TestCase("[Kaylith] Series Friends Specials - 01 [Hybrid 1080p][429FD8C7].cbz", false)]
        [TestCase("[Zurako] Log Series - 01 - The Title (Hybrid 1080p) [7AE12174].cbz", false)]
        [TestCase("MANGA.Ch.001-006.1080p.Hybrid-danke-Empire", false)]
        [TestCase("[Coalgirls]_Series!!_01_(1920x1080_Hybrid)_[8370CB8F].cbz", false)]
        [TestCase("Series Away(2001) Hybrid Repack FHD.cbz", true)]
        [TestCase("Fall.Of.The.Release.Groups.Ch.013.1080p.Hybrid-AVCDVD", false)]
        [TestCase("Series.Title.2011.1080p.Hybrid.Repack-CtrlHD.cbz", true)]
        public void should_parse_hybrid_hq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridHQ, proper);
        }

        [TestCase("[Aquila] Blue Lock - Ch.264 [Hybrid UHD]", false)]
        [TestCase("[Aquila] Dandadan Ch.148 [4K Hybrid]", false)]
        [TestCase("[Aquila] Dark Gathering v17 (2160p Hybrid UHD)", false)]
        [TestCase("Series.Title.Ch.013.4K.UHD.Hybrid", false)]
        [TestCase("Series.Title.Ch.013.UHD.4K.Hybrid", false)]
        [TestCase("[DameDesuYo] Series Bundle - Part 1 (Hybrid 4K)", false)]
        [TestCase("Series.Title.2014.2160p.UHD.Hybrid-IAMABLE.cbz", false)]
        [TestCase("Series.Title.Ch.001.2160p.Hybrid-Markll", false)]
        public void should_parse_hybrid_uhq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridUHQ, proper);
        }

        [TestCase("[Marika-Empire] Frieren - Ch.147 (Digital SD)", false)]
        [TestCase("Series Title (2024) (Digital) (1r0n)", false)]
        [TestCase("Dandadan v01-17 + 148-224 (2022-2026) (Digital) (1r0n)", false)]
        [TestCase("Series.Title.Ch.001.Digital.SD-Zone-Empire", false)]
        [TestCase("Doom_s_Division_v01__2026___digital___Marika-Empire_", false)]
        [TestCase("[sandoe41] Monster Musume Vol. 01 (Digital) (DigitalSeriesFan)", false)]
        [TestCase("Blue Lock 265 (2024) (Digital) (danke-Empire)", false)]
        [TestCase("Capes_004__2026___Digital___Zone-Empire_", false)]
        [TestCase("Astro Baby v01-04 + 036-043 (2025-2026) (Digital) (1r0n)", false)]
        [TestCase("Jujutsu Kaisen v00-29 + 264-271 (2021-2026) (Digital) (1r0n)", false)]
        [TestCase("Old Knight in the Frontier - Bard Roehn v01-12 (Digital-Compilation) (danke-Empire, Rillant, Aquila)", false)]
        [TestCase("[Unpaid Ferryman] Gamaran: Shura v01-31 (2022-2025) (Digital) (danke-Empire, Kaos, Rillant)", false)]
        [TestCase("The Fledgling Demon Lord's Starter Shop 001-028 (Digital) (Aquila)", false)]
        [TestCase("Synthetics_Volume_One_02__of_04___2025___digital___Son_of_Ultron-Empire_", false)]
        [TestCase("Ultimate_X-Men_By_Peach_Momoko_v03__2026___digital___Marika-Empire_", false)]
        public void should_parse_digital_lq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalLQ, proper);
        }

        [TestCase("[Kileko-Empire] Dandadan - Ch.148 [Digital HD]", false)]
        [TestCase("[Marika-Empire] Frieren - Ch.147 (Digital HD 720p)", false)]
        [TestCase("Gargoyles_Winter_Special_2025_001__2025___One_Shot___Digital-HD___LeDuch_", false)]
        [TestCase("Fire_and_Ice_-_Nekron__2025___One-Shot___Digital-HD___LeDuch_", false)]
        [TestCase("Aggie__2025___One_Shot___AWA_Studios___Digital-HD___webp___LeDuch_", false)]
        [TestCase("Gargoyles_Winter_Special_2025_001__2025___One_Shot___Dynamite_Entertainment___Digital-HD___webp___LeDuch_", false)]
        [TestCase("Series.Title.Ch.001.Digital.HD-Salem-Empire", false)]
        [TestCase("Uncle_Scrooge_005__Legacy_465__-_First_Aiders_of_Dawson__2026___2_covers___digital-HD___Salem-Empire_", false)]
        public void should_parse_digital_mq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[Marika-Empire] Frieren - Ch.147 (Digital FHD)", false)]
        [TestCase("[Son_of_Ultron-Empire] Blue Box - Ch.228 Digital.FHD.1080p", false)]
        [TestCase("[Kileko-Empire] Sakamoto Days - Ch.243 (Digital 1080p)", false)]
        [TestCase("[Marika-Empire] Jujutsu Kaisen - Ch.271 (Digital FHD)", false)]
        [TestCase("[Kileko-Empire] Dandadan - Ch.148 [Digital FHD]", false)]
        [TestCase("Series.Title.Ch.008.Digital.1080p-FraMeSToR", false)]
        [TestCase("Series.Title.2x11.Digital.FHD.1080p.ITA", false)]
        [TestCase("Series.Title.Ch.001.1080p.Digital-FraMeSToR", false)]
        [TestCase("Series Title Volume 2 (Digital 1080p) [Netaro]", false)]
        [TestCase("[Vodes] Series Title (2020) [Digital 1080p]", false)]
        [TestCase("Series Title Vol.01 2018 1080p Digital-ZR-", false)]
        [TestCase("Series.Title.Vol.01.2018.1080p.Digital-ZR-", false)]
        [TestCase("Series!!! on ICE - Ch.012[JP Digital FHD]", false)]
        [TestCase("Series.Title.Ch.008.Digital.FHD.1080p-FraMeSToR", false)]
        [TestCase("Series.Title.Ch.008.Digital.HQ.1080p-FraMeSToR", false)]
        public void should_parse_digital_hq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalHQ, proper);
        }

        [TestCase("[Marika-Empire] Sakamoto Days Ch.243 Digital.UHD.2160p", false)]
        [TestCase("[Kileko-Empire] Blue Lock Ch.264 [Digital UHD]", false)]
        [TestCase("[Kileko-Empire] Dandadan - Ch.148 [Digital 2160p]", false)]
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

        [TestCase("[Marika-Empire] Series Title Ch.001 (Digital Vector)", false)]
        [TestCase("Series.Title.Ch.012.Digital.Vector-Empire", false)]
        [TestCase("Series Title Vol.03 (Digital Vector) (danke-Empire)", false)]
        [TestCase("[LuCaZ] Series Title - 042 [Digital Vector][SVG]", false)]
        [TestCase("Series.Title.Vol.05.Vector.Digital-BitBook", false)]
        public void should_parse_digital_vector_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalVector, proper);
        }

        [TestCase("[SeriesDex] Frieren - Ch.147 (WebRip CAM)", false)]
        [TestCase("Series.Title.Ch.010.WebRip.CAM-Puffin", false)]
        [TestCase("Series.Title.Ch.014.WEBRip.Cam-SEA", false)]
        [TestCase("[SeriesDex] Dark Gathering - Ch.001 (CAM WebRip)", false)]
        [TestCase("Series.Title.Ch.004.ITA.WEBRip.CAM-NovaRip", false)]
        public void should_parse_webrip_elq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipELQ, proper);
        }

        [TestCase("Dandadan Ch.001 WEBMux SD", false)]
        [TestCase("[SeriesDex] Frieren - Ch.147 (480p WebRip)", false)]
        [TestCase("Insomniacs After School Ch.001 MD SD", false)]
        [TestCase("Series.Title.Ch.010.480p.WEBRip-Puffin", false)]
        [TestCase("Series.Title.Ch.014.480p.WEBRip-SEA", false)]
        [TestCase("Series.Title.Ch.004.ITA.WEBMux-NovaRip", false)]
        [TestCase("Series.Title.Ch.001.WEBRip.SD-SeriesDex", false)]
        [TestCase("[SeriesDex] Series Title - 004 [WebRip SD][48CE2D0F]", false)]
        public void should_parse_webrip_lq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipLQ, proper);
        }

        [TestCase("Dandadan Ch.001 WEBMux HD", false)]
        [TestCase("[SeriesDex] Dark Gathering - Ch.001 (720p WebRip)", false)]
        [TestCase("Frieren Ch.147 MD HD", false)]
        [TestCase("Insomniacs After School Ch.001 WEBMux 720p", false)]
        [TestCase("Series.Title.Ch.001.720p.WEBRip-NFRiP", false)]
        [TestCase("Series.Title.Ch.007.720p.WEBRip-NTb", false)]
        [TestCase("Series.Title.Ch.001.720p.WEBRip-SeriesDex", false)]
        [TestCase("Series.Title.Ch.004.ITA.720p.WEBMux-NovaRip", false)]
        public void should_parse_webrip_mq_quality(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipLQ, proper);
        }

        [TestCase("[SeriesDex] Gachiakuta - Ch.100 (1080p WebRip FHD)", false)]
        [TestCase("Dandadan Ch.001 WEBMux FHD", false)]
        [TestCase("Frieren Ch.147 MD FHD", false)]
        [TestCase("[SeriesDex] Undead Unluck - Ch.239 (WebRip 1080p FHD)", false)]
        [TestCase("Series.Title.Ch.001.iNTERNAL.1080p.WEBRip-QRUS", false)]
        [TestCase("Series.Title.Ch.020.1080p.WEBRip-ViSUM", false)]
        [TestCase("Series.Title.Ch.009.1080p.WEBRip-ViSUM", false)]
        [TestCase("Series Title 42 Ch.013 WEB-RIP 1080p 2019", false)]
        [TestCase("Series.Title.Ch.004.ITA.1080p.WEBMux-NovaRip", false)]
        [TestCase("Series.Title.Vol.01.1080p.WEB-Rip-Telly", false)]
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
        [TestCase("[ScanGroup] 呪術廻戦 Ch.271 (640x480) [スキャン]", false)]
        [TestCase("[스캔팀] 원피스 Ch.1120 (848x480) [스캔]", false)]
        [TestCase("[ScanGroup] Series Title Ch.001 (1280x720) [Scan]", false)]
        public void should_parse_scan_eql_from_wxh_height_measured(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanELQ, proper);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (764x1200) [Scan]", false)]
        [TestCase("[ScanGroup] Series Title Vol.05 (800x1280) [Scan]", false)]
        [TestCase("[翻訳組] 呪術廻戦 Vol.29 (800x1200) [スキャン]", false)]
        [TestCase("[스캔팀] 원피스 Vol.108 (800x1280) [스캔]", false)]
        [TestCase("[ทีมแปล] วันพีซ Vol.108 (764x1200) [สแกน]", false)]
        [TestCase("[扫描组] 咒术回战 Vol.29 (800x1200) [扫描]", false)]
        [TestCase("[ScanGroup] Series Title Ch.001 (1920x1080) [Scan]", false)]
        public void should_parse_scan_lq_from_wxh_height_measured(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanLQ, proper);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (1200x1800) [Scan]", false)]
        [TestCase("[翻訳組] ドラゴンボール超 Vol.21 (1200x1800) [スキャン]", false)]
        [TestCase("[스캔팀] 원피스 Vol.108 (1200x1800) [스캔]", false)]
        [TestCase("[สแกนไทย] วันพีซ Vol.108 (1200x1800) [สแกน]", false)]
        [TestCase("[扫描组] 咒术回战 Vol.29 (1200x1800) [扫描]", false)]
        [TestCase("[ScanGroup] Series Title Ch.001 (3840x2160) [Scan]", false)]
        public void should_parse_scan_mq_from_wxh_height_measured(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[ScanGroup] Series Title Vol.05 (1600x2400) [Retail]", false)]
        [TestCase("[翻訳組] 呪術廻戦 Vol.29 (1600x2400) [公式版]", false)]
        [TestCase("[스캔팀] Solo Leveling Vol.14 (1600x2400) [리테일]", false)]
        [TestCase("[ทีมแปล] นารูโตะ Vol.72 (1600x2400) [ขายปลีก]", false)]
        [TestCase("[扫图组] 海贼王 Vol.108 (1600x2400) [正版]", false)]
        public void should_parse_retail_hq_from_wxh_height_measured(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailHQ, proper);
        }

        [TestCase("[ScanGroup] Series Title Vol.01 (2480x3508) [Master]", false)]
        [TestCase("[翻訳組] ナルト Vol.72 (2480x3508) [マスター]", false)]
        [TestCase("[한국팀] 원피스 Vol.108 (2480x3508) [마스터]", false)]
        [TestCase("[TH-Scans] วันพีซ Vol.108 (2480x3508) [มาสเตอร์]", false)]
        [TestCase("[翻译组] 海贼王 Vol.108 (2480x3508) [原版]", false)]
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

        [TestCase("[WebGroup] 신의 탑 Ch.600 (800x5000) [WebRip]", false)]
        [TestCase("[SeriesDex] Tower of God Ch.600 (800x5000) [WebRip]", false)]
        [TestCase("[ทีมแปล] Manhwa Title Ch.001 (800x4000) [เว็บริป]", false)]
        public void should_parse_webrip_lq_from_webtoon_strip(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipLQ, proper);
        }

        [TestCase("[WebGroup] 나 혼자만 레벨업 Ch.200 (1200x4000) [WebRip]", false)]
        [TestCase("[SeriesDex] Solo Leveling Ch.200 (1200x4000) [WebRip]", false)]
        public void should_parse_webrip_mq_from_webtoon_strip(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, proper);
        }

        [TestCase("[WebGroup] Manhwa Title Ch.001 (1800x6000) [Digital]", false)]
        public void should_parse_digital_hq_from_webtoon_strip(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalHQ, proper);
        }

        [TestCase("[翻訳組] 呪術廻戦 Vol.29 Ch.271 (デジタル)", false)]
        [TestCase("[翻訳組] ナルト Vol.72 (デジタル SD)", false)]
        public void should_parse_japanese_digital_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalLQ, proper);
        }

        [TestCase("[スキャン組] ナルト Vol.72 (デジタル HD)", false)]
        [TestCase("ワンピース Vol.108 デジタル 720p (danke-Empire)", false)]
        [TestCase("ワンピース Vol.108 デジタル 1080p (danke-Empire)", false)]
        public void should_parse_japanese_digital_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[翻訳組] 鬼滅の刃 Vol.23 (デジタル FHD)", false)]
        public void should_parse_japanese_digital_hq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalHQ, proper);
        }

        [TestCase("[翻訳組] ジョジョ Vol.01 (デジタル UHD)", false)]
        [TestCase("ワンピース Vol.108 デジタル 2160p (danke-Empire)", false)]
        public void should_parse_japanese_digital_uhq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalUHQ, proper);
        }

        [TestCase("[スキャン組] 進撃の巨人 Vol.34 (スキャン SD)", false)]
        public void should_parse_japanese_scan_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanLQ, proper);
        }

        [TestCase("[スキャン組] 進撃の巨人 Vol.34 (スキャン HD)", false)]
        [TestCase("[スキャン] チェンソーマン Vol.17 スキャン 720p", false)]
        [TestCase("[スキャン] チェンソーマン Vol.17 スキャン 1080p", false)]
        public void should_parse_japanese_scan_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("鬼滅の刃 Vol.23 スキャン FHD (ScanGroup)", false)]
        public void should_parse_japanese_scan_hq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanHQ, proper);
        }

        [TestCase("[スキャン組] ワンピース Vol.108 (スキャン UHD)", false)]
        [TestCase("進撃の巨人 Vol.34 スキャン 2160p (ScanGroup)", false)]
        public void should_parse_japanese_scan_uhq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanUHQ, proper);
        }

        [TestCase("[翻訳組] ドラゴンボール超 Vol.21 (公式版 SD)", false)]
        public void should_parse_japanese_retail_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailLQ, proper);
        }

        [TestCase("[翻訳組] ドラゴンボール超 Vol.21 (公式版 HD)", false)]
        [TestCase("[グループ] SPY×FAMILY Vol.13 (公式版 720p)", false)]
        [TestCase("[グループ] SPY×FAMILY Vol.13 (公式版 1080p)", false)]
        public void should_parse_japanese_retail_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailMQ, proper);
        }

        [TestCase("ジョジョの奇妙な冒険 Vol.01 公式版 FHD (ScanGroup)", false)]
        public void should_parse_japanese_retail_hq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailHQ, proper);
        }

        [TestCase("[翻訳組] ワンピース Vol.108 (公式版 UHD)", false)]
        [TestCase("ナルト Vol.72 公式版 4K (ScanGroup)", false)]
        public void should_parse_japanese_retail_uhq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailUHQ, proper);
        }

        [TestCase("[グループ] ハンター×ハンター Vol.37 (ハイブリッド HD)", false)]
        [TestCase("ブリーチ Vol.74 ハイブリッド 1080p (ScanGroup)", false)]
        public void should_parse_japanese_hybrid_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridMQ, proper);
        }

        [TestCase("ブリーチ Vol.74 ハイブリッド FHD (ScanGroup)", false)]
        public void should_parse_japanese_hybrid_hq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridHQ, proper);
        }

        [TestCase("[グループ] ナルト Vol.72 (マスター)", false)]
        [TestCase("進撃の巨人 Vol.34 マスター 2160p (ScanGroup)", false)]
        public void should_parse_japanese_master(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.Master, proper);
        }

        [TestCase("[グループ] ワンピース Vol.108 (ウェブリップ SD)", false)]
        public void should_parse_japanese_webrip_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipLQ, proper);
        }

        [TestCase("[グループ] ワンピース Vol.108 (ウェブリップ HD)", false)]
        public void should_parse_japanese_webrip_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, proper);
        }

        [TestCase("[翻译组] 火影忍者 Vol.72 (数字版)", false)]
        public void should_parse_chinese_digital_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalLQ, proper);
        }

        [TestCase("[扫图组] 海贼王 Vol.108 (数字版 HD)", false)]
        [TestCase("[中文组] 黑色四叶草 Vol.35 (數位版 HD)", false)]
        public void should_parse_chinese_digital_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[扫描组] 咒术回战 Vol.29 (扫描 SD)", false)]
        public void should_parse_chinese_scan_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanLQ, proper);
        }

        [TestCase("[扫描组] 咒术回战 Vol.29 (扫描 HD)", false)]
        [TestCase("[扫图组] 猎人 Vol.37 (掃描 720p)", false)]
        public void should_parse_chinese_scan_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[翻译组] 龙珠超 Vol.21 (正版 HD)", false)]
        public void should_parse_chinese_retail_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailMQ, proper);
        }

        [TestCase("[扫图组] 海贼王 Vol.108 (混合版 HD)", false)]
        public void should_parse_chinese_hybrid_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridMQ, proper);
        }

        [TestCase("[翻译组] 灌篮高手 Vol.31 (原版 2160p)", false)]
        [TestCase("海贼王 Vol.108 原版 (ScanCN)", false)]
        public void should_parse_chinese_master(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.Master, proper);
        }

        [TestCase("[翻译组] 咒术回战 Vol.29 (网络版 HD)", false)]
        public void should_parse_chinese_webrip_md(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, proper);
        }

        [TestCase("[한국팀] 갓 오브 하이스쿨 Vol.10 (디지털)", false)]
        public void should_parse_korean_digital_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalLQ, proper);
        }

        [TestCase("[스캔팀] 나 혼자만 레벨업 Vol.14 (디지털 HD)", false)]
        public void should_parse_korean_digital_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[스캔팀] 원피스 Vol.108 (스캔 HD)", false)]
        public void should_parse_korean_scan_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[스캔팀] 드래곤볼 슈퍼 Vol.21 (리테일 HD)", false)]
        public void should_parse_korean_retail_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailMQ, proper);
        }

        [TestCase("[스캔팀] 주술회전 Vol.29 (하이브리드 HD)", false)]
        public void should_parse_korean_hybrid_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridMQ, proper);
        }

        [TestCase("[한국팀] 원피스 Vol.108 (마스터 2160p)", false)]
        [TestCase("나루토 Vol.72 마스터 (KR-Scans)", false)]
        public void should_parse_korean_master(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.Master, proper);
        }

        [TestCase("[스캔팀] 블리치 Vol.74 (웹립 HD)", false)]
        public void should_parse_korean_webrip_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, proper);
        }

        [TestCase("[ทีมแปล] วันพีซ Vol.108 (ดิจิทัล)", false)]
        public void should_parse_thai_digital_lq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalLQ, proper);
        }

        [TestCase("[ทีมแปล] วันพีซ Vol.108 (ดิจิทัล HD)", false)]
        public void should_parse_thai_digital_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[สแกนไทย] จูจุตสึไคเซ็น Vol.29 (สแกน HD)", false)]
        public void should_parse_thai_scan_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[ทีมแปล] นารูโตะ Vol.72 (ขายปลีก HD)", false)]
        public void should_parse_thai_retail_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailMQ, proper);
        }

        [TestCase("[ทีมแปล] วันพีซ Vol.108 (ไฮบริด HD)", false)]
        public void should_parse_thai_hybrid_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.HybridMQ, proper);
        }

        [TestCase("[TH-Scans] วันพีซ Vol.108 (มาสเตอร์ 2160p)", false)]
        [TestCase("นารูโตะ Vol.72 มาสเตอร์ (ThaiScans)", false)]
        public void should_parse_thai_master(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.Master, proper);
        }

        [TestCase("[ทีมแปล] ดาบพิฆาตอสูร Vol.23 (เว็บริป HD)", false)]
        public void should_parse_thai_webrip_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.WebRipMQ, proper);
        }

        [TestCase("Series.Title.Bd.39.Einzelhandel.HQ.Comic.eBook-ScanGroup", false)]
        [TestCase("[ScanDE] Attack on Titan Band 34 (Einzelhandel HD)", false)]
        public void should_parse_german_retail_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.RetailHQ, proper);
        }

        [TestCase("[Glenat] Dragon Ball Super T21 (Numérique HD)", false)]
        public void should_parse_french_digital_hq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("[TeamFR] My Hero Academia T39 (Numérisation MD)", false)]
        [TestCase("[TeamFR] My Hero Academia T39 (Numérisation MQ)", false)]
        public void should_parse_french_scan_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.ScanMQ, proper);
        }

        [TestCase("[StarComics] Dragon Ball Super Vol.21 (Digitale HD)", false)]
        public void should_parse_italian_digital_mq(string title, bool proper)
        {
            ParseAndVerifyQuality(title, Quality.DigitalMQ, proper);
        }

        [TestCase("Dandadan.Ch.001", false)]
        [TestCase("Frieren - Ch.147", false)]
        [TestCase("Sakamoto.Days.Ch.243", false)]
        [TestCase("Series.Title.Ch.031", false)]
        [TestCase("Series Title - 11x11 - Title", false)]
        [TestCase("One Piece 656 [SeriesStream & Binktopia].zip", false)]
        [TestCase("FANTASTIC FOUR SEASON ONE", false)]
        [TestCase("SPIDER-MAN - ONE MORE DAY SAGA", false)]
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
        [TestCase("Series.Title.Ch.001.Master")]
        [TestCase("Series.Title.Ch.001.Hybrid.720p")]
        [TestCase("Series.Title.Ch.001.Hybrid.1080p")]
        [TestCase("Series.Title.Ch.001.Hybrid.2160p")]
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
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Extension);
        }

        [TestCase("Series.Title.Ch.002.1080p.cbz")]
        [TestCase("Series - Ch.001.720p.cbz")]
        public void should_parse_resolution_from_name_and_source_from_extension(string title)
        {
            var result = QualityParser.ParseQuality(title);
            result.SourceDetectionSource.Should().Be(QualityDetectionSource.Extension);
            result.ResolutionDetectionSource.Should().Be(QualityDetectionSource.Name);
        }

        [TestCase("Series Title Ch.243 REPACK 720p Scan HD-aAF", true, 2)]
        [TestCase("Sakamoto.Days.Ch.243.REPACK.720p.Scan.HD-aAF", true, 2)]
        [TestCase("Series Title.Ch.243.REPACK2.720p.Scan.HD-aAF", true, 3)]
        [TestCase("Sakamoto.Days.Ch.243.PROPER.720p.Scan.HD-aAF", false, 2)]
        [TestCase("Series Title.Ch.147.RERIP.Hybrid.HD.720p-DEMAND", true, 2)]
        [TestCase("Frieren.Ch.147.RERIP2.Hybrid.HD.720p-DEMAND", true, 3)]
        public void should_be_able_to_parse_repack(string title, bool isRepack, int version)
        {
            var result = QualityParser.ParseQuality(title);
            result.Revision.Version.Should().Be(version);
            result.Revision.IsRepack.Should().Be(isRepack);
        }

        [TestCase("[Aquila] Series TITLE - Ch.147 [Retail FHD v2]", 2)]
        public void should_be_able_to_parse_sequential_version(string title, int version)
        {
            var result = QualityParser.ParseQuality(title);
            result.Revision.Version.Should().Be(version);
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
