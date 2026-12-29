using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Parser;

public static class ReleaseGroupParser
{
    private const string BracketLanguageTags = "EN|ENG|ES|DE|FR|IT|JP|KR|CN|TW|CAT|GER|FRA|FRE|ITA";

    private const string BracketLanguageWords = "Fran[cç]ais|Espa[nñ]ol|Castellano|" + BracketLanguageTags;

    private const string SharedSourceTerms = "Retail|Scan|Digital|Hybrid|WebRip";

    private const string SourceTerms = SharedSourceTerms + "|Cam";

    private const string ComicSourceTerms = SharedSourceTerms + "|Paperback|Digital-Compilation";

    private const string ResolutionTerms = "HD|SD|FHD|UHD|4K";

    private const string QualityTerms = SourceTerms + "|" + ResolutionTerms;

    private const string QualitySources = SourceTerms + "|Scanlation|Camera|Master";

    private const string QualityLevels = ResolutionTerms + "|FullHD|UltraHD|2K|ELQ|VLQ|LQ|MQ|HQ|UHQ|Trash|SVG|Vector|EPS";

    private const string RevisionTerms = "Proper|Fix|Real|Repack";

    private const string VersionMarker = @"v\d+";

    private const string TitleHyphen = @"(?<!\b(?:" + QualitySources + "|" + QualityLevels + "|" + RevisionTerms + "|" + VersionMarker + @"))-";

    private const string BracketGroupPattern = @"[A-Za-zÀ-ÖØ-öø-ÿ0-9](?:[A-Za-zÀ-ÖØ-öø-ÿ0-9 &.'_-]*[A-Za-zÀ-ÖØ-öø-ÿ0-9])?";

    private static readonly Regex ReleaseGroupRegex = new(
        @"(?!(?<=(?:^|[\\/])(?:#[^\\/ ]+[ ]-[ ])?(?:\p{L}+[- ])*\p{L}+)" + TitleHyphen + @"\p{L}+(?:[- ]\p{L}+|[ ]\d+)*[ ]\(\d{4}\)[^\\/]*$)" +
        @"-(?<releasegroup>[A-Za-zÀ-ÖØ-öø-ÿ0-9]+(?<part2>-[A-Za-zÀ-ÖØ-öø-ÿ0-9]+)?(?!.+?(?:" + QualityTerms + @")))(?<!(?:-EN|-ES|-DE|-FR|-IT|-JP|-KR|-CN|-TW|-CAT|-GER|-FRA|-FRE|-ITA|\d{1,2}-bit|[ ._]\d{4}-\d{2}|-\d{2})(?:\k<part2>)?)(?:\b|[-._ ]|$)|[-._ ](?<bracket>\[)`?(?!(?:" + BracketLanguageTags + @")\])(?<releasegroup>" + BracketGroupPattern + @")\]$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex BracketReleaseGroupRegex = new(@"^(?!(?:" + BracketLanguageTags + @")$)" + BracketGroupPattern + "$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex BracketWordSeparatorRegex = new(@"[ &.'_-]+", RegexOptions.Compiled);

    private static readonly Regex SingleWordRegex = new(@"^[A-Za-zÀ-ÖØ-öø-ÿ0-9]+$", RegexOptions.Compiled);

    private static readonly Regex BracketMarkerWordRegex = new(@"^(\d{4}(-\d+)*|vol(ume)?s?\d*|" + VersionMarker + @"|ch(apter)?s?\d*|c\d+|issues?)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex WebsiteReleaseGroupRegex = new(@"^([-a-z0-9]+\.)+(com|net|org|io|de|to|me|info|co|cc|xyz|app)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex BracketTagWordRegex = new(@"^(\d+|\d+[pi]|\d+x\d+|x\d{3,4}|\d{3,4} ?px|No|Web|Rip|Manga|Subbed|Phone|Photo|Comic|eBook|" + RevisionTerms + @"|Full|Ultra|High|Medium|Low|Very|Quality|(?=\w)(" + QualitySources + ")?(" + QualityLevels + ")?)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex LanguageWordRegex = new(@"^(?:" + BracketLanguageWords + @")$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex NumberMarkerAfterGroupRegex = new(@"^[ ._]+(?:T|v|Vol(?:ume)?|Tome|c|Ch(?:apter)?)\.?[ ]?\d", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TitleHyphenRegex = new(TitleHyphen + "$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TrailingBracketRegex = new(@"[\s._-]*\[\s*(?<word>[^\[\]]+?)\s*\]$", RegexOptions.Compiled);

    private static readonly HashSet<string> LanguageNames = Language.All.Where(l => l.Id > 0).Select(l => l.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static readonly Regex InvalidReleaseGroupRegex = new(@"^([sevc]\d+|[0-9a-f]{8})$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex FansubReleaseGroupRegex = new(@"^\[(?:(?!.*第[0-9０-９]+[巻話])|(?=[^\]]*(?:[漢汉]化|字幕|翻[譯译]|[組组]\])))(?!\d+\]|[^\]]*コミック\])(?<subgroup>(?!\s).+?(?<!\s))\](?:_|-|\s|\.)?",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex P2PComicReleaseGroupRegex = new(
        @"(?:\((?:" + ComicSourceTerms + @")\)\s*(?:\((?:PRE2?|" + ParserCommon.OfficialPlatforms + @")\)\s*)?\((?!(?:" + ParserCommon.OfficialPlatforms + "|" + ComicSourceTerms + "|" + BracketLanguageWords + @")\))(?<releasegroup>[^)]+)\)(?:\s*\[(?<bracketed>[^\]]+)\])?(?:\s*\([^)]*\))?$|\{Digital(?:-Compilation)?\}(?:\s*\{[^}]*\})*\s*\{(?<releasegroup>[^}]+)\}(?:\s*\[[^\]]*\])?$|___digital___(?<underscoregroup>[\w][\w-]*[\w])_$)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CoverToCoverReleaseGroupRegex = new(@"\(c2c\)(?:[\s_]*\([^)]*\))*[\s_]*\((?<releasegroup>[^)]+)\)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex PlatformReleaseGroupRegex = new(@"^(?:" + ParserCommon.OfficialPlatforms + @")$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex RawReleaseGroupRegex = new(@"\][ ]-[ ](?<releasegroup>[A-Za-z0-9]+)$", RegexOptions.Compiled);

