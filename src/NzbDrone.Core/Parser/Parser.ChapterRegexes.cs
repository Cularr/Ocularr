using System.Text.RegularExpressions;

namespace NzbDrone.Core.Parser
{
    public static partial class Parser
    {
        // ==================== ReportTitleRegex Patterns ====================

        // Daily chapter with year in series title and release time after date (Plex DVR format)
        [GeneratedRegex(@"^^(?<title>.+?\((?<titleyear>\d{4})\))[-_. ]+(?<releaseyear>19[4-9]\d|20\d\d)(?<sep>[-_]?)(?<releasemonth>0\d|1[0-2])\k<sep>(?<releaseday>[0-2]\d|3[01])[-_. ]\d{2}[-_. ]\d{2}[-_. ]\d{2}", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex DailyChapterWithYearInTitleRegex();

        [GeneratedRegex(@"\((?<year>(?:19|20)\d{2})\)", RegexOptions.Compiled)]
        private static partial Regex VolumeTitleYearRegex();

        // Daily chapters without title (2018-10-12, 20181012)
        [GeneratedRegex(@"^(?<releaseyear>19[6-9]\d|20\d\d)(?<sep>[-_]?)(?<releasemonth>0\d|1[0-2])\k<sep>(?<releaseday>[0-2]\d|3[01])(?!\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex DailyChaptersWithoutTitleRegex();

        // Multi-Part chapters without a title (V01C05.V01C06, v03.Ch.001.v03.Ch.002)
        [GeneratedRegex(@"^(?:\W*(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,3}(?!\d+))[-_. ]*(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?){1,2}(?<chapter>\d{1,3}(?!\d+)))+){2,}", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiPartChaptersNoTitleVRegex();

        // Multi-Part chapters without a title (1x05.1x06)
        [GeneratedRegex(@"^(?:\W*(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:x{1,2}(?<chapter>\d{1,3}(?!\d+)))+){2,}", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiPartChaptersNoTitleXRegex();

        // Chapters without a title, Multi (V01C04C05, 1x04x05, etc)
        [GeneratedRegex(@"^(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:[-_]|C(?:h(?:ap(?:ter)?)?)?|x){1,2}(?<chapter>\d{2,3}(?!\d+))){2,})", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersNoTitleMultiRegex();

        // Split chapters (V01C05a, V01C05b, etc)
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:[-_ ]?(?:C(?:h(?:ap(?:ter)?)?)?|x))(?<chapter>\d{2,3}(?!\d+))(?<splitchapter>[a-d])(?:[ _.])))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SplitChaptersRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>[^\]]+)\][-_. ]?)?(?<title>[^\[\]()]+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_. ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:Ch(?:ap(?:ter)?)?\.?[-_. ]*(?<chapter>\d{1,4})|C[-_. ]?(?<chapter>\d{2,4}))(?<splitchapter>[a-d])(?=[-_. ()\[\]]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SplitChapterLetterRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>[^\]]+)\][-_. ]?)?(?<title>[^\[\]()]+?)[-_. ]+(?<!\d[-.])(?<chapter>\d{1,4})(?<splitchapter>[ab])(?=[-_. ()\[\]]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex BareSplitChapterLetterRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>[^\]]+)\][-_. ]?)?(?<title>.+?\bNo\.?[-_. ]*\d{1,4}[-_. ]+Facsimile[-_. ]+Edition)[-_. ]+(?<absolutechapter>(?<!\d)\d{2,4}(\.\d{1,2})?)(?!\d|[ip])(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex FacsimileEditionAbsoluteChapterRegex();

        // Split chapters with "Part X of Y" format, with optional volume (Title.v01.Ch.012.Part.1.of.3 or Title - Chapter 12 Part 1 of 3)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_ ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<chapter>\d{1,4})[-_. ]+\(?(?:Part|Pt\.?)[-_. ]?(?<splitpart>\d{1,2})[-_. ]+(?:of[-_. ]?)(?<splittotal>\d{1,2})\)?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SplitChapterPartOfTotalRegex();

        // Split chapters with X/Y format, with optional volume (Title.v02.Ch.008[1/3] or Title c012 [2/3])
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_ ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<chapter>\d{1,4})[-_. ]*[(\[]?(?<splitpart>\d{1,2})[/\\](?<splittotal>\d{1,2})[)\]]?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SplitChapterPartSlashTotalRegex();

        // Split chapters with "Part X/Y" format (Title.v05.Ch.015.Part.2/3)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_ ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<chapter>\d{1,4})[-_. ]+(?:Part[-_. ]?)(?<splitpart>\d{1,2})[/\\](?<splittotal>\d{1,2})", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SplitChapterPartSlashRegex();

        // Split chapters with "Part X" only (no total), with optional volume (Title.v04.Ch.009.Part.1 or Title.v04.Ch.009.Fade.Out.Part.1)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_ ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<chapter>\d{1,4})(?:[-_. ]+[A-Za-z]+)*[-_. ]+\(?(?:Part|Pt\.?)[-_. ]?(?<splitpart>\d{1,2})\)?(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SplitChapterPartOnlyRegex();

        // Split chapters with letter-based Part (Part.A, Part.B, Part.C) or Side (Side.A, Side.B), with optional volume
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_ ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<chapter>\d{1,4})[-_. ]+(?:Part|Side)[-_. ]?(?<splitpart>[A-Da-d])(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SplitChapterPartLetterRegex();

        // Split chapters with decimal notation and volume (Title.v01.Ch.3.2, Title_v02_Ch.25.1)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:V(?:ol(?:ume)?)?\.?\s*)(?<volume>(?<!\d+)\d{1,3}(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?\.?\s*)(?<chapter>\d{1,4}\.[1-46-9])(?!\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SplitChapterDecimalWithVolumeRegex();

        // Split chapters with decimal notation without volume (Title - c012.1, Title Chapter 12.2, Title - 012.3)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<absolutechapter>\d{1,4}\.[1-46-9])(?!\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SplitChapterDecimalRegex();

        // Chapters without a title, Single (V01C05, 1x05)
        [GeneratedRegex(@"^(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:[-_ ]?(?:C(?:h(?:ap(?:ter)?)?)?|x))(?<chapter>\d{2,3}(?!\d+))))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersNoTitleSingleRegex();

        // Anime - [SubGroup] Title Absolute (Volume+Chapter)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+))(?:[-_. ])+\((?:(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}(?<chapter>\d{2}(?!\d+))))(?:v\d+)?(?:\)(?!\d+)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleAbsoluteVolumeChapterParenRegex();

        // Anime - [SubGroup] Title Absolute - Volume+Chapter
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+))(?:[-_. ](?<![()\[!]))+(?:(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}(?<chapter>\d{2}(?!\d+))))(?:v\d+)?(?:[_. ](?!\d+)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleAbsoluteVolumeChapterDashRegex();

        // Anime - [SubGroup] Title Volume+Chapter
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:[-_\W](?<![()\\[!]))+(?:(?:V(?:ol(?:ume)?)?[-_. ]?(?<volume>(?<!\d+)\d{1,3}(?!\d+))|(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?![ ]-[ ]))[-_. ]*(?:(?:C(?:h(?:ap(?:ter)?)?)?|x)[-_. ]?(?<chapter>\d{2,3}(?:\.\d{1,2}(?!\d|\.\d))?(?!\d+))(?:-(?<chapter>\d{2,3}(?!\d+)))?)+)(?:[-_. ](?<absolutechapter>\d{3,4}))?(?:v\d+)?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleVolumeChapterRegex();

        // Anime - [SubGroup] Title Chapter Absolute Chapter Number
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?))(?:[-_. ]*(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+)))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleChapterAbsoluteRegex();

        // Anime - [SubGroup] Title Absolute Chapter Number + Volume+Chapter
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?<absolutechapter>\d{2,3}(\.\d{1,2})?))+(?:_|-|\s|\.)+\(?(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}(?<chapter>\d{2}(?!\d+)))+)\)?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleAbsolutePlusVolumeChapterRegex();

        // Anime - [SubGroup] Title Volume+Chapter + Absolute Chapter Number
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:V?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}(?<chapter>\d{2}(?!\d+))){2,})(?:(?:_|-|\s|\.)+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+|\-[a-z])))*.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleMultiChapterPlusAbsoluteRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:V?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}(?<chapter>\d{2}(?!\d+)))+)(?:(?:_|-|\s|\.)+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+|\-[a-z])))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleVolumePlusAbsoluteRegex();

        // Anime - [SubGroup] Title with trailing number Absolute Chapter Number - Batch separated with tilde
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?[^-]+?)(?:(?<![-_. ]|\b[0]\d+) - )[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+))\s?~\s?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+))(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleBatchTildeRegex();

        // Anime - [SubGroup] Title with volume number in brackets Absolute Chapter Number
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>[^-]+?)[_. ]+?\((?:V(?:ol(?:ume)?)?)[_. ](?<volume>\d+)\)[-_. ]+?(?:[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleVolumeBracketsRegex();

        // Anime - [SubGroup] Title with trailing 3-digit number and sub title - Absolute Chapter Number
        [GeneratedRegex(@"^\[(?<subgroup>[^\]]+?)\][-_. ]?(?<title>[^]]+?)(?:[-_. ]{3}?(?<absolutechapter>\d{2}(\.\d{1,2})?(?!-?\d+|-[a-z]+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleTrailing3DigitSubtitleRegex();

        // Anime - [SubGroup] Title with trailing number Absolute Chapter Number
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>[^-]+?)(?:(?<![-_. ]|\b[0]\d+) - )(?:[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleTrailingNumberAbsoluteRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+V(?:ol(?:ume)?)?\.?[_. ]?(?<volume>(?<!\d)\d{1,3})(?:[_. ]*(?<list>,)[_. ]*(?:V(?:ol(?:ume)?)?\.?[_. ]?)?(?<volume>\d{1,3})(?!\d))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex CommaVolumeListRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+\(?V(?:ol(?:ume)?)?\.?[_. ]?(?<volumeitem>(?<![0-9])[0-9]{1,3}(?:-V?[0-9]{1,3})?)(?:[_. ]*(?<list>,|[&+](?=[_. ]*V))[_. ]*(?:V(?:ol(?:ume)?)?\.?[_. ]?)?(?<volumeitem>[0-9]{1,3}(?:-V?[0-9]{1,3})?)(?![0-9a-z]))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex VolumeRangeListRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+\(?V(?:ol(?:ume)?)?\.?[_. ]?(?<volumeitem>(?<![0-9])[0-9]{1,3}(?:-V?[0-9]{1,3})?)(?:[_. ]*(?<list>,|[&+＋])[_. ]*V(?:ol(?:ume)?)?\.?[_. ]?(?<volumeitem>[0-9]{1,3}(?:-V?[0-9]{1,3})?))*(?:[_. ]*[&+＋][_. ]*(?:C(?:h(?:ap(?:ter)?)?)?\.?[_. ]?)?(?<packchapteritem>[0-9]{3,4}(?:\.[0-9]{1,2})?(?:-[0-9]{3,4}(?:\.[0-9]{1,2})?)?)|[_. ]*,[_. ]*(?:C(?:h(?:ap(?:ter)?)?)?\.?[_. ]?(?<packchapteritem>[0-9]{3,4}(?:\.[0-9]{1,2})?(?:-[0-9]{3,4}(?:\.[0-9]{1,2})?)?)|(?<packchapteritem>[0-9]{3,4}(?:\.[0-9]{1,2})?-[0-9]{3,4}(?:\.[0-9]{1,2})?|[0-9]{4}(?:\.[0-9]{1,2})?)))(?![0-9a-z])", RegexOptions.IgnoreCase)]
        private static partial Regex VolumePackWithChaptersRegex();

        [GeneratedRegex(@"[-_. ]+[0-9]{3,4}-[0-9]{3,4}[-_. ]+as[-_. ]*$", RegexOptions.IgnoreCase)]
        private static partial Regex CompiledChapterRangeRegex();

        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)[-_. ]+(?:V(?:ol(?:ume)?)?|T(?:ome)?|Том[а]?)\.?[_. ]?(?<volume>(?<!\d)\d{1,3})(?:(?:[-~](?:V(?:ol(?:ume)?)?|T(?:ome)?|Том[а]?)?|[-_. ]{1,3}(?:V(?:ol(?:ume)?)?|T(?:ome)?|Том[а]?))\.?(?<volume>\d{1,3})(?!\d))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SubGroupMultiVolumePackRegex();

        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)(?:\W+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))\W+(?:(?:Part\W?|p)(?<volumepart>\d{1,2}(?!\d+)))+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SubGroupPartialVolumePackRegex();

        // Anime - [SubGroup] Title with trailing number V## (Full volume)
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)[-_. ]+(?:V(?:ol(?:ume)?)?|T(?:ome)?|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]?(?<volume>(?<!\d+)\d{1,3}(?![cx]?\d+))(?![-~]\d)(?![-_. ]*C(?:h(?:ap(?:ter)?)?)?[-_. ]?\d).+?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleFullVolumeRegex();

        // Anime - [SubGroup] Title with trailing number Absolute Chapter Number (3 digit)
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>[^-]+?)(?:(?<![-_. ]|\b[0]\d+)[_ ]+)(?:[-_. ]?(?<absolutechapter>\d{3}(\.\d{1,2})?(?!\d+|-[a-z]+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleTrailing3DigitAbsoluteRegex();

        // Anime - [SubGroup] Title - Absolute Chapter Number
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)(?:(?<!\b[0]\d+))(?:[. ]-[. ](?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-])))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleDashAbsoluteRegex();

        // Anime - [SubGroup] Title Absolute Chapter Number - Absolute Chapter Number (batches)
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)(?:(?<!\b[0]\d+))(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-]))[. ]-[. ](?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-]))(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleBatchRangeRegex();

        // Comic - [SubGroup] Title Issue(s) #X-Y
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)[-_. ]+Issues?[-_. ]?#?(?<absolutechapter>\d{1,4}(\.\d{1,2})?)(?:[-~](?<absolutechapter>\d{1,4}(\.\d{1,2})?))?(?:[-_. ]+\(?(?:S\d+|V\d+)\)?)?.*?(?<hash>[(\[]\w{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ComicSubGroupIssueRegex();

        // Anime - [SubGroup] Title Absolute Chapter Number
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)[-_. ]+\(?(?:[-_. ]?#?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|-[a-z]+|\.\d|[ ]?[巻권卷册話화话]))(?:[-~](?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))?)+\)?(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeSubGroupTitleAbsoluteRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+\(?(?:V(?:ol(?:ume)?)?[-_. ]?(?<volume>(?<!\d)\d{1,3})-(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>\d{1,3})[-_. ]*(?!C2C)C(?:h(?:ap(?:ter)?)?)?[-_. ]?|(?<volume>(?<!\d)\d{1,3})-(?<volume>\d{1,3})[-_. ]*x)(?<chapter>\d{1,5}(?!\d))(?:(?:[-_. ]*x|-|[-_. ]*(?=C(?!2C)))(?!C2C)(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)?(?<chapter>\d{1,5}(?!\d)))*", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex VolumeRangeChapterRangeRegex();

        // Multi-chapter Repeated (V01C05 - V01C06, v07.Ch.022 - v07.Ch.023, v42.Ch.10688 - Ch.10692)
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,3}(?!\d+))[-_. ]*(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?){1,2}(?<chapter>\d{1,5}(?!\d+)))(?:(?:[-_\W](?<![()\[!]))+(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?:\d{1,3}[-_. ]*)?)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>\d{1,5}(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiChapterRepeatedVRegex();

        // Multi-chapter Repeated (1x05 - 1x06)
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:x{1,2}(?<chapter>\d{1,3}(?!\d+)))+){2,}", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiChapterRepeatedXRegex();

        // Single chapters with a title followed by ".0/.5 [SP|Extra|Omake]"
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*)?(?<chapter>\d{1,4}\.[05])(?<special>[-_. ]*\[(?:SP|Extra|Omake)\]))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SingleChapterSpecialPointFiveRegex();

        // Single chapters with trailing info in slashes
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*(?<chapter>\d{2,3}(?!\d+|(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_|-){1,2}\d+))).+?(?:\[.+?\])(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SingleChapterTrailingSlashRegex();

        // Anime - Title Volume ChapterNumber + Absolute Chapter Number [SubGroup]
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|-){1,2}[-_. ]*(?<chapter>(?<!\d+)\d{2}(?!\d+)))+)[-_. (]+?(?:[-_. ]?(?<absolutechapter>(?<!\d+)\d{3}(\.\d{1,2})?(?!\d+|[pi])))+.+?\[(?<subgroup>.+?)\](?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeTitleVolumeChapterAbsoluteSubGroupRegex();

        // Multi-Chapter with trailing info in slashes
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*(?<chapter>\d{2,3}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*(?<chapter>\d{2,3}(?!\d+)))+).+?(?:\[.+?\])(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiChapterTrailingSlashRegex();

        // Anime - Title Absolute Chapter Number [SubGroup] [Hash]? (Series Title Chapter 99-100)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]Chapter(?:[-_. ]+(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:.+?)\[(?<subgroup>.+?)\].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeTitleChapterSubGroupHashRegex();

        // Anime - Title Absolute Chapter Number [SubGroup] [Hash]
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:_|-|\s|\.)+(?<absolutechapter>\d{3}(\.\d{1,2})(?!\d+)))+(?:.+?)\[(?<subgroup>.+?)\].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeTitleAbsolute3DigitSubGroupHashRegex();

        // Anime - Title Absolute Chapter Number (Year) [SubGroup]
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{2}(?!\d+))[-_. ](\(\d{4}\))[-_. ]\[(?<subgroup>.+?)\]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeTitleAbsoluteYearSubGroupRegex();

        // Anime - Title with trailing number, Absolute Chapter Number and hash
        [GeneratedRegex(@"^(?<title>[^-]+?)(?:(?<![-_. ]|\b[0]\d+) - )(?:[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeTitleTrailingAbsoluteHashRegex();

        // Anime - Title Absolute Chapter Number [Hash]
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:_|-|\s|\.)+(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|\.\d)))+(?:[-_. ]+(?<special>special|ova|ovd))?[-_. ]+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeTitleAbsoluteHashRegex();

        // Chapters with releasedate AND volume/chapter number, capture volume/chapter only
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<releasedate>\d{4}\W+[0-1][0-9]\W+[0-3][0-9])(?!\W+[0-3][0-9])[-_. ](?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+)))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x)(?<chapter>(?<!\d+)(?:\d{1,3})(?!\d+)))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersReleaseDateVolumeChapterOnlyRegex();

        // Chapters with releasedate AND volume/chapter number
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<releaseyear>\d{4})\W+(?<releasemonth>[0-1][0-9])\W+(?<releaseday>[0-3][0-9])(?!\W+[0-3][0-9]).+?(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+)))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x)(?<chapter>(?<!\d+)(?:\d{1,3})(?!\d+)))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersReleaseDateVolumeChapterRegex();

        // Chapters with absolute chapter number AND releasedate (TJET Wrestling)
        [GeneratedRegex(@"^(?<title>.+?)?[-_. ](?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)\d{2,3}(?!\d+))[-_. ](?<releaseyear>\d{4})\W+(?<releasemonth>[0-1][0-9])\W+(?<releaseday>[0-3][0-9])(?!\W+[0-3][0-9]).+?(?:\[[a-z]+\])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersAbsoluteReleaseDateRegex();

        // Single or multi chapter releases with multiple titles (Title1 / Title2 / ... / V1C1-2 of 6)
        [GeneratedRegex(@"^((?<title>.*?)[ ._]\/[ ._])+\(?V(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)?[ ._]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+))(?:-(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))?(?:[ ._]of[ ._](?<chaptercount>\d{1,2}))?\)?[ ._][\(\[]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiTitleVolumeChapterRegex();

        // Multi-chapter with title (V01C99-100, V01C05-06, V01.Ch.009-010, V22.Ch.5363-5366)
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)(?:\d{1,3})(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>\d{2,4}(?!\d+))(?:-(?<chapter>\d{2,4}(?!\d+)))+(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiChapterTitleVCRangeRegex();

        // Multi-chapter with title (V01C05-06, V01C05-6, V01.Ch.05-06)
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:(?:V(?:ol(?:ume)?)?|Band|Bd\.|Tom[eo])[-_. ]?)(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))[-_. ]*(?:(?:C(?:h(?:ap(?:ter)?)?)?|Cap(?:[íi]tulo|\.)?|Kap(?:itel|\.)?)[-_. ]?)(?<chapter>\d{1,2}(?!\d+))(?:-(?<chapter>\d{1,2}(?!\d+)))+(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiChapterTitleSEShortRangeRegex();

        // Chapters with Chinese and English title
        [GeneratedRegex(@"^(?<title>[\u4E00-\u9FCC]+)[_. ](?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}[-_. ]*(?<chapter>\d{2,3}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*(?<chapter>\d{2,3}(?!\d+)))*)(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersChineseEnglishTitleRegex();

        // Chapters with a title, Single chapters (V01C05, V01.Ch.05, 1x05, etc) & Multi-chapter (V01C05-06, V01C05C06)
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?(?<volume>(?<!\d+)(?:\d{1,3})(?!\d+))[-_. ]*|(?<volume>(?<!\d+)0\d{1,2}(?!\d+))[-_. ]*|(?<volume>(?<!\d+|\bNo\.?[-_. ]*)(?:\d{1,3})(?!\d+))(?=\W?x))(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}[-_. ]*(?<chapter>\d{2,4}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*(?<chapter>\d{2,4}(?!\d+)))*)(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersTitleSingleMultiRegex();

        // Chapters with year prefix, Single (Y2016C05, 2016.C05, etc) - treats 4-digit as year metadata, chapter as absolute
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<releaseyear>(?<!\d+)(?:\d{4})(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?|\WC(?:h(?:ap(?:ter)?)?)?|_){1,2}(?<absolutechapter>\d{2,4}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|\WC(?:h(?:ap(?:ter)?)?)?|_){1,2}(?<absolutechapter>\d{2,3}(?!\d+)))*)\W?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersTitle4DigitVolumeSRegex();

        // Chapters with year prefix using x separator (2016x05, etc) - treats 4-digit as year metadata, chapter as absolute
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?<releaseyear>(?<!\d+)(?:\d{4})(?!\d+))(?:x|\Wx){1,2}(?<absolutechapter>\d{2,4}(?!\d+))(?:(?:\-|x|\Wx|_){1,2}(?<absolutechapter>\d{2,3}(?!\d+)))*)\W?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersTitle4DigitVolumeXRegex();

        // Chapters with a title, Single chapters (v01.05)
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)(?:\d{2})(?!\d+))(?:\.)(?<chapter>\d{2,3}(?!\d+))(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersTitleDotSeparatorRegex();

        // Multi-volume pack
        [GeneratedRegex(@"^(?<title>(?:(?!第?\d{1,3}[-‐~～]\d{1,3}[巻권卷册]|第\d{1,3}巻).)+?)(Complete Series)?[-_. ]+(?:V(?:ol(?:ume)?s?)?|T(?:om[eo]s?)?|Band|Bände|Bd\.?|Books|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[_. ]{0,2}(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:(?:(?:[-_. ]{1}|[-_. ]{3}|[ ]?[–—~][ ]?|[ ](?:to|à|bis)[ ])(?:(?:V(?:ol(?:ume)?)?|T(?:om[eo])?|Band|Bd)\.?)?[_. ]?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+)))+|(?<list>[ ]?[+&][ ]?)(?:(?:V(?:ol(?:ume)?)?|T(?:om[eo])?|Band|Bd)\.?)?[_. ]?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+)))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MultiVolumePackRegex();

        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+Том[а]?[-_. ]?(?<volume>\d{1,3})[-_. ]+(?<chapter>\d{1,4})-(?<chapter>\d{1,4})[-_. ]+Глав[аы](?=$|[-_. (\[])", RegexOptions.IgnoreCase)]
        private static partial Regex RussianPostfixChapterRangeRegex();

        // Partial volume pack
        [GeneratedRegex(@"^(?<title>.+?)(?:\W+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))\W+(?:(?:(?:Part|Vol)\W?|(?<!\d+\W+)C(?:h(?:ap(?:ter)?)?)?|p)(?<volumepart>\d{1,2}(?!\d+)))+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex PartialVolumePackRegex();

        // Anime - 4 digit absolute chapter number in batch (1017-1088)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?\(?(?<absolutechapter>\d{4}(\.\d{1,2})?(?!\d+))[-](?<absolutechapter>\d{4}(\.\d{1,2})?(?!\d+))\)?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex Anime4DigitAbsoluteBatchRegex();

        // Anime - 4 digit absolute chapter number
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?(?<absolutechapter>\d{4}(\.\d{1,2})?(?!\d+))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex Anime4DigitAbsoluteRegex();

        // Anime - Title 4-digit Absolute Chapter Number [SubGroup]
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{4}(?!\d+))[-_. ]\[(?<subgroup>.+?)\]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex AnimeTitle4DigitAbsoluteSubGroupRegex();

        // Mini-Series with year in title, treated as volume 1
        [GeneratedRegex(@"^(?<title>.+?\d{4})(?:\W+(?:(?:Part\W?|C(?!h))(?<chapter>\d{1,2}(?!\d+))(?!(?!v\d)[a-z]))+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MiniSeriesYearInTitleRegex();

        // Mini-Series multi chapters labelled as C1-C2
        [GeneratedRegex(@"^(?<title>.+?)(?:[-._ ][cC])(?<chapter>\d{2,3}(?!\d+))(?:(?:\-?[cC])(?<chapter>\d{2,3}(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MiniSeriesMultiChapterCRegex();

        // Mini-Series with chapter and release date (Korean format: Title.CXX.YYMMDD → Title.CXX.YYYY.MM.DD after preprocessing)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:C(?:h(?:ap(?:ter)?)?)?|E)[-_. ]?(?<chapter>\d{1,4})[-_. ]+\d{4}[-_. ]+[0-1][0-9][-_. ]+[0-3][0-9]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MiniSeriesChapterReleaseDateRegex();

        // Chapters with releasedate and part (2018.04.28.Part.2)
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<releaseyear>\d{4})[-_. ]+(?<releasemonth>[0-1][0-9])[-_. ]+(?<releaseday>[0-3][0-9])(?![-_. ]+[0-3][0-9])[-_. ]+Part[-_. ]?(?<part>[1-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChaptersReleaseDatePartRegex();

        // 3-digit volume number (Title.V001C01)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{3}(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{2}(?!\d+))(?:-[cx](?<chapter>(?<!\d+)\d{2}(?!\d+)))?([_. ]|$)(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ThreeDigitVolumeRegex();

        // Mini-Series, chapters labelled as XofY
        [GeneratedRegex(@"^(?<title>.+?)(?:\W+(?:(?<chapter>(?<!\d+)\d{1,2}(?!\d+))of\d+)+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MiniSeriesXofYRegex();

        // Supports Volume 01 Chapter 03
        [GeneratedRegex(@"(?:.*(?:""|^))(?<title>.*?)(?:[-_\W](?<![()\[]))+(?:\W?Volume\W?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)+(?:Chapter\W)(?:[-_. ]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex VolumeChapterExplicitRegex();

        [GeneratedRegex(@"^(?!.*?(?<![a-z])(?:V(?:ol(?:ume)?)?|Band|Bd|Tom[eo])\.?[-_ ]*\d.*?Chapter)(?<title>.+?)[-_. ]+Chapter[._ ]+(?<chapter>\d{1,4}(?:\.\d{1,2})?)[_. ]+Volume[._ ]+(?<volume>\d{1,3})(?=$|[-_. (\[])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex ChapterVolumeExplicitRegex();
    }
}
