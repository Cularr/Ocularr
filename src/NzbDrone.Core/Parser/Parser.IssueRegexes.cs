using System.Text.RegularExpressions;

namespace NzbDrone.Core.Parser
{
    public static partial class Parser
    {
        // Comic - Vol.N Ch.N (single chapter only, not ranges like C01-15 or C2-3 or "Ch.3 and 4")
        [GeneratedRegex(@"^(?:\[(?<subgroup>[^\]]+)\][-_. ]*)?[(\[]*(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?|Band|Bd|Tom[eo])\.?\s*)(?<volume>(?<!\d+)0*\d{1,3}(?!\d+))[-_., ]*(?:(?:C(?:h(?:apter)?)?|Cap(?:[íi]tulo)?|Kap(?:itel)?)\.?\s*)(?<chapter>(?<!\d+)\d{1,4}(?:\.\d{1,2}(?!\.\d))?)(?:(?:-|[ ]-[ ]|[ ]?[–—~][ ]?)(?:C(?:h(?:apter)?)?\.?\s*)?(?<chapter>\d{1,4})(?:v\d)?(?=[ ]*(?:$|[\[(])|[ ]-[ ](?!\d)|\.[a-z0-9]{2,4}$)|(?!\d+|-\d))(?![-_. ]+and[-_. ]+\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ComicVolChRegex();

        // Comic - Issue/# number (supports ranges like #1-5, #Issue10, Issue#1, Issue 1, i.42)
        [GeneratedRegex(
            @"^#(?<absolutechapter>\d{1,4})\.(?<issuelanguage>\p{L}+)$|" +
            @"(?:.*(?:""|^))(?<title>.+?)(?:[-_. ]+V(?:(?<seriesyear>(?:19|20)\d{2})|(?:ol(?:ume)?\.?[ ]?)?(?<run>\d{1,3})),?)??[-_. ]+(?:" +
            @"(?<=\((?:19|20)\d{2}\)[ ])" + ParserCommon.VolumeIssuePrefix + @"(?<absolutechapter>\.\d{1,2})(?=$|[ ]\(|[ ]-[ ]\p{L})|" +
            @"(?:Issues?[-_. ]*#(?:[_. ]|-(?!0*[1-9](?!\d|\.\d)))*|#(?:[_. ]|-(?!0*[1-9](?!\d|\.\d)))*(?:Issues?(?:[_. ]|-(?!0*[1-9](?!\d|\.\d)))*)?|Issues?(?:[_. ]|-(?!0*[1-9](?!\d|\.\d)))*|i[-_. ]*)(?<absolutechapter>-?(?<!\d+)\d{1,4}(?:\.\d{1,2})?(?!\d+))(?:(?:[-~]|[ ]?[–—][ ]?|[ ]-[ ](?=\d+(?:v\d)?(?:[ ]*(?:$|[\[(])|[ ]-[ ](?!\d))))(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?))?)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ComicIssueNumberRegex();

        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. ]+V(?:(?<seriesyear>(?:19|20)\d{2})|\d{1,3}))?(?:(?:[-_. ]+Issues?[-_. ]*|[-_. ]+)#[ ]?(?<issuelabel>" + ParserCommon.DottedIssueLabel + @"|\d{1,4}(?-i:[A-Z]{1,3})|(?-i:[A-Z])\d{1,3})(?=$|[ (\[{]|[._-]+(?:[(\[{]|v\d))|(?:[-_. ]+Issues?[-_. ]*|[-_. ]+)#[ ]?(?<issuelabel>(?-i:[A-Z](?:[a-z]{1,7})?))(?=[ ]*$|[ ]-[ ]\S|[-_. ]*[(\[{]|[-_. ]+v\d)|(?<!(?:^|[-_. ])Ch(?:ap(?:ter)?)?\.?)[ ](?<issuelabel>\d{1,4}\.(?!(?:U?HQ|E?LQ|MQ|SD|F?HD|UHD)(?![A-Z]))(?-i:[A-Z]{2,4}))(?=$|[ ]+(?:v\d|[(\[{])))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ComicIssueLabelRegex();

        [GeneratedRegex(@"^(?<title>.+?)(?:[._ ]Issues?)?[._](?<absolutechapter>-0*\d{1,4})(?=[._ ]*[(\[])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ComicNegativeIssueRegex();

        [GeneratedRegex(@"^(?!.*[(\[][0-9A-F]{8}[)\]]$)(?:\[(?:DEU|GER|FRA?|ITA|SPA|NLD|HRV|ELL|JPN|HUN|SWE|DAN|SRP|POR|KOR)\][ ]+)?(?!\[)(?<title>(?:(?!(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Part|(?<!\d)[SE]|x(?!-)|(?<!\.)(?-i:[ciI])|(?<![-.])(?-i:C)|(?<!\.)(?-i:C)(?=\d)|Глав[аы]|Issues?|No)[-_. ]*\d|\d[ ]*(?:,(?!\d{3}(?!\d))|[+&~–—-]|bis|à|of)[ ]*\d|(?<![\d.])(?:\d{1,3}|\d+\.\d+)[ ]+-[ ]|#|[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่).)+?)(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|Issues?|No))(?<!(?:^|[_. ])[ci])(?<!-(?-i:[ciI]))(?<![ ]-)[ ]#?(?:(?<issuelabel>\d{0,4}½|\d{1,4}(?-i:[A-Z]{1,2}))|(?<absolutechapter>1000000|(?<!(?<!\p{L}-\d*)\d[ ]#?)\d{1,2}(?:\.\d{1,2})?|\d{3,4}(?:\.\d{1,2})?))[ ]\((?:19|20)\d{2}\)(?=[ ]*$|[ ]+\()", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        internal static partial Regex ComicScanIssueYearRegex();

        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+V(?:ol(?:ume)?)?(?:[ ]?\.+[ ]?|[ _])?(?<!\d)(?<run>\d{1,2})(?:[_ ]+|(?<=^(?!\[).*[ ]-[ ]V(?:ol(?:ume)?)?(?:[ ]?\.+[ ]?|[ _])?\d{1,2})[ ]-[ ](?=0+(?:[ ]+\((?![^()]*special|[0-9A-F]{8}\))[^()\d]*(?:(?:19|20)\d{2}[^()\d]*)?\))*[ ]*$))(?<absolutechapter>\d{1,2})(?!\d)(?=[-_. ]*(?:$|[(\[{]|V(?:19|20)\d{2}\b|\d{1,4}p\b|-[ ])|[ ]\p{L}[^()\[\]\d]*[ ]\((?:19|20)\d{2}\))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ComicRunShortIssueRegex();

        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+V0?(?<run>[1-9])(?:[_. ]+(?<absolutechapter>\d{3})(?=$|[_. ]*[(\[]|[_. ]+-[ ]|[ ](?:19|20)\d{2}(?!\d)|[ ]\d{1,4}p\b)|[ ](?<absolutechapter>\d{2,3})(?=[ ]\p{L})|(?<=^(?!\[).*)[ ]-[ ](?<absolutechapter>\d{3}|(?<=V[2-9][ ]-[ ])\d{2})(?=$|[ ]\((?:19|20)\d{2}\))|-(?<absolutechapter>\d{3})$)", RegexOptions.IgnoreCase)]
        private static partial Regex ComicRunIssueYearRegex();

        [GeneratedRegex(@"^(?<title>.+?)(?<![-_. \d])(?:[ ](?<absolutechapter>\d{3})(?=[ ]\[(?:19|20)\d{2}\][ ]\p{L}[^()\[\]\d]+[ ]\d{1,4}[ ]of[ ]\d{1,4}\b)|[-_. ]+\([ ]*(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?)[ ]+of[ ]+\d{1,4}[ ]*\)|(?<!(?:#|(?<![\d.])(?:\d{1,3}|\d+\.\d+)[ ]+-[ ]).*)(?:[ ]+V\d{1,2})?[ ]+(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?)[ ]+(?:\(of[ ]+\d{1,4}\)|(?<!\b(?:Part|Pt|Book|Bk)\.?[ ]+\d{1,4}(?:\.\d{1,2})?[ ]+)of[ ]+\d{1,4}))(?=$|[-_. (\[])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ComicIssueOfTotalRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>[^\]]+)\][-_. ]*)?(?<title>.+?)[-_. ]+V(?:ol(?:ume)?)?\.?[-_ ]?(?<volume>0*\d{1,3})(?!\d|\.\d)[ ]+-[ ]+(?=[1-9]\d*(?:st|nd|rd|th)?[ ]+\p{L}|(?:19|20)\d{2}[-–—](?:19|20)\d{2}(?=$|[ (\[]))(?!.*?(?:\b(?:Ch(?:ap(?:ters?)?)?|c|Issue)\.?[ ]?\d|#[ ]?\d))", RegexOptions.IgnoreCase)]
        private static partial Regex VolumeNumberedSubtitleRegex();

        [GeneratedRegex(ChapterPrefixTitle + "(?:" + ChapterPrefixWords + ")" + ChapterPrefixNumber + ChapterPrefixRange + ChapterPrefixEnd, RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChapterPrefixAbsoluteRegex();

        [GeneratedRegex(ChapterPrefixTitle + "(?:" + ChapterPrefixEpisode + ")" + ChapterPrefixNumber + ChapterPrefixRange + ChapterPrefixEnd, RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex EpisodePrefixAbsoluteRegex();

        [GeneratedRegex(@"^\.\d{1,2}(?=$|[ _\[(]|v\d|\.(?!\d)|-|[–—~])", RegexOptions.IgnoreCase)]
        private static partial Regex DecimalSuffixRegex();

        [GeneratedRegex(@"^(?![ ]?-[ ]?(?:19|20)\d{2}[ ]*-)(?:-|[ ]?[–—~][ ]?|[ ]-[ ](?=\d+(?:\.\d{1,2})?(?:v\d)?(?:[ ]*(?:$|[\[(])|[ ]-[ ](?!\d))))\d{1,4}(?:\.\d{1,2})?(?=$|[ \[(]|v\d|\.[a-z0-9]{2,4}$)", RegexOptions.IgnoreCase)]
        private static partial Regex RangeSuffixRegex();

        [GeneratedRegex(@"(?:Ch(?:ap(?:ters?)?)?|c|Cap(?:[íi]tulo)?|Kap(?:itel)?|#)\.?[ ]?\d{1,4}(?:\.\d{1,2})?(?:-|[ ]?[–—~][ ]?|[ ]-[ ])$", RegexOptions.IgnoreCase)]
        private static partial Regex RangePrefixRegex();

        [GeneratedRegex(@"^[-_.]?(?!C2C(?:\b|_))C\d", RegexOptions.IgnoreCase)]
        private static partial Regex ChapterMarkerSuffixRegex();

        [GeneratedRegex(@"[ ._]*[(\[]?\b(?:The[ ._]|L')?(?:(?:Omnibus|Kanzenban|[2-9][ ._-]?in[ ._-]?1|Int[ée]grale|Doppelband)(?:[ ._]Edition)?|(?:Deluxe|Perfect|Collector'?s|Ultimate)[ ._]Edition)\b[)\]]?|[ ._]*(?:[(\[]完全版[)\]]|完全版)", RegexOptions.IgnoreCase)]
        internal static partial Regex CollectedEditionRegex();

        [GeneratedRegex(@"[ ._]*(?:[(\[](?:豪華|デジタル)?(?:愛蔵版|文庫版|新装版|ワイド版)[)\]]|[(\[](?:Aizou?ban|Bunkoban|Shinsou?ban|Wide-?ban)[)\]]|(?:愛蔵版|文庫版|新装版|ワイド版)|\b(?:Aizou?ban|Bunkoban|Shinsou?ban|Wide-?ban)\b)", RegexOptions.IgnoreCase)]
        private static partial Regex ReprintEditionRegex();

        [GeneratedRegex(@"[ ._]*(?:-[ ._]*)?[(\[]?\b(?:(?:Digital[ ._])?(?:Official[ ._])?(?:Full[ ._-]?)?Colou?r(?:ed)?[ ._](?:Comics|Edition|Version)|(?:Official[ ._]Colou?red|Full[ ._-]?Colou?r(?:ed)?)(?=[)\]]|[ ._-]*(?:$|[(\[]|v(?:ol(?:ume)?)?\.?[-_. ]?\d|第|\d)))\b[)\]]?|[ ._]*(?:セミ|フル)?カラー版", RegexOptions.IgnoreCase)]
        internal static partial Regex ColoredEditionRegex();

        [GeneratedRegex(@"(?<=\S) +(?:Uncensored|\(Uncensored\)|\[Uncensored\]) *$", RegexOptions.IgnoreCase)]
        private static partial Regex UncensoredSuffixRegex();

        [GeneratedRegex(@"^(?:(?:第|제)[ ]?(?:\d{1,4}[ ]?[巻권卷册話화话회])?|\d{1,4}[ ]?[巻권卷册話화话회])?[ ]?[-~～—–]?$")]
        private static partial Regex NumberingOnlyTitleRegex();

        [GeneratedRegex(@"(?<![\d.]|시즌[ ]?|[\p{L}-[第제]])\d{1,3}[-~～]$")]
        private static partial Regex VolumeRangePrefixRegex();

        [GeneratedRegex(@"(?:(?:^|[-_. ])(?:Vol(?:ume)?|Ch(?:ap(?:ters?)?)?|Ep(?:isode)?|Band|Bd|Tom[eo]|Cap[íi]tulo|Kapitel)[._ ]*|(?:^|[-_ ])(?:Cap|Kap)\.[_ ]+)$", RegexOptions.IgnoreCase)]
        private static partial Regex NumberingWordAtEndRegex();

        // Comic - Vol only release
        [GeneratedRegex(@"(?:.*(?:""|^))(?<title>(?:(?!第?\d{1,3}[-‐~～]\d{1,3}[巻권卷册]|第?\d{1,3}[巻권卷册話화话](?!\p{L})|[(\[]V(?:ol(?:ume)?)?\.?[ ]?\d).)+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?|Band|Bd|Tom[eo]|T(?=(?:\d{1,2}|1\d{2}(?!.*[-_. ]V(?:ol(?:ume)?)?\.?\s*\d))(?:[-_. ]|$)))[._\s]*)(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?![-_. ]*(?:(?:C(?:h(?:ap(?:ter)?)?)?|Cap(?:[íi]tulo)?|Kap(?:itel)?)\.?[-_. ]*\d|#|\d))[-_. ]*(?<extras>EXTRAS|SUBPACK)?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ComicVolOnlyRegex();

        // Japanese Manga - [SubGroup][第XX話] Title
        [GeneratedRegex(@"^\[(?<subgroup>[^\]]+)\]\[第(?<absolutechapter>\d{1,4})話\][-_. ]?(?<title>.+?)(?:$|\.)")]
        private static partial Regex JapaneseMangaSubGroupChapterPrefixRegex();

        // Japanese Manga - [第XX話]Title
        [GeneratedRegex(@"^\[第(?<absolutechapter>\d{1,4})話\](?<title>.+?)(?:$|\.)")]
        private static partial Regex JapaneseMangaChapterPrefixRegex();

        // Japanese Manga - 【第XX話】Title
        [GeneratedRegex(@"^【第(?<absolutechapter>\d{1,4})話】(?<title>.+?)(?:$|\.)")]
        private static partial Regex JapaneseMangaChapterBracketRegex();

        // Japanese Manga - [XX話]Title without 第
        [GeneratedRegex(@"^\[(?<absolutechapter>\d{1,4})話\](?<title>.+?)(?:$|\.)")]
        private static partial Regex JapaneseMangaChapterSimpleRegex();

        // Japanese Manga - Title 第XX-YY巻 volume range
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. ]+[(\[]?|(?<=\p{L})(?<!第)(?<!(?<!\p{L})제))(?:raw[-_. ]+)?(?:(?:第|(?<=[-_. (\[])제)[ ]?)?(?<!시즌[ ]?)(?<volume>\d{1,3})(?:[ ]?[巻권卷册]|(?<![\p{L}-[第제]]\d{1,4}))[ ]?[-‐~～—–][ ]?(?:(?:第|제)[ ]?)?(?<volume>\d{1,3})[ ]?[巻권卷册]")]
        private static partial Regex JapaneseMangaVolumeRangeRegex();

        [GeneratedRegex(@"^(?<title>.+?)[-_. \u3000]+(?:raw[-_. ]+)?第(?<volumeitem>\d{1,3}(?:巻?[ ]?(?<volumerange>[-‐~～])[ ]?第?\d{1,3})?)(?:(?<list>[、,])(?<volumeitem>\d{1,3}(?:[-‐~～]\d{1,3})?))*巻(?:(?:(?:[-_. \u3000]*[(\[（【][^)\]）】]*[)\]）】])*[-_. \u3000]*[＋+][-_. \u3000]*|(?(list)|(?(volumerange)|(?!)))(?:[-_. \u3000]*[(\[（【][^)\]）】]*[)\]）】])*(?:[-_. \u3000]+|[-_. \u3000]*[(\[（【]))(?:(?:第|제)[ ]?)?(?<packchapteritem>\d{1,4}(?:[話话화]?[ ]?[-‐~～][ ]?(?:(?:第|제)[ ]?)?\d{1,4})?)[話话화][)\]）】]?|(?![-_. \u3000]*第?\d{1,4}(?:[-‐~～]\d{1,4})?[話话화]))")]
        private static partial Regex JapaneseMangaVolumeSetRegex();

        [GeneratedRegex(@"^(?<title>.+?)[-_. \u3000]+(?:第|제[ ]?|(?<=[ \u3000])(?=0\d{1,2}[、,]|\d{1,3}[、,](?!\d{3}(?!\d))))(?<volumeitem>\d{1,3})(?:(?<list>[、,])(?<volumeitem>\d{1,3}))+[ ]?[巻卷권](?:(?:[-_. \u3000]*[(\[（【][^)\]）】]*[)\]）】])*(?:[-_. \u3000]*[＋+][-_. \u3000]*|[-_. \u3000]+|[-_. \u3000]*[(\[（【])(?:(?:第|제)[ ]?)?(?<packchapteritem>\d{1,4}(?:[話话화]?[ ]?[-‐~～][ ]?(?:(?:第|제)[ ]?)?\d{1,4})?)[話话화][)\]）】]?)?(?!(?:[^(\[（【\d]|[(\[（【][^)\]）】]*[)\]）】])*\d)")]
        private static partial Regex CjkVolumeListRegex();

        // Japanese Manga - Title 第XX巻 single volume
        [GeneratedRegex(@"^(?<title>.+?)[-_. \u3000]*(?:raw[-_. ]+)?第(?<volume>\d{1,3})巻")]
        private static partial Regex JapaneseMangaSingleVolumeRegex();

        [GeneratedRegex(@"^[巻권卷册][-_. ]*\[(?<prefix>[^\[\]]*?)\bvol(?:ume)?\.?[-_. ]*\d{1,3}(?:[-_. ]*[-‐~～、,][-_. ]*\d{1,3})*[-_. ]*\]", RegexOptions.IgnoreCase)]
        private static partial Regex RomanizedVolumeTitleRegex();

        [GeneratedRegex(@"^[_. ]*,[_. ]*$")]
        private static partial Regex BareCommaRegex();

        [GeneratedRegex(@"^[ ]?[巻卷권]")]
        private static partial Regex VolumeSuffixRegex();

        [GeneratedRegex(@"\d+(?:\.\d+)?")]
        private static partial Regex NumberRegex();

        // Korean - Title 시즌N-XX (season N, volume XX)
        [GeneratedRegex(@"^(?<title>.+?시즌[ ]?\d{1,2}(?:[.,]\d)?)[-_](?<volume>\d{1,3})권?(?=$|[-_. (\[])")]
        private static partial Regex KoreanSeasonVolumeRegex();

        // Native CJK postfix volume-only: XX巻, XX권, 第XX卷, 第XX册, 卷XX, 册XX
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:[-_. ]+[(\[]?|(?<=\p{L})(?<!第)(?<!(?<!\p{L})제))(?:(?:(?:第|(?<=[-_. (\[])제)[ ]?)?(?<volume>\d{1,3})[ ]?[巻권卷册]|第(?<volume>\d{1,3})集)[)\]]?(?:[-_. (\[]|$)")]
        private static partial Regex NativeVolumePostfixRegex();

        // Native CJK prefix volume-only: 卷XX, 册XX (without 第)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+[卷册](?<volume>\d{1,3})(?:[-_. ]|$)")]
        private static partial Regex NativeVolumePrefixRegex();

        // Japanese Manga - Title vol XX-YY
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+v(?:ol)?[-_. ]?(?<volume>\d{1,3})[-~](?<volume>\d{1,3})(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex JapaneseMangaVolRangeRegex();

        // Japanese Manga - [SubGroup][Title][第XX-YY話] chapter range
        [GeneratedRegex(@"^\[(?<subgroup>[^\]]+)\]\[(?<title>[^\]]+)\]\[第(?<absolutechapter>\d{1,4})[-~](?<absolutechapter>\d{1,4})話\]")]
        private static partial Regex JapaneseMangaSubGroupChapterRangeRegex();

        // Japanese Manga - [SubGroup][Title][第XX話] single chapter
        [GeneratedRegex(@"^\[(?<subgroup>[^\]]+)\]\[(?<title>[^\]]+)\]\[第(?<absolutechapter>\d{1,4})話\]")]
        private static partial Regex JapaneseMangaSubGroupSingleChapterRegex();

        // CJK - Title XX-YY[話화话] chapter range, unit optional after the first number
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. \u3000]+|(?<=\p{L})(?<!第)(?<!(?<!\p{L})제))(?<!\d\.|시즌[ ]?)(?<absolutechapter>\d{1,4})(?:[話话화회]|(?<![\p{L}-[第제]]\d{1,4}))[ ]?[-~～—–][ ]?(?:(?:第|제)[ ]?)?(?<absolutechapter>\d{1,4})[話话화회](?=$|[-_. \u3000(\[])(?:.*?(?<hash>[(\[][0-9A-Fa-f]{8}[)\]]))?")]
        private static partial Regex NativeChapterRangeRegex();

        // CJK - Title XX~YY unitless tilde range
        [GeneratedRegex(@"^(?<title>.+?)[-_. \u3000]+(?<absolutechapter>\d{1,3})[ ]?[~～](?<absolutechapter>\d{1,3})(?=$|[-_. \u3000(\[])(?:.*?(?<hash>[(\[][0-9A-Fa-f]{8}[)\]]))?")]
        private static partial Regex TildeAbsoluteRangeRegex();

        // Japanese Manga - Title 第XX話 chapter suffix
        [GeneratedRegex(@"^(?<title>.+?)(?<![-_. \u3000第제]\d+[ ]?[-~～—–][-_. \u3000]*|\d[話话화회][-_. \u3000~～—–]*)(?!(?<=[-_. \u3000第제]\d+)[ ]?[-~～—–])(?:[-_. \u3000]*第|[-_. \u3000]+제)[ ]?(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?)(?:[話话화회]?[ ]?[-~～—–][ ]?(?:第|제)?[ ]?(?<absolutechapter>\d{1,4}))?(?:[話话화]|[回회](?=$|[-_. \u3000(\[]))(?![ ]?[-~～—–][ ]?(?:第|제)?[ ]?\d{1,4}(?:\.\d{1,2})?(?:[話话화회]|(?=$|[-_. \u3000(\[])))")]
        private static partial Regex JapaneseMangaChapterSuffixRegex();

        [GeneratedRegex(@"^(?:(?<title>.+?)[-_. \u3000]*)?[卷册](?<volume>\d{1,3})[-_. \u3000]*第(?<chapter>\d{1,4})[話话]")]
        private static partial Regex ChinesePrefixVolumeChapterRegex();

        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. \u3000]+|(?<=\p{L})(?<!第)(?<!(?<!\p{L})제))(?:(?<!\d[-.]|\d[話话화][ ]?[-~～—–][ ]?(?:(?:第|제)[ ]?)?)(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?)[화話话]|(?:บทที่|ตอนที่)[-_. \u3000]+(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?))(?=$|[-_. \u3000(\[])(?:.*?(?<hash>[(\[][0-9A-Fa-f]{8}[)\]]))?")]
        private static partial Regex NativeChapterOnlyRegex();

        // Japanese Manga - Title + Chapter XX-YY
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+\+[-_. ]+第(?<absolutechapter>\d{1,4})[-~](?<absolutechapter>\d{1,4})話")]
        private static partial Regex JapaneseMangaPlusChapterRangeRegex();

        // CJK - Title [第]XX[巻권卷册] [第]YY-ZZ[話화话] (Volume + Chapter Range) - Japanese/Korean/Chinese consolidated
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. ]+|(?<=\p{L})(?<!第)(?<!(?<!\p{L})제))(?:(?:第|(?<=[-_. (\[])제)[ ]?)?(?<volume>\d{1,3})[ ]?[巻권卷册][-_. ]+(?:(?:第|제)[ ]?)?(?<chapter>\d{1,4})[話화话회]?[ ]?[-~～—–][ ]?(?:(?:第|제)[ ]?)?(?<chapter>\d{1,4})[話화话회]")]
        private static partial Regex NativeVolumeChapterRangeRegex();

        // CJK - Title [第]XX[巻권卷册] [第]YY[話화话] (Volume + Single Chapter) - Japanese/Korean/Chinese consolidated
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. ]+|(?<=\p{L})(?<!第)(?<!(?<!\p{L})제))(?:(?:第|(?<=[-_. (\[])제)[ ]?)?(?<volume>\d{1,3})[ ]?[巻권卷册][-_. ]+(?:(?:第|제)[ ]?)?(?<chapter>\d{1,4})(?:[話화话]|회(?=$|[-_. (\[]))")]
        private static partial Regex NativeVolumeChapterRegex();

        // Thai - Title เล่ม XX บทที่/ตอนที่ YY (Volume XX Chapter YY)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+เล่ม(?:ที่)?[-_. ]?(?<volume>\d{1,3})[-_. ]+(?:บทที่|ตอนที่)[-_. ]?(?<chapter>\d{1,4})")]
        private static partial Regex ThaiVolumeChapterRegex();

        // Russian - Title Том XX Глава YY (Volume XX Chapter YY)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+Том[а]?[-_. ]?(?<volume>\d{1,3})[-_. ]+Глав[аы][-_. ]?(?<chapter>\d{1,4})")]
        private static partial Regex RussianVolumeChapterRegex();

        // Russian - Title Глава XX (Chapter XX only)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+Глав[аы][-_. ]?(?<absolutechapter>\d{1,4})")]
        private static partial Regex RussianChapterOnlyRegex();
    }
}