    private static readonly Regex QualityTermRegex = new(@"^(" + QualityTerms + ")$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex FileFormatOrMonthRegex = new(@"^(cb[rz7t]|epub|pdf|jan(uary)?|feb(ruary)?|mar(ch)?|apr(il)?|may|june?|july?|aug(ust)?|sep(t(ember)?)?|oct(ober)?|nov(ember)?|dec(ember)?)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ExceptionReleaseGroupRegexExact = new(@"(?:(?<releasegroup>Fight-BB|VARYG|E\.N\.D|KRaLiMaRKo|BluDragon|DarQ|KCRT|BEN[_. ]THE[_. ]MEN|TAoE|QxR|Vialle)\b)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ExceptionReleaseGroupRegex = new(@"(?<=[._ \[])(?<releasegroup>(Joy|ImE|UTR|t3nzin|Anime Time|Project Angel|Hakata Ramen|HONE|Vyndros|SEV|Garshasp|Kappa|Natty|RCVR|SAMPA|YOGI|r00t|EDGE2020|Celdra)(?=\]|\)))", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CleanReleaseGroupRegex = new(@"^(?<prefix>.*?[-._ ](?:(?:(?:#|Issue[ ])\d+-\d+(?=-)|S\d+E\d+|V\d+(?:[-._ ]?C(?:h(?:apter)?)?\.?\d+)?|(?:Ch(?:apter)?\.?[ ]?|C\.?)\d+)(?=[-._ ]|$)|(?=\d{3}(?:[-._ ]|$))))|(-(RP|1|NZBGeek|\[N-Z-B\]|Obfuscated|Scrambled|sample|Pre|postbot|xpost|Rakuv[a-z0-9]*|WhiteRev|BUYMORE|AsRequested|AlternativeToRequested|GEROV|Z0iDS3N|Chamele0n|4P|4Planet|AlteZachen|RePACKPOST))+$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    internal static bool EndsWithTitleFragment(this string title, string group)
    {
        return title.EndsWith("-" + group, StringComparison.Ordinal) &&
               TitleHyphenRegex.IsMatch(title.AsSpan(..^group.Length));
    }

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

        return !words.All(IsBracketTagWord);
    }

    internal static bool IsBracketTagWord(string word)
    {
        return BracketTagWordRegex.IsMatch(word.Trim()) || IsLanguageWord(word);
    }

    private static bool IsLanguageWord(string word)
    {
        var trimmed = word.Trim();

        return LanguageWordRegex.IsMatch(trimmed) || LanguageNames.Contains(trimmed);
    }

    private static bool IsCollectedEditionTag(string word)
    {
        return Parser.CollectedEditionRegex().Replace(word, string.Empty).IsNullOrWhiteSpace();
    }

    private static string NormalizeTitle(string title)
    {
        return RemoveTrailingTags(QualityParser.RemovePixelSizeTags(FileExtensions.RemoveFileExtension(ReleaseTitleNormalizer.NormalizeDigits(title.Trim()))));
    }

    private static string RemoveTrailingTags(string title)
    {
        var match = TrailingBracketRegex.Match(title);

        while (match.Success && (IsLanguageWord(match.Groups["word"].Value) || IsCollectedEditionTag(match.Groups["word"].Value)))
        {
            title = title.Substring(0, match.Index);
            match = TrailingBracketRegex.Match(title);
        }

        return title;
    }

    public static bool HasRawReleaseGroup(string title)
    {
        return GetRawReleaseGroup(NormalizeTitle(title)) != null;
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
        title = NormalizeTitle(title);

        var coverToCoverMatch = CoverToCoverReleaseGroupRegex.Match(title);

        if (coverToCoverMatch.Success)
        {
            return coverToCoverMatch.Groups["releasegroup"].Value;
        }

        title = RemoveTrailingTags(Parser.RemoveReleaseMarkers(title));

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

            if (!subgroup.Contains("www.") && !WebsiteReleaseGroupRegex.IsMatch(subgroup) && !PlatformReleaseGroupRegex.IsMatch(subgroup) && !IsLanguageWord(subgroup))
            {
                return subgroup;
            }
        }

        title = ParserCommon.SceneRepostSuffixRegex.Replace(title);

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

        if (fansubMatch.Success && !PlatformReleaseGroupRegex.IsMatch(fansubMatch.Groups["subgroup"].Value) && !IsLanguageWord(fansubMatch.Groups["subgroup"].Value))
        {
            return fansubMatch.Groups["subgroup"].Value;
        }

        var startIndex = 0;

        foreach (Match clean in CleanReleaseGroupRegex.Matches(title))
        {
            if (clean.Groups["prefix"].Success)
            {
                startIndex = clean.Length;
            }
            else
            {
                title = title[..clean.Index];
            }
        }

        var exceptionReleaseGroupRegex = ExceptionReleaseGroupRegex.Matches(title, startIndex);

        if (exceptionReleaseGroupRegex.Count != 0)
        {
            return exceptionReleaseGroupRegex.OfType<Match>().Last().Groups["releasegroup"].Value;
        }

        var exceptionExactMatch = ExceptionReleaseGroupRegexExact.Matches(title, startIndex);

        if (exceptionExactMatch.Count != 0)
        {
            return exceptionExactMatch.OfType<Match>().Last().Groups["releasegroup"].Value;
        }

        var matches = ReleaseGroupRegex.Matches(title, startIndex);

        if (matches.Count != 0)
        {
            var last = matches.OfType<Match>().Last();
            var match = matches.OfType<Match>().LastOrDefault(m => !m.Groups["bracket"].Success || SingleWordRegex.IsMatch(m.Groups["releasegroup"].Value) || IsBracketReleaseGroup(m.Groups["releasegroup"].Value));

            if (match == null || (match != last && last.Groups["releasegroup"].Value.Contains('-')))
            {
                return null;
            }

            var group = match.Groups["releasegroup"].Value;

            if (!match.Groups["bracket"].Success &&
                TitleHyphenRegex.IsMatch(title[..match.Groups["releasegroup"].Index]) &&
                NumberMarkerAfterGroupRegex.IsMatch(title[(match.Groups["releasegroup"].Index + group.Length)..]))
            {
                return null;
            }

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
