using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class UnicodeReleaseParserFixture : CoreTest
    {
        [TestCase("【喵萌奶茶屋】★10月新番★[哥布林杀手/Sequential Series Title][12END][Scan.FHD][繁体][招募翻译校对]", "Sequential Series Title", "喵萌奶茶屋", 12)]
        [TestCase("[桜都字幕组][盾之勇者成名录/Sequential Series Title][01][BIG5][Scan.HD]", "Sequential Series Title", "桜都字幕组", 1)]
        [TestCase("[YMDR][輝夜姬想讓人告白～天才們的戀愛頭腦戰～][Sequential Series Title][2019][02][Scan.FHD][JAP][BIG5][CBZ][繁中]", "Sequential Series Title", "YMDR", 2)]
        [TestCase("【DHR百合組】[天使降臨到我身邊！_Sequential Series Title][05][繁體][Digital.FHD][CBZ]", "Sequential Series Title", "DHR百合組", 5)]
        [TestCase("【傲娇零&自由字幕组】[刀剑神域III UnderWorld/ Sequential Series Title ][17][Scan.UHD][外挂GB/BIG5][Digital][CBZ]", "Sequential Series Title", "傲娇零&自由字幕组", 17)]
        [TestCase("【悠哈璃羽字幕社＆拉斯观测组】[刀剑神域Alicization _ Sequential Series Title ][17][Scan.FHD][CHS]", "Sequential Series Title", "悠哈璃羽字幕社＆拉斯观测组", 17)]
        [TestCase("【极影字幕社】 ★04月新番 【巴哈姆特之怒 Virgin Soul】【Sequential Series Title】【24】 【END】GB CBZ Scan.HD", "Sequential Series Title", "极影字幕社", 24)]
        [TestCase("[愛戀&漫貓字幕组][10月新番][關於我轉生後成爲史萊姆那件事][18][Scan.HD][BIG5][CBZ]", "關於我轉生後成爲史萊姆那件事", "愛戀&漫貓字幕组", 18)]
        [TestCase("【咕咕茶字幕組】★1月新番[天使降臨到了我身邊! / Sequential Series Title!][04][Scan.FHD][繁體][CBZ]", "Sequential Series Title!", "咕咕茶字幕組", 4)]
        [TestCase("【千夏字幕组】【天使降临到了我身边！_Sequential Series Title】[第05话][Scan.FHD][简繁外挂]", "Sequential Series Title", "千夏字幕组", 5)]
        [TestCase("[星空字幕组] 剃须。然后捡到女高中生。 / Sequential Series Title [05][Scan.FHD][简日内嵌]", "Sequential Series Title", "星空字幕组", 5)]
        [TestCase("【DHR动研字幕组】[多田君不恋爱_Sequential Series Title][13完][繁体][Scan.HD][CBZ]", "Sequential Series Title", "DHR动研字幕组", 13)]
        [TestCase("【动漫国字幕组】★01月新番[Sequential Series Title～！][01][Scan.FHD][简体][CBZ]", "Sequential Series Title～！", "动漫国字幕组", 1)]
        [TestCase("[风车字幕组][名侦探柯南][857][米花町反复变化之谜（前篇）][简体][CBZ][Scan.FHD]", "名侦探柯南", "风车字幕组", 857)]
        [TestCase("[风车字幕组][名侦探柯南][857集][米花町反复变化之谜（前篇）][简体][CBZ][Scan.FHD]", "名侦探柯南", "风车字幕组", 857)]
        [TestCase("【喵萌奶茶屋】★10月新番★[后宫之乌/后宫の乌/Series Title][07][Scan.FHD][简日双语][招募翻译校对]", "Series Title", "喵萌奶茶屋", 7)]
        public void should_parse_chinese_sequential_releases(string postTitle, string title, string subgroup, int absoluteChapterNumber)
        {
            postTitle = XmlCleaner.ReplaceUnicode(postTitle);

            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ReleaseGroup.Should().Be(subgroup);
            result.AbsoluteChapterNumbers.Single().Should().Be(absoluteChapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("[Lilith-Raws] 在地下城尋求邂逅是否搞錯了什麼 / Sequential-Series Title S04 - 12 [Baha][Digital][Scan.FHD][CHT][CBZ]", "Sequential-Series Title", "Lilith-Raws", 12)]
        [TestCase("[Lilith-Raws] 魔王學院的不適任者 / Sequential-Series Title S02 - 01 [Baha][Digital][Scan.FHD][CHT][CBZ]", "Sequential-Series Title", "Lilith-Raws", 1)]
        [TestCase("[Lilith-Raws x WitEx.io] 盾之勇者成名录 / Sequential-Series Title S02 - 03 [Baha][Digital][Scan.FHD][CHT][CBZ] [557.3MB]", "Sequential-Series Title", "Lilith-Raws x WitEx.io", 3)]
        [TestCase("[SweetSub&LoliHouse] 来自深渊 烈日黄金乡 / Sequential-Series Title S2 - 07 [Scan.FHD][简繁日内封字幕]", "Sequential-Series Title S2", "SweetSub&LoliHouse", 7)]
        [TestCase("[LoliHouse] Love Live! 虹咲学园学园偶像同好会 第二季 / Sequential-Series Title S2 - 10 [Scan.FHD][简繁内封字幕]", "Sequential-Series Title S2", "LoliHouse", 10)]
        [TestCase("[澄空学园&雪飘工作室&LoliHouse] 辉夜大小姐想让我告白 第三季 / Sequential-Series Title S3 - 06 [Scan.FHD][简繁内封字幕]", "Sequential-Series Title S3", "澄空学园&雪飘工作室&LoliHouse", 6)]
        [TestCase("[诸神字幕组][致不灭的你 第二季][Sequential-Series Title S2][10][简繁日语字幕][Scan.FHD][CBZ]", "Sequential-Series Title S2", "诸神字幕组", 10)]
        [TestCase("[NC-Raws] 魔王学院的不适任者～史上最强的魔王始祖，转生就读子孙们的学校～第二季 / Sequential-Series Title S2 - 01 (Baha 1920x1080 CBZ)", "Sequential-Series Title S2", "NC-Raws", 1)]
        [TestCase("[Lilith-Raws] Sequential-Series Title S02 - 11 [Baha][Digital][Scan.FHD][CHT][CBZ].cbz", "Sequential-Series Title", "Lilith-Raws", 11)]
        [TestCase("[天月搬运组] 不要欺负我，长瀞同学 2nd Attack / Sequential-Series Title S02 - 01 [Scan.FHD][简繁日外挂]", "Sequential-Series Title", "天月搬运组", 1)]
        [TestCase("[Skymoon-Raws] 怕痛的我，把防御力点满就对了 第二季 / Sequential-Series Title S02 - 01 [ViuTV][Digital][Scan.FHD][繁体外挂][CBZ](正式版本) ", "Sequential-Series Title", "Skymoon-Raws", 1)]
        [TestCase("[Skymoon-Raws] Sequential-Series Title S02 - 01 [ViuTV][CHT][Digital][Scan.FHD][CBZ]", "Sequential-Series Title", "Skymoon-Raws", 1)]
        [TestCase("[orion origin] Sequential-Series Title S02[07][Scan.FHD][CHS][ENG＆JPN stidio]", "Sequential-Series Title", "orion origin", 7)]
        [TestCase("[UHA-WINGS][Sequential-Series Title S02][01][Scan.FHD][CHT].cbz", "Sequential-Series Title", "UHA-WINGS", 1)]
        [TestCase("[Suzuya Raws] 腼腆英雄 东京夺还篇 / Series 2nd Volume - 01 [Digital Scan.FHD][Multi-Subs]", "Series 2nd Volume", "Suzuya Raws", 1)]
        [TestCase("[ANi] SERIES / SERIES 靦腆英雄 - 11 [Scan.FHD][Baha][Digital][CHT][CBZ]", "SERIES", "ANi", 11)]
        [TestCase("[Q] 全职高手 第3季 / Series S3 - 09 (Scan.FHD Retail Multi-Sub)", "Series S3", "Q", 9)]
        [TestCase("[Q] 全职高手 第3季 | Series S3 - 09 (Scan.FHD Retail Multi-Sub)", "Series S3", "Q", 9)]
        public void should_parse_chinese_sequential_volume_chapter_releases(string postTitle, string title, string subgroup, int chapterNumber)
        {
            postTitle = XmlCleaner.ReplaceUnicode(postTitle);

            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ReleaseGroup.Should().Be(subgroup);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();

            if (result.VolumeNumbers.FirstOrDefault() > 0)
            {
                result.ChapterNumbers.Single().Should().Be(chapterNumber);
            }
            else
            {
                result.AbsoluteChapterNumbers.Single().Should().Be(chapterNumber);
            }
        }

        [TestCase("[喵萌奶茶屋&LoliHouse]玛娜利亚魔法学院/巴哈姆特之怒Sequential Series Title - 03 [Scan.FHD][简繁内封字幕]", "巴哈姆特之怒Sequential Series Title", "喵萌奶茶屋&LoliHouse", 3)]
        [TestCase("[悠哈璃羽字幕社&拉斯观测组&LoliHouse] 刀剑神域: Alicization / Sequential Series: Title - 17 [Scan.FHD][简繁内封字幕]", "Sequential Series: Title", "悠哈璃羽字幕社&拉斯观测组&LoliHouse", 17)]
        [TestCase("[ZERO字幕組]嫁給非人類·Sequential-Series Title[11][BIG5][Scan.FHD]", "Sequential-Series Title", "ZERO字幕組", 11)]
        [TestCase("[Lilith-Raws] 艾梅洛閣下 II 世事件簿 -魔眼蒐集列車 Grace note- / Sequential-Series Title - 04 [BiliBili][Digital][Scan.FHD][CHT][CBZ]", "Sequential-Series Title", "Lilith-Raws", 4)]
        [TestCase("[NC-Raws] 影宅 / Sequential-Series Title - 07 [B-Global][Digital][Scan.FHD][CHS_CHT_ENG_TH_SRT][CBZ]", "Sequential-Series Title", "NC-Raws", 7)]
        [TestCase("[NC-Raws] ANIME-SERIES TITLE－影宅－ / Sequential-Series Title - 07 [Baha][Digital][Scan.FHD][CHT][CBZ]", "Sequential-Series Title", "NC-Raws", 7)]
        [TestCase("[OPFans楓雪動漫][ANIME SERIES 海賊王][第1008話][典藏版][Scan.FHD][CBZ][簡繁]", "ANIME SERIES", "OPFans", 1008)]
        [TestCase("[Skymoon-Raws][Sequential Series 海賊王][1008][ViuTV][Scan][CHT][Scan.FHD][CBZ]", "Sequential Series", "Skymoon-Raws", 1008)]
        [TestCase("[银光字幕组][名侦探柯南·Series Title][871][信长四五〇事件][繁日][Scan.HD][CBZ]", "Series Title", "银光字幕组", 871)]
        public void should_parse_unbracketed_chinese_sequential_releases(string postTitle, string title, string subgroup, int absoluteChapterNumber)
        {
            postTitle = XmlCleaner.ReplaceUnicode(postTitle);

            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ReleaseGroup.Should().Be(subgroup);
            result.AbsoluteChapterNumbers.Single().Should().Be(absoluteChapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("[YMDR][慕留人 -火影忍者新時代-][Sequential Series Title-][2017][88-91][Scan.FHD][JAP][BIG5][CBZ][繁中]", "Sequential Series Title", "YMDR", new[] { 88, 89, 90, 91 })]
        [TestCase("[诸神字幕组][战栗杀机][ANIME SERIES TITLE][01-24完][简日双语字幕][Scan.HD][CBZ]", "ANIME SERIES TITLE", "诸神字幕组", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24 })]

        // [TestCase("[orion origin] Sequential-Series Title S02 [01-07] [Scan.FHD] [CHS] [ENG＆JPN stidio]", "Sequential-Series Title S2", "orion origin", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        // [TestCase("【漫貓&愛戀字幕組】[五等分的新娘/五等分的花嫁/五等分の花嫁][Sequential Series Title][01_03][BIG5][Scan.HD]", "Sequential Series Title", "漫貓&愛戀字幕組", new[] { 1, 2, 3 })]
        public void should_parse_chinese_multichapter_releases(string postTitle, string title, string subgroup, int[] absoluteChapterNumbers)
        {
            postTitle = XmlCleaner.ReplaceUnicode(postTitle);

            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ReleaseGroup.Should().Be(subgroup);
            result.AbsoluteChapterNumbers.Should().BeEquivalentTo(absoluteChapterNumbers);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("[GM-Team][国漫][斗罗大陆][Sequential Title][Douro Mainland][2019][215][Scan][GB][Scan.FHD]", "Sequential Title", 215)]
        [TestCase("[GM-Team][国漫][斗罗大陆][Sequential Title][Douro Mainland][2019][215 END][Scan][GB][Scan.FHD]", "Sequential Title", 215)]
        [TestCase("[GM-Team][国漫][斗罗大陆][Sequential Title][2019][215 Fin][Scan][GB][Scan.FHD]", "Sequential Title", 215)]
        [TestCase("[GM-Team][国漫][Sequential Title][Douro Mainland][2019][234][Scan][GB][Scan.FHD]", "Sequential Title", 234)]
        [TestCase("[GM-Team][国漫][Sequential Title][2019][234][Scan][GB][Scan.FHD]", "Sequential Title", 234)]
        [TestCase("[GM-Team][国漫][Sequential Title][2019][234 END][Scan][GB][Scan.FHD]", "Sequential Title", 234)]
        [TestCase("[GM-Team][国漫][Sequential Title][2019][234 Fin][Scan][GB][Scan.FHD]", "Sequential Title", 234)]
        public void should_parse_gm_team_releases_and_files(string postTitle, string title, int absoluteChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.AbsoluteChapterNumbers.Single().Should().Be(absoluteChapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
            result.ReleaseGroup.Should().Be("GM-Team");
        }

        [TestCase("[Subz] My Series - １５８ [Scan.FHD]", "My Series", 158)]
        public void should_parse_unicode_digits(string postTitle, string title, int absoluteChapterNumber)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().NotBeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEquivalentTo(new[] { absoluteChapterNumber });
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("ロザリオとバンパイアseason2　第０５巻.zip", "ロザリオとバンパイアseason2", 5, 5)]
        [TestCase("同棲レシピ  -　第０３巻.zip", "同棲レシピ", 3, 3)]
        [TestCase("(一般コミック) [武井宏之] シャーマンキング 第０１巻～第３２巻 (完結)", "シャーマンキング", 1, 32)]
        [TestCase("【田中芳樹】創竜伝 第０１巻～第０４巻 (一般txt小説).rar", "創竜伝", 1, 4)]
        [TestCase("[20231016][一般コミック][7e] 妹に婚約者を取られたら見知らぬ公爵様に求婚されました 第１巻 [ＦＬＯＳ ＣＯＭＩＣ][AVIF][DL版] - MangaRoo", "妹に婚約者を取られたら見知らぬ公爵様に求婚されました", 1, 1)]
        [TestCase("恋文と１３歳の女優 第03巻", "恋文と13歳の女優", 3, 3)]
        public void should_parse_full_width_volume_numbers(string postTitle, string title, int firstVolume, int lastVolume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(Enumerable.Range(firstVolume, lastVolume - firstVolume + 1));
        }

        [TestCase("[BeanSub][Sequential_Series_Title][01][GB][Scan.1080P][CBZ]", "Sequential Series Title", "BeanSub", 1)]
        public void should_parse_false_positive_chinese_sequential_releases(string postTitle, string title, string subgroup, int absoluteChapterNumber)
        {
            postTitle = XmlCleaner.ReplaceUnicode(postTitle);

            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ReleaseGroup.Should().Be(subgroup);
            result.AbsoluteChapterNumbers.Single().Should().Be(absoluteChapterNumber);
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("【漫画下载 www.MangaDL.com】当我飞奔向你[全24话][国语+简繁英字幕].Series.Towards.You.V01.2023.Scan.1080p.Digital-SeeWEB", "Series Towards You", "SeeWEB", 1)]
        public void should_parse_full_volume_releases(string postTitle, string title, string releaseGroup, int volume)
        {
            postTitle = XmlCleaner.ReplaceUnicode(postTitle);

            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.ReleaseGroup.Should().Be(releaseGroup);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.SeriesTitle.Should().Be(title);
            result.FullVolume.Should().BeTrue();
            result.VolumeNumbers.Should().Equal(volume);
        }

        [TestCase("【漫画下载 www.MangaDL.com】当我飞奔向你[第01-15话][国语配音+中文字幕].Series.Towards.You.V01.2023.Scan.UHD.Digital-BlackTV", "Series Towards You", "BlackTV", 1, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 })]
        public void should_parse_multi_chapter_release(string postTitle, string title, string releaseGroup, int volume, int[] chapters)
        {
            postTitle = XmlCleaner.ReplaceUnicode(postTitle);

            var result = Parser.Parser.ParseTitle(postTitle);
            result.VolumeNumbers.Should().Equal(volume);
            result.ChapterNumbers.Should().BeEquivalentTo(chapters);
            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }
    }
}
