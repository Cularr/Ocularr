using System.Text.RegularExpressions;

namespace NzbDrone.Core.Parser
{
    public static partial class Parser
    {
        private const string MagazineEnglishIssue = @"[ ]+(?:(?:19|20)\d{2}[ ]+(?:Issue[ ]+)?|Issue[ ]+)\d{1,2}(?:[-・]\d{1,2})?";

        // Multi-chapter with chapters in square brackets [V01C11C12]
        [GeneratedRegex(@"(?:.*(?:^))(?<title>.*?)[-._ ]+\[V(?<volume>(?<!\d+)\d{2}(?!\d+))(?:[C-]{1,2}(?<chapter>(?<!\d+)\d{2}(?!\d+)))+\]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiChapterSquareBracketsRegex();

        // Multi-chapter with chapters in brackets (V01C11C12, v05.Ch.006-008)
        [GeneratedRegex(@"(?:.*(?:^))(?<title>.*?)[-._ ]+\((?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,4}(?!\d+))(?:(?:-|C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,4}(?!\d+)))*(?:[._ ]+of[._ ]+[\dx]+)?\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiChapterParenthesesRegex();

        // Multi-chapter release with no space between title and volume (V01C11C12)
        [GeneratedRegex(@"(?:.*(?:^))(?<title>.*?)(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{2}(?!\d+))(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{2}(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiChapterNoSpaceRegex();

        // Multi-chapter with single chapter numbers (V6.C1-C2, V6.C1C2, V6C1C2, Ch.3 and 4, etc)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ](?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:[-_. ]?(?:C(?:h(?:ap(?:ter)?)?)?|x|and)?[-_. ]?(?<chapter>(?<!\d+)\d{1,2}(?:(?<=C(?:h(?:ap(?:ter)?)?)?\.?[ ]?\d{1,2}-\d{1,2})\.\d{1,2})?(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiChapterSingleDigitRegex();

        // Single or multi chapter releases with multiple titles in brackets
        [GeneratedRegex(@"^(?<title>.*?)[ ._]\((?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)?(?:C(?:h(?:ap(?:ter)?)?)?)?[ ._]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+))(?:-(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))?\)(?:[ ._]\/[ ._])(?<title>.*?)[ ._]\(", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiTitleInBracketsRegex();

        // Multi-chapter with chapters in brackets (V1C11-12, v5.Ch.06-08)
        [GeneratedRegex(@"(?:.*(?:^))(?<title>.*?)[-._ ]+\((?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1}(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,4}(?!\d+))(?:(?:-|C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,4}(?!\d+)))*(?:[._ ]+of[._ ]+[\dx]+)?\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiChapterParenthesesSingleDigitVolumeRegex();

        // Single chapter volume or chapter V1C1 or V1-C1 or V1.Ch1 or Vol1C1
        [GeneratedRegex(@"(?:.*(?:""|^))(?<title>.*?)(?:\W?|_)V(?:ol(?:ume)?)?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)?[ ._]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SingleChapterVChRegex();

        // Compact volume+chapter without separators: Vol.3Chap.3, V3C3, v03Ch03, volume03chap03
        [GeneratedRegex(@"^(?<title>.*?)(?:V(?:ol(?:ume)?)?\.?\s?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?\.?\s?)(?<chapter>(?<!\d+)\d{1,2}(?!\d+))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex CompactVolumeChapterRegex();

        // Volume+chapter at start without title: v06.Ch.002, v02.Ch.004-005
        [GeneratedRegex(@"^(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,4}(?:\.\d{1,2})?(?!\d+))(?:-(?<chapter>\d{1,4}))*", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex VolumeChapterNoTitleRegex();

        // 3 digit volume V010C05
        [GeneratedRegex(@"(?:.*(?:""|^))(?<title>.*?)(?:\W?|_)(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{3}(?!\d+))(?:\W|_)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,2}(?!\d+))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ThreeDigitVolumeV010C05Regex();

        // 5 digit chapter number with a title (absolute chapter)
        [GeneratedRegex(@"^(?:(?<title>.+?)(?:_|-|\s|\.)+)(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,3}(?!\d+)))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}(?<absolutechapter>(?<!\d+)\d{5}(?!\d+)))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FiveDigitChapterRegex();

        // 5 digit multi-chapter with a title
        [GeneratedRegex(@"^(?:(?<title>.+?)(?:_|-|\s|\.)+)(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,2}(?!\d+)))(?:(?:[-_. ]{1,3}C(?:h(?:ap(?:ter)?)?)?){1,2}(?<chapter>(?<!\d+)\d{5}(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FiveDigitMultiChapterRegex();

        // Separated volume and chapter numbers V01 - C01
        [GeneratedRegex(@"^(?<title>.+?)(?:_|-|\s|\.)+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>\d{2}(?!\d+))(\W-\W)(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{2}(?!\d+))(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SeparatedVolumeChapterRegex();

        // Slash-separated volume format: Title (Year/V01/Quality)
        [GeneratedRegex(@"^(?<title>.+?)\s*\((?:\d{4})/V(?:ol(?:ume)?)?(?<volume>\d{1,2})(?:/[^)]+)?\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SlashSeparatedVolumeRegex();

        // Volume and chapter numbers in square brackets [02x01], [v02.Ch.001], [v02.Ch.001-002]
        [GeneratedRegex(@"^(?<title>.+?)?(?:[-_ ]+)\[(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,2}(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?|x)(?<chapter>\d{1,3})(?:(?:-|x|C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>\d{1,3}))*\]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex VolumeChapterSquareBracketsRegex();

        // Fansub - Title with volume number - Absolute Chapter Number (Title V01 - CH14)
        [GeneratedRegex(@"^(?<title>.+?(?:V(?:ol)?)\d{1,2})[-_. ]{3,}(?:C(?:H|h(?:ap(?:ter)?)?)?)?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-]))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubTitleVolumeAbsoluteEPRegex();

        // Fansub - French titles with single chapter numbers
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+?(?:Chapter[-_. ]+?)(?<absolutechapter>\d{1}(\.\d{1,2})?(?!\d+))(?![-_. ]*[-–—~][-_. ]*(?:Chapter[-_. ]*)?\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubFrenchTitleSingleChapterRegex();

        // Fansub - Absolute chapter number in square brackets
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?\[(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+))\]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubAbsoluteSquareBracketsRegex();

        // Japanese variety shows with leading date
        [GeneratedRegex(@"^(?<releaseyear>\d{2})(?<releasemonth>[0-1][0-9])(?<releaseday>[0-3][0-9])(?![-_. ]+[0-3][0-9])[-_. ](?<title>.+?)[-_. ](?:Volume[-_. ]?)(?<volume>\d{1,2})[-_. ](?:C(?:h(?:ap(?:ter)?)?)?|#)(?<chapter>\d{1,4})", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex JapaneseVarietyShowRegex();

        // Japanese variety shows with leading date, no volume (absolute chapter)
        [GeneratedRegex(@"^(?<releaseyear>\d{2})(?<releasemonth>[0-1][0-9])(?<releaseday>[0-3][0-9])(?![-_. ]+[0-3][0-9])[-_. ](?<title>.+?)[-_. ](?:C(?:h(?:ap(?:ter)?)?)?|#)(?<absolutechapter>\d{1,4})", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex JapaneseVarietyShowAbsoluteRegex();

        // Volume only releases followed by year
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+?(?:V(?:ol(?:ume)?)?|T(?:om[eo])?|Band|Bd\.?|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]?(?<volume>\d{1,3}(?=[-_. ]\d{4}[-_. ]+))(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex VolumeOnlyFollowedByYearRegex();

        // Volume only releases (negative lookahead excludes chapter markers like Ch.XXX
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+?(?:V(?:ol(?:ume)?)?|T(?:om[eo])?|Band|Bd\.?|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]?(?<volume>\d{1,3})(?![-_. ]+\d{3,})(?![-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?|Cap(?:[íi]tulo)?|Kap(?:itel)?)\.?[-_. ]?\d)(?:[-_. ]|$)+(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex VolumeOnlyRegex();

        // 4 digit year-based releases (V2016, etc) - treats as year metadata, not actual volume
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+?(?:V(?:ol(?:ume)?)?|T(?:ome)?|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]?(?<releaseyear>\d{4}(?![-_. ]?\d+))(\W+|_|$)(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FourDigitVolumeOnlyRegex();

        // Spanish tracker releases
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_. ]+?Temporada.+?|\[.+?\])\[Cap)(?:[-_. ]+(?<volume>(?<!\d+)\d{1,2})(?<chapter>(?<!c|x)(?:[1-9][0-9]|[0][1-9])))+(?:\])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SpanishTrackerRegex();

        // 4 digit chapter number - Chapters without a title (absolute chapter, volume optional)
        [GeneratedRegex(@"^(?:V?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}(?<absolutechapter>\d{4}(?!\d+|i|p)))+)(\W+|_|$)(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FourDigitChapterNoTitleRegex();

        // 4 digit chapter number - Chapters with a title (absolute chapter, volume optional)
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]|\d{1,2}-))+V?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}(?<absolutechapter>\d{4}(?!\d+|i|p)))+)\W?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FourDigitChapterWithTitleRegex();

        // Chapters with releasedate (2018.04.28)
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<releaseyear>\d{4})[-_. ]+(?<releasemonth>[0-1][0-9])[-_. ]+(?<releaseday>[0-3][0-9])(?![-_. ]+[0-3][0-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersReleaseDateRegex();

        // Cover year directly after a western issue number (X-23 003 (2011))
        [GeneratedRegex(@"^[ ._]*\((?<year>(?:19|20)\d{2})\)", RegexOptions.Compiled)]
        private static partial Regex CoverYearRegex();

        // Japanese magazine issues (2017年9月号, 2018年36・37合併号, 2026年35号（2026年7月29日発売号）)
        [GeneratedRegex(@"^(?:\[[^\]]+\][ ]*)?(?:デジタル版)?(?<title>(?:(?!(?:19|20)\d{2}[-.]\d|" + MagazineEnglishIssue + @"\D).)+?)(?:" + MagazineEnglishIssue + @"\D+?)?[-_. ]*(?<issueyear>[1１][9９]\d{2}|[2２][0０]\d{2})年[ ]*(?:(?:No\.?|#)[ ]*(?<issueofyear>\d{1,2})(?!\d)|(?<issueofyear>\d{1,2})(?:[-・](?<issueofyear>\d{1,2}))?(?:月号?|合併号|号)(?!号?増刊))(?:[ ]*[(（\[](?<issuedateyear>[1１][9９]\d{2}|[2２][0０]\d{2})年(?<issuedatemonth>\d{1,2})月(?<issuedateday>\d{1,2})日発売号?[)）\]])?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex JapaneseMagazineIssueRegex();

        // Japanese magazine issues numbered by year and volume (月刊ビッグガンガン 2020 Vol.05)
        [GeneratedRegex(@"^(?<title>.+?(?<=[\p{IsHiragana}\p{IsKatakana}\p{IsCJKUnifiedIdeographs}ー]))[ ]+(?<issueyear>(?:19|20)\d{2})[ ]+Vol\.?[ ]?(?<issueofyear>\d{1,2})(?!\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex JapaneseMagazineYearVolumeRegex();

        // Scanned magazine issues with their release date and issue of the year ([2018-07-09] [No.32 2018])
        [GeneratedRegex(@"^(?:\[(?<subgroup>[^\]]+)\][-_. ]*)?(?<title>.+?)(?:[ ]+-[ ]+Vol\.?[ ]?\d{1,4})?[ ]+\[(?<issuedateyear>(?:19|20)\d{2})-(?<issuedatemonth>\d{2})-(?<issuedateday>\d{2})\][ ]*\[No\.?[ ]?(?<issueofyear>\d{1,2})(?:-(?<issueofyear>\d{1,2}))?[ ]+(?<issueyear>(?:19|20)\d{2})\]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex NumberedMagazineIssueRegex();

        // Numbered magazine issues followed by their cover date (Number 548 - December 2017, Issue 280, March 2024)
        [GeneratedRegex(@"^(?<title>.+?)(?:[ ]+-)?(?:[ ]+Vol\.?[ ]?\d{1,3},)?[ ]+(?:Number|Issue)[ ]+(?<absolutechapter>\d{1,4})(?:,|[ ]+-)?[ ]+\(?" + MagazineMonth + @"(?:[-/ ]" + MagazineMonth + @")?(?:[ ]\d{1,2},?)?[ ]+(?:19|20)\d{2}(?!\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MagazineIssueWithCoverDateRegex();

        // Magazine cover dates (July 2024, Jul-Aug 2015, December 2023 - January 2024, January 14, 2024)
        [GeneratedRegex(@"^" + MagazineTitle + @"[-_. –—]+\(?(?<issuemonth>" + MagazineMonth + @")(?:(?:[ ]?[-/][ ]?|[ ]+)" + MagazineMonth + @")?(?:[ ](?<issueday>\d{1,2}),?)?[ ]+(?<issueyear>(?:19|20)\d{2})(?:[ ]?-[ ]?" + MagazineMonth + @"[ ]+(?:19|20)\d{2})?(?!\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MagazineCoverDateRegex();

        // Seasonal magazine issues (Spring 2024, Fall/Winter 2024, Winter 2024/2025)
        [GeneratedRegex(@"^" + MagazineTitle + @"[-_. –—]+(?<issueseason>" + MagazineSeason + @")(?:/(?<issueseason>" + MagazineSeason + @"))?[ ]+(?<issueyear>(?:19|20)\d{2})(?:/(?<issueyear>(?:19|20)\d{2}))?(?=$|[-_. \[(])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MagazineSeasonRegex();

        // Magazine issue of the year (Young Gangan 2014-17, Uncut Magazine - 2013.02)
        [GeneratedRegex(@"^(?<title>(?:(?!(?:19|20)\d{2}年|#\d).)+?)[ ]+(?:-[ ]+)?(?<issueyear>(?:19|20)\d{2})[-.](?<issueofyear>\d{1,2})(?![-.]?\d)(?=$|[ _\[(])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MagazineIssueOfYearRegex();

        // Chapters with year and full month name (2024 June, 2024 Mai, 2024 5月, 2024 5월)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?<issueyear>19[4-9]\d|20\d\d)[-_. ]+(?<issuemonth>(?:\d{1,2}[月월M]|[A-Za-zА-Яа-яёЁ\u00C0-\u017F]+))(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersReleaseMonthNameRegex();

        // Chapters with year and week number (2024 W32, 2024 week 32, 2024 Woche 10, 2024 32周, 2024 32#)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?<issueyear>19[4-9]\d|20\d\d)[-_. ]+(?<issueweek>(?:W|week|Woche|semaine|неделя|semana)[-_. ]*\d{1,2}|\d{1,2}[-_. ]*(?:#|周|주|неделя))(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersReleaseWeekNumberRegex();

        // Turkish tracker releases
        [GeneratedRegex(@"^(?<title>.+?)[_. ](?<absolutechapter>\d{1,4})(?:[_. ]+)(?:BLM|B[oö]l[uü]m)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex TurkishTrackerRegex();

        // Chapters with releasedate (04.28.2018)
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<ambiguousreleasemonth>[0-1][0-9])[-_. ]+(?<ambiguousreleaseday>[0-3][0-9])[-_. ]+(?<releaseyear>\d{4})(?!\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersReleaseDateMDYRegex();

        // Chapters with releasedate (28.04.2018)
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<ambiguousreleaseday>[0-3][0-9])[-_. ]+(?<ambiguousreleasemonth>[0-1][0-9])[-_. ]+(?<releaseyear>\d{4})(?!\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersReleaseDateDMYRegex();

        // Chapters with releasedate (20180428)
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<!\d+)(?<releaseyear>\d{4})(?<releasemonth>[0-1][0-9])(?<releaseday>[0-3][0-9])(?!\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersReleaseDateCompactRegex();

        // Fansub - Title Absolute Chapter Number (C195 or C1206)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:(?:_|-|\s|\.)+(?:C(?:h(?:ap(?:ter)?)?)?\.?)(?<absolutechapter>(\d{3}|\d{4})(\.\d{1,2})?))+[-_. ].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubTitleAbsoluteC195Regex();

        // Chronological chapters that use short month format
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?<releaseday>[1-2]\d|3[01]|[1-9])(?:th|st|rd)[-_. ](?<shortreleasemonth>jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)[-_. ](?<releaseyear>19[4-9]\d|20\d\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChronologicalChaptersShortMonthRegex();

        // Dutch/Flemish release titles
        [GeneratedRegex(@"^(?<title>.+?)[-_. ](?:V(?:ol)?\.(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:[-_ ]?afl\.)(?<chapter>\d{1,3}(?!\d+))(?:(?:[-]|[-_ ]en[-_ ])(?<chapter>\d{1,3}(?!\d+)))*))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex DutchFlemishRegex();

        // Chapters with single digit chapter number (V01C1, V01C5C6, etc)
        [GeneratedRegex(@"^(?<title>.*?)(?:(?:[-_\W](?<![()\[!]))+V?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x){1,2}(?<chapter>\d{1}))+)+(\W+|_|$)(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersSingleDigitRegex();

        // iTunes Volume 1\05 Title
        [GeneratedRegex(@"^(?:Volume(?:_|-|\s|\.)(?<volume>(?<!\d+)\d{1,2}(?!\d+)))(?:_|-|\s|\.)(?<chapter>(?<!\d+)\d{1,2}(?!\d+))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ITunesVolumeRegex();

        // iTunes 1-05 Title
        [GeneratedRegex(@"^(?:(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:-(?<chapter>\d{2,3}(?!\d+))))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ITunesDashRegex();

        // Mini-Series, chapters labelled as Part01, Part 01, Part.1
        [GeneratedRegex(@"^(?<title>.+?)(?:\W+(?:(?:(?<!\()Part\W?|(?<!\d+\W+)c(?!h)(?!\d{1,2}c))(?<chapter>\d{1,2}(?!\d+|\)|-\d)))+)", RegexOptions.Compiled)]
        private static partial Regex MiniSeriesPartNumberRegex();

        // Mini-Series, chapters labelled as Part One/Two/Three/...Nine
        [GeneratedRegex(@"^(?<title>.+?)(?:\W+(?:Part[-._ ](?<chapter>One|Two|Three|Four|Five|Six|Seven|Eight|Nine)(?>[-._ ])))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MiniSeriesPartWordRegex();

        // Fansub Range - Title Absolute Chapter Number (ch01-12)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:_|\s|\.)+(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?))(?<absolutechapter>\d{2,3}(\.\d{1,2})?)-(?<absolutechapter>(?<!\d+)\d{1,2}(\.\d{1,2})?(?!\d+|-)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubRangeEpRegex();

        // Fansub - Title Absolute Chapter Number (c66)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:(?:_|-|\s|\.)+(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?))(?<absolutechapter>\d{2,4}(\.\d{1,2})?)(?:[-~](?<absolutechapter>\d{2,4}(\.\d{1,2})?))?)+[-_. ].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubTitleAbsoluteE66Regex();

        // Fansub - Title Chapter Absolute Chapter Number
        [GeneratedRegex(@"^(?<title>.+?)[-_. ](?:Chapter)(?:[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+)))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubTitleChapterAbsoluteRegex();

        // Fansub Range - Title Absolute Chapter Number (1-10)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[_. ]+(?<absolutechapter>(?<!\d+)\d{1,2}(\.\d{1,2})?(?!\d+))-(?<absolutechapter>(?<!\d+)\d{1,2}(\.\d{1,2})?(?!\d+|-)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubRange1to10Regex();

        // Fansub - Title Chapter Absolute Chapter Number (International)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+(?:Chapter|章|장|话|章節|Chapitre|Kapitel|Cap[íi]tulo|บทที่|ตอนที่|Глав[аы])(?:[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,4}(\.\d{1,2})?(?!\d+|[ip])))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubTitleChapitreAbsoluteRegex();

        // Fansub - Title [Absolute Chapter Number] from AniLibriaTV
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:[-_. ]\[)(?:(?:-?)(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+|[ip])))+(?:\][-_. ]).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubAniLibriaTVRegex();

        // Simple volume releases - Temporada volume
        [GeneratedRegex(@"^(?<title>.+?)[_. ]-[_. ](?:Temporada)[-_. ]?(?<volume>\d{1,2}(?![_. ]?\d+))(?:[_. ]|$)+(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SimpleVolumeTemporadaRegex();

        // Fansub - Title Absolute Chapter Number
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)(?<!\p{L}-)(?:\d{2,4}(\.\d{1,2})?(?!\d+|[ip])|(?<=[ ])(?<!\b(?:Book|Vol\.?|Volume|Part|Episode|Chapter)[ ])\d(?=[ ](?:-[ ]\p{L}[^()\[\]\d]*[ ]\((?:19|20)\d{2}\)(?:$|[ ]\()|\(\p{L}[^()\d]*\)[ ]\((?:19|20)\d{2}\)))))(?:[-_. ]+(?<absolutechapter>(?<!\d+)(?<!\p{L}-)\d{2,4}(\.\d{1,2})?(?!\d+|[ip])(?!(?<=[ ]-[ ]\d+(?:\.\d{1,2})?)[ ]+(?!(?:END|Complete|Batch)\b)\p{L})))*.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubTitleAbsoluteChapterRegex();

        // Fansub - Title {Absolute Chapter Number}
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:(?:[-_\W](?<![()\[!']))+(?<absolutechapter>(?<!\d+)(?<!\p{L}-)\d{2,3}(\.\d{1,2})?(?!\d+|[ip])))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubTitleAbsoluteBracesRegex();

        // Extant multi-chapter naming (extant.10708.hdtv-lol.mp4)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ](?!(?:19|20)\d{2}(?<=-[ ]*\d{4})[ ]*-)(?<volume>[0]?\d?)(?:(?<chapter>\d{2}){2}(?!\d+))[-_. ]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ExtantMultiChapterRegex();

        // A complete explicit Volume tag takes precedence over otherwise ambiguous absolute numbers.
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ])?(?<title>.+?)[-_. ]+?[\[(](?:Volume|Book)[-_. ]?(?<volume>\d{1,3})[)\]][-_. ]*(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ExplicitBracketedVolumeRegex();

        // Volume only releases for poorly named fansub
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ])?(?<title>.+?)[-_. ]+?[\[(](?:(?:V(?:ol(?:ume)?)?|T(?:om[eo])?|Band|Bd|Sezon)\.?|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]?(?<volume>\d{1,3}(?![-_. ]?\d+))(?:[-~][ ]?(?:V(?:ol(?:ume)?)?\.?[ ]?)?(?<volume>\d{1,3}(?!\d+)))?(?:[-_. )\]]|$)+(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex VolumeOnlyPoorlyNamedFansubRegex();

        // Chapters without a title, Single chapter numbers (V1C1, 1x1)
        [GeneratedRegex(@"^(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:[-_ ]?(?:C(?:h(?:ap(?:ter)?)?)?|x))(?<chapter>\d{1}(?!\d+))))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersNoTitleSingleDigitRegex();

        // Fansub OVA special
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)(?:[-_. ]+(?<special>special|ova|ovd|ncop|nced)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FansubOVASpecialRegex();

        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+S?(?<volume>(?<!\d+)(?:\d{3})(?!\d+))(?:[ex]|\W[ex]){1,2}(?<chapter>\d{2,3}(?!\d+))(?:(?:\-|[ex]|\W[ex]|_){1,2}(?<chapter>\d{2,3}(?!\d+)))*)(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersTitleThreeDigitVolumeRegex();
    }
}
