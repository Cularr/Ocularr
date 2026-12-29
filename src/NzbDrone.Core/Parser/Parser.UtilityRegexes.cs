using System.Text.RegularExpressions;

namespace NzbDrone.Core.Parser
{
    public static partial class Parser
    {
        internal const string SourceResolutionWidth = @"(?<=[(\[](?:[^)\]]*-)?(?i:Digital|eBook officiel)[ -])(?<width>\d{3,4})(?=[)\]])";

        // ==================== SpecialChapterTitleRegex ====================

        [GeneratedRegex(@"(?:C(?:h(?:apter)?)?|C)\.?\s*\d+(?:\.\d+)?[\s.\-]+(?<chaptertitle>.+?)(?:[\s.\-](?:(?:Scan|Retail|Hybrid|Digital|WebRip|Master|CAM|SD|LQ|MQ|HD|HQ|FHD|UHD|Vector)(?:[\s.\-]?)){1,2}(?=[\s.\-\(\[\{]|$)|\s*[\(\[\{]|\-[A-Z][A-Za-z0-9]+$|\.\w{2,4}$|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SpecialChapterTitleCXXRegex();

        [GeneratedRegex(@"(?:V(?:ol(?:ume)?)?|T(?:ome)?)\.?\s*\d+[\s.\-]+(?:C(?:h(?:apter)?)?|C)\.?\s*\d+(?:\.\d+)?[\s.\-]+(?<chaptertitle>.+?)(?:[\s.\-](?:Scan|Retail|Hybrid|Digital|WebRip|Master)(?:[\s.\-]?(?:CAM|SD|LQ|MQ|HD|HQ|FHD|UHD|Vector))?|\s*[\(\[\{]|\-[A-Z][A-Za-z0-9]+$|\.\w{2,4}$|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SpecialChapterTitleSpecialRegex();

        [GeneratedRegex(@"(?:V(?:ol(?:ume)?)?|T(?:ome)?)\.?\s*\d+[\s.\-]+(?:Special|Extra|Bonus|Omake)[\s.\-]+(?<chaptertitle>.+?)(?:[\s.\-](?:Scan|Retail|Hybrid|Digital|WebRip|Master)(?:[\s.\-]?(?:CAM|SD|LQ|MQ|HD|HQ|FHD|UHD|Vector))?|\s*[\(\[\{]|\-[A-Z][A-Za-z0-9]+$|\.\w{2,4}$|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex SpecialChapterTitleSpecialDesignatorRegex();

        // ==================== RejectHashedReleasesRegexes ====================

        [GeneratedRegex(@"^[0-9a-zA-Z]{32}")]
        private static partial Regex RejectHashedMd5Regex();

        [GeneratedRegex(@"^[a-z0-9]{24}$")]
        private static partial Regex RejectHashedLowerCase24Regex();

        [GeneratedRegex(@"^[A-Z]{11}\d{3}$")]
        private static partial Regex RejectHashedNZBGeekUpperRegex();

        [GeneratedRegex(@"^[a-z]{12}\d{3}$")]
        private static partial Regex RejectHashedNZBGeekLowerRegex();

        [GeneratedRegex(@"^Backup_\d{5,}S\d{2}-\d{2}$")]
        private static partial Regex RejectHashedBackupRegex();

        [GeneratedRegex(@"^123$")]
        private static partial Regex RejectHashed123Regex();

        [GeneratedRegex(@"^abc$", RegexOptions.IgnoreCase)]
        private static partial Regex RejectHashedAbcRegex();

        [GeneratedRegex(@"^abc[-_. ]xyz", RegexOptions.IgnoreCase)]
        private static partial Regex RejectHashedAbcXyzRegex();

        [GeneratedRegex(@"^b00bs$", RegexOptions.IgnoreCase)]
        private static partial Regex RejectHashedB00bsRegex();

        [GeneratedRegex(@"^\d{6}_\d{2}$")]
        private static partial Regex RejectHashed170424Regex();

        [GeneratedRegex(@"^[0-9a-zA-Z]{30}")]
        private static partial Regex RejectHashedMixed30Regex();

        [GeneratedRegex(@"^[0-9a-zA-Z]{26}")]
        private static partial Regex RejectHashedMixed26Regex();

        [GeneratedRegex(@"^[0-9a-zA-Z]{39}")]
        private static partial Regex RejectHashedMixed39Regex();

        [GeneratedRegex(@"^[0-9a-zA-Z]{24}")]
        private static partial Regex RejectHashedMixed24Regex();

        // ==================== VolumeFolderRegexes ====================

        [GeneratedRegex(@"^(Volume[ ._-]*\d+|Specials)$")]
        private static partial Regex VolumeFolderPatternRegex();

        // ==================== Other Utility Regexes ====================

        // Reversed title detection - detects reversed source, quality, and chapter/volume markers
        // Sources reversed: nacS (Scan), liaiteR (Retail), dirbyH (Hybrid), latigiD (Digital), piRbeW (WebRip), retsaM (Master)
        // Quality reversed: DH (HD), DHF (FHD), DHU (UHD), QM (MQ), QH (HQ), QHU (UHQ), QL (LQ), DS (SD)
        // Chapter/Volume reversed: hC (Ch), retpahC (Chapter), loV (Vol)
        [GeneratedRegex(@"(?:^|[-._ ])(?:nacS|liaiteR|dirbyH|latigiD|piRbeW|retsaM|\d+[. ]hC|\d+[. ]loV|\d{2,3}C-?\d{1,2}V)(?:[-._ ]|$)")]
        private static partial Regex ReversedTitleRegex();

        // Percent in text
        [GeneratedRegex(@"(?<=\b\d+)%")]
        private static partial Regex PercentRegex();

        // Six digit release date
        [GeneratedRegex(@"(?<=[_.-])(?<releasedate>(?<!\d)(?<releaseyear>[1-9]\d{1})(?<releasemonth>[0-1][0-9])(?<releaseday>[0-3][0-9]))(?=[_.-])", RegexOptions.IgnoreCase)]
        private static partial Regex SixDigitReleaseDateRegex();

        // Clean quality brackets
        [GeneratedRegex(@"\[[a-z0-9 ._-]+\]$", RegexOptions.IgnoreCase)]
        private static partial Regex CleanQualityBracketsRegex();

        // Year in title
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:\((?<year>\d{4})\)(?=[ ]\(\d{4}\)$)|[\(\[]?(?<!(?:19|20)\d{2}s?[-–—])(?<year>\d{4})(?![\ds]|[-–—](?:19|20)\d{2}|[^{}]*\})[\]\)]?(?!.*[-_. ][\(\[]?\d{4}(?!\d|[^{}]*\})))", RegexOptions.IgnoreCase)]
        private static partial Regex YearInTitleRegex();

        // Title components
        [GeneratedRegex(@"^(?:(?<title>.+?)\s*\((?<title>.+?)\)|(?<title>.+?)(?:\s*\|\s*(?<title>.+?))+|(?<title>.+?)\s+AKA\s+(?<title>.+?)|(?<title>.+?)(?:\s+/\s+(?<title>.+?))+|(?<title>.+?)\s*/\s*(?<title>[^/]+))(?:\s*/\s*)?$", RegexOptions.IgnoreCase)]
        private static partial Regex TitleComponentsRegex();

        // Part in parentheses
        [GeneratedRegex(@"\(\d+\)$")]
        private static partial Regex PartRegex();

        // Punctuation
        [GeneratedRegex(@"[^\w\s]")]
        private static partial Regex PunctuationRegex();

        // Article words
        [GeneratedRegex(@"^(a|an|the)\s", RegexOptions.IgnoreCase)]
        private static partial Regex ArticleWordRegex();

        // Special chapter words
        [GeneratedRegex(@"\b(part|special|edition|christmas)\b\s?", RegexOptions.IgnoreCase)]
        private static partial Regex SpecialChapterWordRegex();

        // Duplicate spaces
        [GeneratedRegex(@"\s{2,}")]
        private static partial Regex DuplicateSpacesRegex();

        // Volume folder
        [GeneratedRegex(@"^(?:V(?:ol(?:ume)?)?|T(?:ome)?|Sezon|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]*(?<volume>(?<!\d+)\d{1,4}(?!\d+))(?:[_. ]+(?!\d+)|$)|^(?:제[ ]?)?(?<volume>\d{1,4})[ ]?권$", RegexOptions.IgnoreCase)]
        private static partial Regex VolumeFolderRegex();

        [GeneratedRegex(@"^V(?:ol(?:ume)?)?\.?[-_ ]*(?<volume>\d{1,3})[_. ]+C(?:h(?:ap(?:ter)?)?)?\.?[-_ ]*(?<chapter>\d{1,4})(?=$|[ _]+[-(\[])", RegexOptions.IgnoreCase)]
        private static partial Regex VolumeChapterFolderRegex();

        // Simple chapter number
        [GeneratedRegex(@"^(?:C(?:h(?:ap(?:ter)?)?)?|x|제[ ]?)?(?<chapter>(?<!\d+)\d{1,3}(?!\d+))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x|-)(?<chapter>(?<!\d+)\d{1,3}(?!\d+)))?[화회]?(?:[_. ](?!\d+)(?<remaining>.+)|$)", RegexOptions.IgnoreCase)]
        private static partial Regex SimpleChapterNumberRegex();

        // Korean chapter number: XX화, XX회
        [GeneratedRegex(@"\d[ ]?[화회](?=$|[-_. (\[])")]
        private static partial Regex KoreanChapterNumberRegex();

        // Request info
        [GeneratedRegex(@"^(?:\[.+?\])+")]
        private static partial Regex RequestInfoRegex();

        // Multi language
        [GeneratedRegex(@"[-_. \[](?<multi>multi|multilang|multilanguage)[-_. \]]", RegexOptions.IgnoreCase)]
        private static partial Regex MultiRegex();

        // ==================== RegexReplace Patterns ====================

        // Normalize - removes articles, special characters
        [GeneratedRegex(@"((?:\b|_)(?<!^)([aà](?!$)|an|the|and|or|of)(?!$)(?:\b|_))|\W|_", RegexOptions.IgnoreCase)]
        private static partial Regex NormalizeRegex();

        [GeneratedRegex(@"[\(\[{]\s*(?:19|20)\d{2}\s*[-~]\s*(?:19|20)\d{2}\s*[\)\]}]")]
        private static partial Regex YearRangeRegex();

        [GeneratedRegex(@"\b(?:19|20)\d0(?=s\b)|(?<![\p{L}\p{N}])\d{1,3}(?=(?:st|nd|rd|th)[ ](?!Issue\b|(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\p{L}*[ ]\d)\p{L})|(?<![\p{L}\p{N}])\d{2,3}(?=[ ]Page[ ]Giant\b)|(?<=(?:^|[ ._])T)\d{1,2}(?=[ ._](?-i:v)\d{2,3}(?!\d))", RegexOptions.IgnoreCase)]
        private static partial Regex TitleWordNumberRegex();

        [GeneratedRegex(SourceResolutionWidth)]
        private static partial Regex SourceResolutionNumberRegex();

        [GeneratedRegex(@"(?<=\S[ ])(?:19|20)\d{2}(?=[ ](?:digital|c2c|scan)\b)", RegexOptions.IgnoreCase)]
        private static partial Regex YearBeforeSourceRegex();

        [GeneratedRegex(@"\((?<range>(?:(?:Ch(?:apter)?|Vol(?:ume)?)\.?\s*)?\d{1,4}\s*-\s*\d{1,4})\)|\[(?<range>(?:Ch(?:apter)?|Vol(?:ume)?)\.?\s*\d{1,4}\s*-\s*\d{1,4})\]", RegexOptions.IgnoreCase)]
        private static partial Regex BracketedRangeRegex();

        [GeneratedRegex(@"[\(\[{]\s*[\)\]}]")]
        private static partial Regex EmptyBracketsRegex();

        [GeneratedRegex("_+")]
        private static partial Regex UnderscoresRegex();

        [GeneratedRegex(@"(?<![a-z])(?:V(?:ol(?:ume)?)?|T(?:ome)?)\.?[-_. ]?\d|巻|권|卷|册|เล่ม|Том", RegexOptions.IgnoreCase)]
        private static partial Regex VolumeMarkerRegex();

        // Simple title - removes quality/resolution info
        [GeneratedRegex(@"(?:(480|540|576|720|1080|1440|2160)[ip]|(?:x[\W_]?26[456]|(?<![a-z0-9])h[\W_]?26[456])|DD\W?5\W1|[<>?*]|848x480|1280x720|1920x1080|3840x2160|4096x2160|(?<![a-f0-9])(8|10)[ -]?bit|(?<word>(?<![a-z])(?:WebRip|Scan|Retail|Hybrid|Digital|Master)(?:[-_. ]?(?:CAM|SD|HD|FHD|UHD|Vector|ELQ|LQ|MQ|HQ|UHQ))?(?![a-z])|(?<![a-z])(?:CAM|SD|HD|FHD|UHD|Vector)(?:[-_. ]?(?:WebRip|Scan|Retail|Hybrid|Digital|Master))?(?![a-z])|(?<![a-z0-9])(?:C2C|CTC)(?![a-z0-9])))\s*?", RegexOptions.IgnoreCase)]
        private static partial Regex SimpleTitleRegex();

        [GeneratedRegex(@"^(?:\[[^\]]*\][-_. ]*)+")]
        private static partial Regex LeadingSubGroupRegex();
    }
}
