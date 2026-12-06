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
        [TestCase("【喵萌奶茶屋】★10月新番★[系列标题/Series Title][12END][Scan.FHD][繁体][招募翻译校对]", "Series Title", "喵萌奶茶屋", 12)]
        [TestCase("[桜都字幕组][系列标题/Series Title][01][BIG5][Scan.HD]", "Series Title", "桜都字幕组", 1)]
        [TestCase("[YMDR][系列标题～章节标题～][Series Title][2019][02][Scan.FHD][JAP][BIG5][CBZ][繁中]", "Series Title", "YMDR", 2)]
        [TestCase("【DHR百合組】[系列标题！_Series Title][05][繁體][Digital.FHD][CBZ]", "Series Title", "DHR百合組", 5)]
        [TestCase("【傲娇零&自由字幕组】[系列标题III Alternate Title/ Series Title ][17][Scan.UHD][外挂GB/BIG5][Digital][CBZ]", "Series Title", "傲娇零&自由字幕组", 17)]
        [TestCase("【悠哈璃羽字幕社＆拉斯观测组】[系列标题Alternate Title _ Series Title ][17][Scan.FHD][CHS]", "Series Title", "悠哈璃羽字幕社＆拉斯观测组", 17)]
        [TestCase("【极影字幕社】 ★04月新番 【系列标题 Alternate Title】【Series Title】【24】 【END】GB CBZ Scan.HD", "Series Title", "极影字幕社", 24)]
        [TestCase("[愛戀&漫貓字幕组][10月新番][系列标题][18][Scan.HD][BIG5][CBZ]", "系列标题", "愛戀&漫貓字幕组", 18)]
        [TestCase("【咕咕茶字幕組】★1月新番[系列标题! / Series Title!][04][Scan.FHD][繁體][CBZ]", "Series Title!", "咕咕茶字幕組", 4)]
        [TestCase("【千夏字幕组】【系列标题！_Series Title】[第05话][Scan.FHD][简繁外挂]", "Series Title", "千夏字幕组", 5)]
        [TestCase("[星空字幕组] 系列标题。 / Series Title [05][Scan.FHD][简日内嵌]", "Series Title", "星空字幕组", 5)]
        [TestCase("【DHR动研字幕组】[系列标题_Series Title][13完][繁体][Scan.HD][CBZ]", "Series Title", "DHR动研字幕组", 13)]
        [TestCase("【动漫国字幕组】★01月新番[Series Title～！][01][Scan.FHD][简体][CBZ]", "Series Title～！", "动漫国字幕组", 1)]
        [TestCase("[风车字幕组][系列标题][857][章节标题（前篇）][简体][CBZ][Scan.FHD]", "系列标题", "风车字幕组", 857)]
        [TestCase("[风车字幕组][系列标题][857集][章节标题（前篇）][简体][CBZ][Scan.FHD]", "系列标题", "风车字幕组", 857)]
        [TestCase("【喵萌奶茶屋】★10月新番★[系列标题/系列の标题/Series Title][07][Scan.FHD][简日双语][招募翻译校对]", "Series Title", "喵萌奶茶屋", 7)]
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

        [TestCase("[Lilith-Raws] 系列标题 / Series-Title S04 - 12 [Baha][Digital][Scan.FHD][CHT][CBZ]", "Series-Title", "Lilith-Raws", 12)]
        [TestCase("[Lilith-Raws] 系列标题 / Series-Title S02 - 01 [Baha][Digital][Scan.FHD][CHT][CBZ]", "Series-Title", "Lilith-Raws", 1)]
        [TestCase("[Lilith-Raws x WitEx.io] 系列标题 / Series-Title S02 - 03 [Baha][Digital][Scan.FHD][CHT][CBZ] [557.3MB]", "Series-Title", "Lilith-Raws x WitEx.io", 3)]
        [TestCase("[SweetSub&LoliHouse] 系列标题 / Series-Title S2 - 07 [Scan.FHD][简繁日内封字幕]", "Series-Title S2", "SweetSub&LoliHouse", 7)]
        [TestCase("[LoliHouse] Series Title! 系列标题 第二季 / Series-Title S2 - 10 [Scan.FHD][简繁内封字幕]", "Series-Title S2", "LoliHouse", 10)]
        [TestCase("[澄空学园&雪飘工作室&LoliHouse] 系列标题 第三季 / Series-Title S3 - 06 [Scan.FHD][简繁内封字幕]", "Series-Title S3", "澄空学园&雪飘工作室&LoliHouse", 6)]
        [TestCase("[诸神字幕组][系列标题 第二季][Series-Title S2][10][简繁日语字幕][Scan.FHD][CBZ]", "Series-Title S2", "诸神字幕组", 10)]
        [TestCase("[NC-Raws] 系列标题～章节标题～第二季 / Series-Title S2 - 01 (Baha 1920x1080 CBZ)", "Series-Title S2", "NC-Raws", 1)]
        [TestCase("[Lilith-Raws] Series-Title S02 - 11 [Baha][Digital][Scan.FHD][CHT][CBZ].cbz", "Series-Title", "Lilith-Raws", 11)]
        [TestCase("[天月搬运组] 系列标题 2nd Attack / Series-Title S02 - 01 [Scan.FHD][简繁日外挂]", "Series-Title", "天月搬运组", 1)]
        [TestCase("[Skymoon-Raws] 系列标题 第二季 / Series-Title S02 - 01 [ViuTV][Digital][Scan.FHD][繁体外挂][CBZ](正式版本) ", "Series-Title", "Skymoon-Raws", 1)]
        [TestCase("[Skymoon-Raws] Series-Title S02 - 01 [ViuTV][CHT][Digital][Scan.FHD][CBZ]", "Series-Title", "Skymoon-Raws", 1)]
        [TestCase("[orion origin] Series-Title S02[07][Scan.FHD][CHS][ENG＆JPN stidio]", "Series-Title", "orion origin", 7)]
        [TestCase("[UHA-WINGS][Series-Title S02][01][Scan.FHD][CHT].cbz", "Series-Title", "UHA-WINGS", 1)]
        [TestCase("[Suzuya Raws] 系列标题 / Series Title 2nd Volume - 01 [Digital Scan.FHD][Multi-Subs]", "Series Title 2nd Volume", "Suzuya Raws", 1)]
        [TestCase("[ANi] SERIES TITLE / SERIES TITLE 系列标题 - 11 [Scan.FHD][Baha][Digital][CHT][CBZ]", "SERIES TITLE", "ANi", 11)]
        [TestCase("[Q] 系列标题 第3季 / Series Title S3 - 09 (Scan.FHD Retail Multi-Sub)", "Series Title S3", "Q", 9)]
        [TestCase("[Q] 系列标题 第3季 | Series Title S3 - 09 (Scan.FHD Retail Multi-Sub)", "Series Title S3", "Q", 9)]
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

        [TestCase("[喵萌奶茶屋&LoliHouse]其他系列/系列标题Series Title - 03 [Scan.FHD][简繁内封字幕]", "系列标题Series Title", "喵萌奶茶屋&LoliHouse", 3)]
        [TestCase("[悠哈璃羽字幕社&拉斯观测组&LoliHouse] 系列标题: Alternate Title / Series Title: Alternate Title - 17 [Scan.FHD][简繁内封字幕]", "Series Title: Alternate Title", "悠哈璃羽字幕社&拉斯观测组&LoliHouse", 17)]
        [TestCase("[ZERO字幕組]系列标题·Series-Title[11][BIG5][Scan.FHD]", "Series-Title", "ZERO字幕組", 11)]
        [TestCase("[Lilith-Raws] 系列标题 II -Alternate Title- / Series-Title - 04 [BiliBili][Digital][Scan.FHD][CHT][CBZ]", "Series-Title", "Lilith-Raws", 4)]
        [TestCase("[NC-Raws] 系列标题 / Series-Title - 07 [B-Global][Digital][Scan.FHD][CHS_CHT_ENG_TH_SRT][CBZ]", "Series-Title", "NC-Raws", 7)]
        [TestCase("[NC-Raws] ANIME-SERIES TITLE－系列标题－ / Series-Title - 07 [Baha][Digital][Scan.FHD][CHT][CBZ]", "Series-Title", "NC-Raws", 7)]
        [TestCase("[OPFans楓雪動漫][ANIME SERIES TITLE 系列标题][第1008話][典藏版][Scan.FHD][CBZ][簡繁]", "ANIME SERIES TITLE", "OPFans", 1008)]
        [TestCase("[Skymoon-Raws][Series Title 系列标题][1008][ViuTV][Scan][CHT][Scan.FHD][CBZ]", "Series Title", "Skymoon-Raws", 1008)]
        [TestCase("[银光字幕组][系列标题·Series Title][871][章节标题][繁日][Scan.HD][CBZ]", "Series Title", "银光字幕组", 871)]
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

        [TestCase("[YMDR][系列标题 -系列标题新時代-][Series Title-][2017][88-91][Scan.FHD][JAP][BIG5][CBZ][繁中]", "Series Title", "YMDR", new[] { 88, 89, 90, 91 })]
        [TestCase("[诸神字幕组][系列标题][ANIME SERIES TITLE][01-24完][简日双语字幕][Scan.HD][CBZ]", "ANIME SERIES TITLE", "诸神字幕组", new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24 })]

        // [TestCase("[orion origin] Series-Title S02 [01-07] [Scan.FHD] [CHS] [ENG＆JPN stidio]", "Series-Title S2", "orion origin", new[] { 1, 2, 3, 4, 5, 6, 7 })]
        // [TestCase("【漫貓&愛戀字幕組】[系列标题/系列标题/シリーズタイトル][Series Title][01_03][BIG5][Scan.HD]", "Series Title", "漫貓&愛戀字幕組", new[] { 1, 2, 3 })]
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

        [TestCase("[GM-Team][国漫][系列标题][Series Title][Alternate Title][2019][215][Scan][GB][Scan.FHD]", "Series Title", 215)]
        [TestCase("[GM-Team][国漫][系列标题][Series Title][Alternate Title][2019][215 END][Scan][GB][Scan.FHD]", "Series Title", 215)]
        [TestCase("[GM-Team][国漫][系列标题][Series Title][2019][215 Fin][Scan][GB][Scan.FHD]", "Series Title", 215)]
        [TestCase("[GM-Team][国漫][Series Title][Alternate Title][2019][234][Scan][GB][Scan.FHD]", "Series Title", 234)]
        [TestCase("[GM-Team][国漫][Series Title][2019][234][Scan][GB][Scan.FHD]", "Series Title", 234)]
        [TestCase("[GM-Team][国漫][Series Title][2019][234 END][Scan][GB][Scan.FHD]", "Series Title", 234)]
        [TestCase("[GM-Team][国漫][Series Title][2019][234 Fin][Scan][GB][Scan.FHD]", "Series Title", 234)]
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

        [TestCase("シリーズタイトルseason2　第０５巻.zip", "シリーズタイトルseason2", 5, 5)]
        [TestCase("シリーズタイトル  -　第０３巻.zip", "シリーズタイトル", 3, 3)]
        [TestCase("(一般コミック) [鈴木宏之] シリーズタイトル 第０１巻～第３２巻 (完結)", "シリーズタイトル", 1, 32)]
        [TestCase("【佐藤芳樹】シリーズタイトル 第０１巻～第０４巻 (一般txt小説).rar", "シリーズタイトル", 1, 4)]
        [TestCase("[20231016][一般コミック][7reedquill] シリーズタイトル 第１巻 [ＬＡＭＰ ＣＯＭＩＣ][AVIF][DL版] - MangaRoo", "シリーズタイトル", 1, 1)]
        [TestCase("シリーズタイトル１３ 第03巻", "シリーズタイトル13", 3, 3)]
        public void should_parse_full_width_volume_numbers(string postTitle, string title, int firstVolume, int lastVolume)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.VolumeNumbers.Should().Equal(Enumerable.Range(firstVolume, lastVolume - firstVolume + 1));
        }

        [TestCase("[BeanSub][Series_Title][01][GB][Scan.1080P][CBZ]", "Series Title", "BeanSub", 1)]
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

        [TestCase("【漫画下载 www.MangaDL.com】系列标题[全24话][国语+简繁英字幕].Series.Title.V01.2023.Scan.1080p.Digital-SeeWEB", "Series Title", "SeeWEB", 1)]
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

        [TestCase("【漫画下载 www.MangaDL.com】系列标题[第01-15话][国语配音+中文字幕].Series.Title.V01.2023.Scan.UHD.Digital-BlackTV", "Series Title", "BlackTV", 1, new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 })]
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
