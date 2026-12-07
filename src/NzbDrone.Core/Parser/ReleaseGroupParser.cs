using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Parser;

public static class ReleaseGroupParser
{
    private const string BracketLanguageTags = "EN|ENG|ES|DE|FR|IT|JP|KR|CN|TW|CAT|GER|FRA|FRE|ITA";

    private const string SourceTerms = "Retail|Scan|Digital|Hybrid|WebRip|Cam";

    private const string ResolutionTerms = "HD|SD|FHD|UHD|4K";

    private const string BracketGroupPattern = @"[A-Za-zÀ-ÖØ-öø-ÿ0-9](?:[A-Za-zÀ-ÖØ-öø-ÿ0-9 &.'-]*[A-Za-zÀ-ÖØ-öø-ÿ0-9])?";

    private static readonly Regex ReleaseGroupRegex = new(@"-(?<releasegroup>[A-Za-zÀ-ÖØ-öø-ÿ0-9]+(?<part2>-[A-Za-zÀ-ÖØ-öø-ÿ0-9]+)?(?!.+?(?:Retail|Scan|Digital|Hybrid|WebRip|Cam|HD|SD|FHD|UHD|4K)))(?<!(?:-EN|-ES|-DE|-FR|-IT|-JP|-KR|-CN|-TW|-CAT|-GER|-FRA|-FRE|-ITA|\d{1,2}-bit|[ ._]\d{4}-\d{2}|-\d{2})(?:\k<part2>)?)(?:\b|[-._ ]|$)|[-._ ](?<bracket>\[)(?!(?:" + BracketLanguageTags + @")\])(?<releasegroup>" + BracketGroupPattern + @")\]$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex BracketReleaseGroupRegex = new(@"^(?!(?:" + BracketLanguageTags + @")$)" + BracketGroupPattern + "$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex BracketWordSeparatorRegex = new(@"[ &.'-]+", RegexOptions.Compiled);

    private static readonly Regex SingleWordRegex = new(@"^[A-Za-zÀ-ÖØ-öø-ÿ0-9]+$", RegexOptions.Compiled);

    private static readonly Regex BracketMarkerWordRegex = new(@"^(\d{4}(-\d+)*|vol(ume)?s?\d*|v\d+|ch(apter)?s?\d*|c\d+|issues?)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex WebsiteReleaseGroupRegex = new(@"^([-a-z0-9]+\.)+(com|net|org|io|de|to|me|info|co|cc|xyz|app)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex BracketTagWordRegex = new(@"^(\d+|\d+[pi]|\d+x\d+|No|Web|Rip|Manga|Subbed|Phone|Photo|Comic|eBook|Proper|Fix|Real|Repack|English|French|Fran[cç]ais|Full|Ultra|High|Medium|Low|Very|Quality|" + BracketLanguageTags + @"|(?=\w)(" + SourceTerms + @"|Scanlation|Camera|Master)?(" + ResolutionTerms + @"|FullHD|UltraHD|2K|ELQ|VLQ|LQ|MQ|HQ|UHQ|Trash|SVG|Vector|EPS)?)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex InvalidReleaseGroupRegex = new(@"^([sevc]\d+|[0-9a-f]{8})$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex FansubReleaseGroupRegex = new(@"^(?:\[(?!\d+\]|[^\]]*コミック\])(?<subgroup>(?!\s).+?(?<!\s))\](?:_|-|\s|\.)?)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex P2PComicReleaseGroupRegex = new(
        @"(?:\(Digital(?:-Compilation)?\)\s*(?:\((?:PRE2?|" + ParserCommon.OfficialPlatforms + @")\)\s*)?\((?!(?:" + ParserCommon.OfficialPlatforms + @")\))(?<releasegroup>[^)]+)\)(?:\s*\[(?<bracketed>[^\]]+)\])?(?:\s*\([^)]*\))?$|\{Digital(?:-Compilation)?\}(?:\s*\{[^}]*\})*\s*\{(?<releasegroup>[^}]+)\}(?:\s*\[[^\]]*\])?$|___digital___(?<underscoregroup>[\w][\w-]*[\w])_$)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CoverToCoverReleaseGroupRegex = new(@"\(c2c\)(?:[\s_]*\([^)]*\))*[\s_]*\((?<releasegroup>[^)]+)\)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex PlatformReleaseGroupRegex = new(@"^(?:" + ParserCommon.OfficialPlatforms + @")$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex RawReleaseGroupRegex = new(@"\][ ]-[ ](?<releasegroup>[A-Za-z0-9]+)$", RegexOptions.Compiled);

    private static readonly Regex QualityTermRegex = new(@"^(" + SourceTerms + "|" + ResolutionTerms + ")$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex FileFormatOrMonthRegex = new(@"^(cb[rz7t]|epub|pdf|jan(uary)?|feb(ruary)?|mar(ch)?|apr(il)?|may|june?|july?|aug(ust)?|sep(t(ember)?)?|oct(ober)?|nov(ember)?|dec(ember)?)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ExceptionReleaseGroupRegexExact = new(@"(?:(?<releasegroup>Fight-BB|VARYG|E\.N\.D|KRaLiMaRKo|BluDragon|DarQ|KCRT|BEN[_. ]THE[_. ]MEN|TAoE|QxR|Vialle)\b)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ExceptionReleaseGroupRegex = new(@"(?<=[._ \[])(?<releasegroup>(Joy|ImE|UTR|t3nzin|Anime Time|Project Angel|Hakata Ramen|HONE|Vyndros|SEV|Garshasp|Kappa|Natty|RCVR|SAMPA|YOGI|r00t|EDGE2020|Celdra)(?=\]|\)))", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly RegexReplace CleanReleaseGroupRegex = new(@"^(.*?[-._ ](S\d+E\d+|V\d+(?:[-._ ]?C(?:h(?:apter)?)?\.?\d+)?|(?:Ch(?:apter)?\.?[ ]?|C\.?)\d+|\d{3})(?=[-._ ]|$))|(-(RP|1|NZBGeek|\[N-Z-B\]|Obfuscated|Scrambled|sample|Pre|postbot|xpost|Rakuv[a-z0-9]*|WhiteRev|BUYMORE|AsRequested|AlternativeToRequested|GEROV|Z0iDS3N|Chamele0n|4P|4Planet|AlteZachen|RePACKPOST))+$",
        string.Empty,
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    internal static bool IsBracketReleaseGroup(string group)
    {
        if (!BracketReleaseGroupRegex.IsMatch(group) || WebsiteReleaseGroupRegex.IsMatch(group) || InvalidReleaseGroupRegex.IsMatch(group) || PlatformReleaseGroupRegex.IsMatch(group))
        {
            return false;
        }

        var words = BracketWordSeparatorRegex.Split(group).Where(w => w.Length > 0).ToList();

        if (words.Any(w => BracketMarkerWordRegex.IsMatch(w) || FileFormatOrMonthRegex.IsMatch(w)))
        {
            return false;
        }

        return !words.All(w => BracketTagWordRegex.IsMatch(w));
    }

    public static bool HasRawReleaseGroup(string title)
    {
        return GetRawReleaseGroup(FileExtensions.RemoveFileExtension(ReleaseTitleNormalizer.NormalizeDigits(title.Trim()))) != null;
    }

    private static string GetRawReleaseGroup(string title)
    {
        var match = RawReleaseGroupRegex.Match(title);

        var group = match.Groups["releasegroup"].Value;

        if (!match.Success || group.All(char.IsDigit) || InvalidReleaseGroupRegex.IsMatch(group) || QualityTermRegex.IsMatch(group) || FileFormatOrMonthRegex.IsMatch(group))
        {
            return null;
        }

        return group;
    }

    public static string ParseReleaseGroup(string title)
    {
        title = FileExtensions.RemoveFileExtension(ReleaseTitleNormalizer.NormalizeDigits(title.Trim()));

        var coverToCoverMatch = CoverToCoverReleaseGroupRegex.Match(title);

        if (coverToCoverMatch.Success)
        {
            return coverToCoverMatch.Groups["releasegroup"].Value;
        }

        title = Parser.RemoveReleaseMarkers(title);

        var p2pMatch = P2PComicReleaseGroupRegex.Match(title);

        if (p2pMatch.Success)
        {
            var bracketed = p2pMatch.Groups["bracketed"];

            if (bracketed.Success && bracketed.Value.IsNotNullOrWhiteSpace())
            {
                return bracketed.Value;
            }

            var underscoreGroup = p2pMatch.Groups["underscoregroup"];

            if (underscoreGroup.Success)
            {
                return underscoreGroup.Value;
            }

            return p2pMatch.Groups["releasegroup"].Value;
        }

        var rawGroup = GetRawReleaseGroup(title);

        if (rawGroup != null)
        {
            return rawGroup;
        }

        var earlyFansubMatch = FansubReleaseGroupRegex.Match(title);

        if (earlyFansubMatch.Success)
        {
            var subgroup = earlyFansubMatch.Groups["subgroup"].Value;

            if (!subgroup.Contains("www.") && !WebsiteReleaseGroupRegex.IsMatch(subgroup) && !PlatformReleaseGroupRegex.IsMatch(subgroup))
            {
                return subgroup;
            }
        }

        foreach (var replace in ParserCommon.PreSubstitutionRegex)
        {
            if (replace.TryReplace(ref title))
            {
                break;
            }
        }

        title = ParserCommon.WebsitePrefixRegex.Replace(title);
        title = ParserCommon.CleanTorrentSuffixRegex.Replace(title);

        var fansubMatch = FansubReleaseGroupRegex.Match(title);

        if (fansubMatch.Success && !PlatformReleaseGroupRegex.IsMatch(fansubMatch.Groups["subgroup"].Value))
        {
            return fansubMatch.Groups["subgroup"].Value;
        }

        title = CleanReleaseGroupRegex.Replace(title);

        var exceptionReleaseGroupRegex = ExceptionReleaseGroupRegex.Matches(title);

        if (exceptionReleaseGroupRegex.Count != 0)
        {
            return exceptionReleaseGroupRegex.OfType<Match>().Last().Groups["releasegroup"].Value;
        }

        var exceptionExactMatch = ExceptionReleaseGroupRegexExact.Matches(title);

        if (exceptionExactMatch.Count != 0)
        {
            return exceptionExactMatch.OfType<Match>().Last().Groups["releasegroup"].Value;
        }

        var matches = ReleaseGroupRegex.Matches(title);

        if (matches.Count != 0)
        {
            var last = matches.OfType<Match>().Last();
            var match = matches.OfType<Match>().LastOrDefault(m => !m.Groups["bracket"].Success || SingleWordRegex.IsMatch(m.Groups["releasegroup"].Value) || IsBracketReleaseGroup(m.Groups["releasegroup"].Value));

            if (match == null || (match != last && last.Groups["releasegroup"].Value.Contains('-')))
            {
                return null;
            }

            var group = match.Groups["releasegroup"].Value;

            if (int.TryParse(group, out _))
            {
                return null;
            }

            if (InvalidReleaseGroupRegex.IsMatch(group))
            {
                return null;
            }

            if (QualityTermRegex.IsMatch(group))
            {
                return null;
            }

            if (FileFormatOrMonthRegex.IsMatch(group) || PlatformReleaseGroupRegex.IsMatch(group))
            {
                return null;
            }

            return group;
        }

        return null;
    }
}
