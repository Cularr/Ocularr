using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Parser
{
    public static partial class Parser
    {
        private const int TO_ABSOLUTE_THRESHOLD = 100;
        private const int MAX_CHAPTER_RANGE = 1000;

        // Chapter prefix pieces shared by the chapter word and episode rules
        private const string ChapterPrefixTitle = @"^(?<title>.+?)(?:[-_. ]+-)?[-_. ]+";
        private const string ChapterPrefixWords = @"Chapitres?\.?[-_. ]?|Ch(?:ap(?:ters?)?)?\.?[-_. ]?|Cap(?:[íi]tulo|\.)[-_. ]?|Kap(?:itel|\.)[-_. ]?|c\.?";
        private const string ChapterPrefixEpisode = @"Ep(?:isode)?\.?[-_. ]*(?!\d+(?:\.\d+)?(?:[ _]-[ _]\d|(?![\d.]).*?(?:(?<![a-z])(?:V(?:ol(?:ume)?)?|Ch(?:ap(?:ters?)?)?|c)\.?[-_ ]?\d+(?![a-z])|#[ ]?\d)))";
        private const string ChapterPrefixNumber = @"(?<absolutechapter>(?<!\d)\d{1,4}(?:\.\d{1,2})?)";
        private const string ChapterPrefixRange = @"(?:(?:[_. ]*[-–—~][_. ]*|[_. ]+(?:à|bis)[_. ]+)(?:(?:Chapitres?|Ch(?:ap(?:ters?)?)?|Cap(?:[íi]tulo)?|Kap(?:itel)?)\.?[_. ]?)?(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?))?(?:v\d)?";
        private const string ChapterPrefixEnd = @"(?=[-_. ]*(?:$|[(\[]|-[-_. ]|[–—](?![_. ]*\d)|\.(?:U?HQ|E?LQ|MQ|SD|F?HD|UHD)(?![a-z0-9])|\.[a-z0-9]{2,4}$))";
        private const string MagazineMonth = @"(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|June?|July?|Aug(?:ust)?|Sep(?:t(?:ember)?)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?)(?!\p{L})";
        private const string MagazineSeason = @"(?:Spring|Summer|Fall|Autumn|Winter)";
        private const string MagazineTitle = @"(?<title>(?:(?!#\d|(?<![\p{L}\d])(?:Issues?|No|Number|Vol(?:ume)?)\.?[ ]?\d|(?<![\p{L}\d])\d{1,4}(?![\p{L}\d])|(?<![\p{L}\d])\d{1,2}(?:st|nd|rd|th)(?!\p{L})).)+?)";
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(Parser));

        private static readonly Regex[] ReportTitleRegex =
            [
            NumberedSpecialRegex(),
            JapaneseMagazineIssueRegex(),
            JapaneseMagazineYearVolumeRegex(),
            NumberedMagazineIssueRegex(),
            MagazineIssueWithCoverDateRegex(),
            MagazineCoverDateRegex(),
            MagazineSeasonRegex(),
            MagazineIssueOfYearRegex(),
            ComicIssueLabelRegex(),
            ComicNegativeIssueRegex(),
            ComicScanIssueYearRegex(),
            ComicRunShortIssueRegex(),
            ChronologicalChapterWithYearInTitleRegex(),
            ChronologicalChaptersWithoutTitleRegex(),
            MultiPartChaptersNoTitleVRegex(),
            MultiPartChaptersNoTitleXRegex(),
            ChaptersNoTitleMultiRegex(),
            ChapterPartsRegex(),
            ChapterLetterRegex(),
            ChapterPartOfTotalRegex(),
            ChapterPartSlashTotalRegex(),
            ChapterPartSlashRegex(),
            ChapterPartLetterRegex(),
            ChapterPartOnlyRegex(),
            ChapterVolumeExplicitRegex(),
            ChapterPartDecimalWithVolumeRegex(),
            ChapterPartDecimalRegex(),
            ChaptersNoTitleSingleRegex(),
            VolumeNumberedSubtitleRegex(),
            VolumeRangeChapterRangeRegex(),
            SubGroupTitleAbsoluteVolumeChapterParenRegex(),
            SubGroupTitleAbsoluteVolumeChapterDashRegex(),
            SubGroupTitleVolumeChapterRegex(),
            SubGroupTitleChapterAbsoluteRegex(),
            SubGroupTitleAbsolutePlusVolumeChapterRegex(),
            SubGroupTitleMultiChapterPlusAbsoluteRegex(),
            SubGroupTitleVolumePlusAbsoluteRegex(),
            SubGroupTitleBatchTildeRegex(),
            SubGroupTitleVolumeBracketsRegex(),
            SubGroupTitleTrailing3DigitSubtitleRegex(),
            SubGroupTitleTrailingNumberAbsoluteRegex(),
            VolumePackWithChaptersRegex(),
            VolumeRangeListRegex(),
            CommaVolumeListRegex(),
            SubGroupMultiVolumePackRegex(),
            SubGroupPartialVolumePackRegex(),
            SubGroupTitleFullVolumeRegex(),
            JapaneseMangaSubGroupChapterRangeRegex(),
            JapaneseMangaSubGroupSingleChapterRegex(),
            SubGroupTitleTrailing3DigitAbsoluteRegex(),
            SubGroupTitleDashAbsoluteRegex(),
            SubGroupTitleBatchRangeRegex(),
            VolumeChapterNoTitleRegex(),
            ComicSubGroupIssueRegex(),
            ExplicitBracketedVolumeRegex(),
            SubGroupTitleAbsoluteRegex(),
            MultiChapterRepeatedVRegex(),
            MultiChapterRepeatedXRegex(),
            SingleChapterSpecialPointFiveRegex(),
            SingleChapterTrailingSlashRegex(),
            FansubTitleVolumeChapterAbsoluteSubGroupRegex(),
            MultiChapterTrailingSlashRegex(),
            FansubTitleChapterSubGroupHashRegex(),
            FansubTitleAbsolute3DigitSubGroupHashRegex(),
            FansubTitleAbsoluteYearSubGroupRegex(),
            FansubTitleTrailingAbsoluteHashRegex(),
            JapaneseVarietyShowRegex(),
            JapaneseVarietyShowAbsoluteRegex(),
            ComicIssueOfTotalRegex(),
            ComicRunIssueYearRegex(),
            ComicIssueNumberRegex(),
            ChaptersReleaseDateVolumeChapterOnlyRegex(),
            ChaptersReleaseDateVolumeChapterRegex(),
            ComicVolChRegex(),
            FansubTitleAbsoluteHashRegex(),
            ChaptersAbsoluteReleaseDateRegex(),
            MultiTitleVolumeChapterRegex(),
            MultiChapterTitleVCRangeRegex(),
            MultiChapterTitleSEShortRangeRegex(),
            ChaptersChineseEnglishTitleRegex(),
            ChaptersTitleSingleMultiRegex(),
            ChaptersTitle4DigitVolumeSRegex(),
            ChaptersTitle4DigitVolumeXRegex(),
            ChaptersTitleDotSeparatorRegex(),
            RussianPostfixChapterRangeRegex(),
            JapaneseMangaVolumeSetRegex(),
            CjkVolumeListRegex(),
            MultiVolumePackRegex(),
            PartialVolumePackRegex(),
            Fansub4DigitAbsoluteBatchRegex(),
            Fansub4DigitAbsoluteRegex(),
            MiniSeriesChapterReleaseDateRegex(),
            ChaptersReleaseDatePartRegex(),
            ChaptersReleaseDateRegex(),
            FansubTitle4DigitAbsoluteSubGroupRegex(),
            MiniSeriesYearInTitleRegex(),
            MiniSeriesMultiChapterCRegex(),
            ThreeDigitVolumeRegex(),
            MiniSeriesXofYRegex(),
            VolumeChapterExplicitRegex(),
            ComicVolOnlyRegex(),
            JapaneseMangaSubGroupChapterPrefixRegex(),
            JapaneseMangaChapterPrefixRegex(),
            JapaneseMangaChapterBracketRegex(),
            JapaneseMangaChapterSimpleRegex(),
            JapaneseMangaVolumeRangeRegex(),
            JapaneseMangaVolRangeRegex(),
            JapaneseMangaPlusChapterRangeRegex(),
            ChinesePrefixVolumeChapterRegex(),
            NativeVolumeChapterRangeRegex(),
            NativeVolumeChapterRegex(),
            ThaiVolumeChapterRegex(),
            RussianVolumeChapterRegex(),
            RussianChapterOnlyRegex(),
            JapaneseMangaChapterSuffixRegex(),
            NativeChapterRangeRegex(),
            NativeChapterOnlyRegex(),
            TildeAbsoluteRangeRegex(),
            JapaneseMangaSingleVolumeRegex(),
            KoreanSeasonVolumeRegex(),
            NativeVolumePostfixRegex(),
            NativeVolumePrefixRegex(),
            MultiChapterSquareBracketsRegex(),
            MultiChapterParenthesesRegex(),
            MultiChapterNoSpaceRegex(),
            MultiChapterSingleDigitRegex(),
            MultiTitleInBracketsRegex(),
            MultiChapterParenthesesSingleDigitVolumeRegex(),
            SingleChapterVChRegex(),
            CompactVolumeChapterRegex(),
            ThreeDigitVolumeV010C05Regex(),
            FiveDigitChapterRegex(),
            FiveDigitMultiChapterRegex(),
            SeparatedVolumeChapterRegex(),
            SlashSeparatedVolumeRegex(),
            VolumeChapterSquareBracketsRegex(),
            FansubTitleVolumeAbsoluteEPRegex(),
            FansubFrenchTitleSingleChapterRegex(),
            FansubAbsoluteSquareBracketsRegex(),
            VolumeOnlyFollowedByYearRegex(),
            VolumeOnlyRegex(),
            FourDigitVolumeOnlyRegex(),
            SpanishTrackerRegex(),
            FourDigitChapterNoTitleRegex(),
            FourDigitChapterWithTitleRegex(),
            ChaptersReleaseDateCompactRegex(),
            ChaptersReleaseWeekNumberRegex(),
            ChaptersReleaseMonthNameRegex(),
            TurkishTrackerRegex(),
            ChaptersReleaseDateMDYRegex(),
            ChaptersReleaseDateDMYRegex(),
            FansubTitleAbsoluteC195Regex(),
            ChronologicalChaptersShortMonthRegex(),
            DutchFlemishRegex(),
            ChaptersSingleDigitRegex(),
            ITunesVolumeRegex(),
            ITunesDashRegex(),
            MiniSeriesPartNumberRegex(),
            MiniSeriesPartWordRegex(),
            FansubRangeEpRegex(),
            FansubTitleAbsoluteE66Regex(),
            ChapterPrefixAbsoluteRegex(),
            EpisodePrefixAbsoluteRegex(),
            FansubTitleChapterAbsoluteRegex(),
            FansubRange1to10Regex(),
            FansubTitleChapitreAbsoluteRegex(),
            FansubAniLibriaTVRegex(),
            SimpleVolumeTemporadaRegex(),
            BareChapterLetterRegex(),
            FacsimileEditionAbsoluteChapterRegex(),
            FansubTitleAbsoluteChapterRegex(),
            FansubTitleAbsoluteBracesRegex(),
            ExtantMultiChapterRegex(),
            VolumeOnlyPoorlyNamedFansubRegex(),
            ChaptersNoTitleSingleDigitRegex(),
            FansubOVASpecialRegex(),
            ChaptersTitleThreeDigitVolumeRegex()
            ];

        private static readonly Regex[] SpecialChapterTitleRegex = [
            SpecialChapterTitleCXXRegex(),
            SpecialChapterTitleSpecialRegex(),
            SpecialChapterTitleSpecialDesignatorRegex()
            ];

        private static readonly Regex[] RejectHashedReleasesRegexes = [
            RejectHashedMd5Regex(),
            RejectHashedLowerCase24Regex(),
            RejectHashedNZBGeekUpperRegex(),
            RejectHashedNZBGeekLowerRegex(),
            RejectHashedBackupRegex(),
            RejectHashed123Regex(),
            RejectHashedAbcRegex(),
            RejectHashedAbcXyzRegex(),
            RejectHashedB00bsRegex(),
            RejectHashed170424Regex(),
            RejectHashedMixed30Regex(),
            RejectHashedMixed26Regex(),
            RejectHashedMixed39Regex(),
            RejectHashedMixed24Regex()
            ];

        private static readonly Regex[] VolumeFolderRegexes = [VolumeFolderPatternRegex()];

        private static readonly string[] Numbers = new[] { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine" };

        private static readonly Dictionary<string, int> ShortMonths = new()
        {
            { "jan", 1 },
            { "feb", 2 },
            { "mar", 3 },
            { "apr", 4 },
            { "may", 5 },
            { "jun", 6 },
            { "jul", 7 },
            { "aug", 8 },
            { "sep", 9 },
            { "oct", 10 },
            { "nov", 11 },
            { "dec", 12 },
        };

        private static readonly Dictionary<string, int> MonthNames = BuildMonthNameDictionary();

        private static readonly Regex CjkMonthRegex = new(@"^(\d{1,2})[月월M]$", RegexOptions.Compiled);

        private static Dictionary<string, int> BuildMonthNameDictionary()
        {
            var dict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var culture in CultureInfo.GetCultures(CultureTypes.AllCultures))
            {
                try
                {
                    var dtfi = culture.DateTimeFormat;

                    for (var i = 1; i <= 12; i++)
                    {
                        var fullName = dtfi.GetMonthName(i);
                        var abbrevName = dtfi.GetAbbreviatedMonthName(i);

                        if (fullName.IsNotNullOrWhiteSpace() && !dict.ContainsKey(fullName))
                        {
                            dict[fullName] = i;
                        }

                        if (abbrevName.IsNotNullOrWhiteSpace() && !dict.ContainsKey(abbrevName))
                        {
                            dict[abbrevName] = i;
                        }
                    }
                }
                catch
                {
                }
            }

            return dict;
        }

        private static int? TryParseMonthName(string monthStr)
        {
            if (monthStr.IsNullOrWhiteSpace())
            {
                return null;
            }

            var cjkMatch = CjkMonthRegex.Match(monthStr);

            if (cjkMatch.Success && int.TryParse(cjkMatch.Groups[1].Value, out var cjkMonth) && cjkMonth >= 1 && cjkMonth <= 12)
            {
                return cjkMonth;
            }

            if (MonthNames.TryGetValue(monthStr, out var month))
            {
                return month;
            }

            return null;
        }

        private static int? GetCoverYear(ParsedWorkInfo result)
        {
            if (result.ReleaseDate.IsNotNullOrWhiteSpace() || (result.AbsoluteChapterNumbers.Length != 1 && result.IssueLabel.IsNullOrWhiteSpace()))
            {
                return null;
            }

            var match = CoverYearRegex().Match(result.ReleaseTokens ?? string.Empty);

            return match.Success ? int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture) : null;
        }

        private static ParsedWorkInfo ParseMagazineIssue(Match match, string releaseTitle)
        {
            var year = ParseNumber(match.Groups["issueyear"].Value);
            string label = null;
            string releaseDate = null;

            if (match.Groups["issueofyear"].Success)
            {
                var issues = match.Groups["issueofyear"].Captures.Select(c => ParseNumber(c.Value)).ToList();

                if (issues[0] < 1 || issues[^1] < issues[0])
                {
                    throw new InvalidDateException("Invalid magazine issue {0}", match.Groups["issueofyear"].Value);
                }

                label = issues.Count == 1 ? $"{issues[0]}/{year}" : $"{issues[0]}-{issues[^1]}/{year}";
            }
            else if (match.Groups["issueweek"].Success)
            {
                var week = ParseNumber(NumberRegex().Match(match.Groups["issueweek"].Value).Value);

                if (week < 1 || week > ISOWeek.GetWeeksInYear(year))
                {
                    throw new InvalidDateException("Invalid week {0} in {1}", week, year);
                }

                label = $"{week}/{year}";
            }
            else if (match.Groups["issueseason"].Success)
            {
                label = $"{string.Join("/", match.Groups["issueseason"].Captures.Select(c => c.Value))} {string.Join("/", match.Groups["issueyear"].Captures.Select(c => c.Value))}";
            }
            else
            {
                var monthValue = match.Groups["issuemonth"].Value;
                var month = TryParseMonthName(monthValue);

                if (!month.HasValue)
                {
                    throw new InvalidDateException("Unable to determine release month from month name: {0}", monthValue);
                }

                if (match.Groups["issueday"].Success)
                {
                    releaseDate = GetMagazineReleaseDate(year, month.Value, ParseNumber(match.Groups["issueday"].Value));
                }
                else
                {
                    if (new DateTime(year, month.Value, 1) > DateTime.Today.AddYears(1))
                    {
                        throw new InvalidDateException("Invalid date found: {0}-{1}", true, year, month.Value);
                    }

                    releaseDate = $"{year:0000}-{month.Value:00}";
                }
            }

            if (match.Groups["issuedateyear"].Success)
            {
                releaseDate = GetMagazineReleaseDate(ParseNumber(match.Groups["issuedateyear"].Value), ParseNumber(match.Groups["issuedatemonth"].Value), ParseNumber(match.Groups["issuedateday"].Value));
            }

            return new ParsedWorkInfo
            {
                ReleaseTitle = releaseTitle,
                VolumeNumbers = [0],
                IssueLabel = label,
                ReleaseDate = releaseDate
            };
        }

        private static string GetMagazineReleaseDate(int year, int month, int day)
        {
            DateTime releaseDate;

            try
            {
                releaseDate = new DateTime(year, month, day);
            }
            catch (Exception)
            {
                throw new InvalidDateException("Invalid date found: {0}-{1}-{2}", true, year, month, day);
            }

            if (releaseDate > DateTime.Now.AddDays(14).Date)
            {
                throw new InvalidDateException("Invalid date found: {0}", true, releaseDate);
            }

            return releaseDate.ToString(Work.RELEASE_DATE_FORMAT);
        }

        public static ParsedWorkInfo ParsePath(string path)
        {
            var fileInfo = new FileInfo(path);
            var fileName = fileInfo.Name;

            foreach (var replace in ParserCommon.PathPreSubstitutionRegex)
            {
                if (replace.TryReplace(ref fileName))
                {
                    Logger.Trace($"Replace regex: {replace}");
                    Logger.Debug("Substituted with " + fileName);
                }
            }

            var result = ParseTitle(fileName);

            var fileStem = Path.GetFileNameWithoutExtension(fileName);
            var folderMatch = fileInfo.Directory == null
                ? Match.Empty
                : VolumeChapterFolderRegex().Match(fileInfo.Directory.Name);

            if (folderMatch.Success &&
                (result == null || (fileStem.Length > 0 && fileStem.All(char.IsDigit))))
            {
                return ParseTitle($"V{folderMatch.Groups["volume"].Value}C{folderMatch.Groups["chapter"].Value}");
            }

            // Parse using the folder and file separately, but combine if they both parse correctly.
            var chapterNumberMatch = SimpleChapterNumberRegex().Match(fileName);

            if (result != null && fileInfo.Directory?.Name != null && result.AbsoluteChapterNumbers.Any() && result.VolumeNumbers.All(v => v == 0) && KoreanChapterNumberRegex().IsMatch(fileStem))
            {
                var volumeMatch = VolumeFolderRegex().Match(fileInfo.Directory.Name);

                if (volumeMatch.Success)
                {
                    result.VolumeNumbers = [ParseNumber(volumeMatch.Groups["volume"].Value)];
                    result.ChapterNumbers = result.AbsoluteChapterNumbers;
                    result.AbsoluteChapterNumbers = [];

                    return result;
                }
            }

            if (chapterNumberMatch.Success && fileInfo.Directory?.Name != null && (result == null || result.IsMiniSeries || result.AbsoluteChapterNumbers.Any()))
            {
                var volumeMatch = VolumeFolderRegex().Match(fileInfo.Directory.Name);

                if (volumeMatch.Success && volumeMatch.Groups["volume"].Success)
                {
                    var chapterCaptures = chapterNumberMatch.Groups["chapter"].Captures.Cast<Capture>().ToList();
                    var first = ParseNumber(chapterCaptures.First().Value);
                    var last = ParseNumber(chapterCaptures.Last().Value);
                    var pathTitle = $"V{volumeMatch.Groups["volume"].Value}C{first:00}";

                    if (first != last)
                    {
                        pathTitle += $"-C{last:00}";
                    }

                    if (chapterNumberMatch.Groups["remaining"].Success)
                    {
                        pathTitle += $" {chapterNumberMatch.Groups["remaining"].Value}";
                    }

                    var parsedFileInfo = ParseTitle(pathTitle);

                    Logger.Debug("Chapter parsed from file and folder names. {0}", parsedFileInfo);

                    return parsedFileInfo;
                }
            }

            if (result == null && decimal.TryParse(Path.GetFileNameWithoutExtension(fileName), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
            {
                Logger.Debug("Attempting to parse chapter info using directory and file names. {0}", fileInfo.Directory.Name);
                result = ParseTitle(fileInfo.Directory.Name);

                if (result != null && result.AbsoluteChapterNumbers.Contains(number))
                {
                    result.AbsoluteChapterNumbers = new[] { number };
                }
                else if (result != null && result.ChapterNumbers.Contains(number))
                {
                    result.ChapterNumbers = new[] { number };
                }
                else
                {
                    result = null;
                }
            }

            // TODO: Skip for fansub specials

            if (result == null)
            {
                Logger.Debug("Attempting to parse chapter info using combined directory and file names. {0}", fileInfo.Directory.Name);
                result = ParseTitle(fileInfo.Directory.Name + " " + fileName);
            }

            if (result == null)
            {
                Logger.Debug("Attempting to parse chapter info using directory name. {0}", fileInfo.Directory.Name);
                result = ParseTitle(fileInfo.Directory.Name + fileInfo.Extension);
            }

            return result;
        }

        public static string SimplifyTitle(string title)
        {
            if (!ValidateBeforeParsing(title))
            {
                return title;
            }

            Logger.Debug("Parsing string '{0}'", title);

            if (ReversedTitleRegex().IsMatch(title))
            {
                var titleWithoutExtension = FileExtensions.RemoveFileExtension(title).ToCharArray();
                Array.Reverse(titleWithoutExtension);

                title = string.Concat(new string(titleWithoutExtension), title.AsSpan(titleWithoutExtension.Length));

                Logger.Debug("Reversed name detected. Converted to '{0}'", title);
            }

            var simpleTitle = title;

            simpleTitle = ParserCommon.WebsitePrefixRegex.Replace(simpleTitle);
            simpleTitle = ParserCommon.WebsitePostfixRegex.Replace(simpleTitle);
            simpleTitle = ParserCommon.CleanTorrentSuffixRegex.Replace(simpleTitle);

            return simpleTitle;
        }

        public static int? ParseVolumeFolder(string folderName)
        {
            if (folderName.IndexOfAny(['+', '＋', '&']) >= 0)
            {
                return null;
            }

            var volumeMatch = VolumeFolderRegex().Match(folderName);

            if (volumeMatch.Success && volumeMatch.Groups["volume"].Success)
            {
                return ParseNumber(volumeMatch.Groups["volume"].Value);
            }

            var folderInfo = ParseTitle(folderName);

            if (folderInfo is { FullVolume: true, VolumeNumbers.Count: 1, PackChapterNumbers.Length: 0 })
            {
                return folderInfo.VolumeNumbers.First();
            }

            return null;
        }

        public static ParsedWorkInfo ParseTitle(string title)
        {
            try
            {
                if (!ValidateBeforeParsing(title))
                {
                    return null;
                }

                title = ReleaseTitleNormalizer.NormalizeDigits(title);

                Logger.Debug("Parsing string '{0}'", title);

                if (ReversedTitleRegex().IsMatch(title))
                {
                    var titleWithoutExtension = FileExtensions.RemoveFileExtension(title).ToCharArray();
                    Array.Reverse(titleWithoutExtension);

                    title = string.Concat(new string(titleWithoutExtension), title.AsSpan(titleWithoutExtension.Length));

                    Logger.Debug("Reversed name detected. Converted to '{0}'", title);
                }

                var releaseTitle = FileExtensions.RemoveFileExtension(title);
                var hasFileExtension = releaseTitle.Length != title.Length;

                releaseTitle = releaseTitle.Replace("【", "[").Replace("】", "]");

                if (!releaseTitle.Contains(' ') && releaseTitle.Contains("__"))
                {
                    releaseTitle = UnderscoresRegex().Replace(releaseTitle, " ").Trim();
                }

                foreach (var replace in ParserCommon.ScenePreSubstitutionRegex.Concat(ParserCommon.PreSubstitutionRegex))
                {
                    if (replace.TryReplace(ref releaseTitle))
                    {
                        Logger.Trace($"Replace regex: {replace}");
                        Logger.Debug("Substituted with " + releaseTitle);
                    }
                }

                var releaseGroupTitle = releaseTitle;

                foreach (var replace in ParserCommon.ComicIssuePreSubstitutionRegex)
                {
                    if (replace.TryReplace(ref releaseTitle))
                    {
                        Logger.Trace($"Replace regex: {replace}");
                        Logger.Debug("Substituted with " + releaseTitle);
                    }
                }

                if ((NumberedSpecialMarkerRegex().IsMatch(releaseTitle) && !NumberedSpecialRegex().IsMatch(releaseTitle)) ||
                    NumberedAnnualAfterVolumeRegex().IsMatch(releaseTitle) ||
                    FractionalNativeVolumeRegex().IsMatch(releaseTitle) ||
                    ScanlationChapterSuffixRegex().IsMatch(releaseTitle) ||
                    RussianRepeatedChapterRegex().IsMatch(releaseTitle))
                {
                    Logger.Debug("Unable to parse {0}", title);
                    return null;
                }

                var subGroupLength = LeadingSubGroupRegex().Match(releaseTitle).Length;
                var titleNumberIndex = releaseTitle.IndexOfAny("0123456789".ToCharArray(), subGroupLength) is var digit and >= 0 ? digit : releaseTitle.Length;

                var mappedTitle = new MappedTitle(releaseTitle);

                mappedTitle.Replace(SourceResolutionNumberRegex(), m => new string('X', m.Length));
                mappedTitle.Replace(YearBeforeSourceRegex(), m => $"({m.Value})");
                mappedTitle.Replace(SimpleTitleRegex(), m =>
                    m.Groups["word"].Success && (m.Index < subGroupLength || (m.Index < titleNumberIndex && (m.Index == 0 || !"([{".Contains(releaseTitle[m.Index - 1])))) ? m.Value : string.Empty);

                // TODO: Quick fix stripping [url] - prefixes and postfixes.
                var withoutWebsite = ParserCommon.WebsitePrefixRegex.Replace(mappedTitle.Value);

                if (!LeadingSpecialMarkerRegex().IsMatch(withoutWebsite))
                {
                    mappedTitle.RemovePrefix(withoutWebsite);
                }

                mappedTitle.RemoveSuffix(ParserCommon.WebsitePostfixRegex.Replace(mappedTitle.Value));
                mappedTitle.RemoveSuffix(ParserCommon.CleanTorrentSuffixRegex.Replace(mappedTitle.Value));
                mappedTitle.Replace(YearRangeRegex(), _ => string.Empty);
                mappedTitle.Replace(TitleWordNumberRegex(), m => new string('X', m.Length));
                mappedTitle.Replace(BracketedRangeRegex(), m => VolumeMarkerRegex().IsMatch(mappedTitle.Value[..m.Index]) ? m.Value : $" {m.Groups["range"].Value} ");

                mappedTitle.Replace(CleanQualityBracketsRegex(), m =>
                {
                    if (QualityParser.ParseQualityName(m.Value).Quality != Qualities.Quality.Unknown)
                    {
                        return string.Empty;
                    }

                    return m.Value;
                });

                mappedTitle.Replace(EmptyBracketsRegex(), _ => string.Empty);

                var simpleTitle = mappedTitle.Value;
                var sixDigitReleaseDateMatch = SixDigitReleaseDateRegex().Match(simpleTitle);
                if (sixDigitReleaseDateMatch.Success)
                {
                    var releaseyear = sixDigitReleaseDateMatch.Groups["releaseyear"].Value;
                    var releasemonth = sixDigitReleaseDateMatch.Groups["releasemonth"].Value;
                    var releaseday = sixDigitReleaseDateMatch.Groups["releaseday"].Value;

                    if (releasemonth != "00" || releaseday != "00")
                    {
                        var fixedDate = string.Format("20{0}.{1}.{2}", releaseyear, releasemonth, releaseday);

                        mappedTitle.Replace(new Regex(Regex.Escape(sixDigitReleaseDateMatch.Groups["releasedate"].Value)), _ => fixedDate);
                        simpleTitle = mappedTitle.Value;
                    }
                }

                foreach (var regex in ReportTitleRegex)
                {
                    var match = regex.Matches(simpleTitle);

                    if (match.Count != 0)
                    {
                        if (IsIncompleteMatch(match, simpleTitle, hasFileExtension))
                        {
                            Logger.Trace("Skipping incomplete match: {0}", regex);
                            continue;
                        }

                        var matchedTitle = match[0].Groups["title"].Value;

                        if (matchedTitle.IsNotNullOrWhiteSpace() && NumberingOnlyTitleRegex().IsMatch(CleanSeriesName(matchedTitle).Trim()))
                        {
                            Logger.Debug("Unable to parse {0}", title);
                            return null;
                        }

                        if (IsAmbiguousVolumeList(match, simpleTitle))
                        {
                            Logger.Debug("Unable to parse {0}", title);
                            return null;
                        }

                        Logger.Trace(regex);
                        try
                        {
                            var result = ParseMatchCollection(match, releaseTitle, mappedTitle);

                            if (result != null)
                            {
                                if (result.FullVolume && result.ReleaseTokens.ContainsIgnoreCase("Special"))
                                {
                                    result.FullVolume = false;
                                    result.Special = true;
                                }

                                KeepMarkedDecimal(result, releaseTitle);

                                result.CollectedEdition = CollectedEditionRegex().IsMatch(releaseTitle);
                                result.ColoredEdition = IsColoredEdition(releaseTitle);
                                result.TranslationType = TranslationParser.ParseTranslationType(releaseTitle);
                                result.Upscaled = UpscaleParser.IsUpscaled(title);
                                result.Webtoon = WebtoonParser.IsWebtoon(title);
                                result.CoverToCover = CoverToCoverParser.IsCoverToCover(title);
                                result.Edited = EditedParser.IsEdited(title);
                                result.Languages = LanguageParser.ParseReleaseLanguages(result.ReleaseTokens, title);
                                Logger.Debug("Languages parsed: {0}", string.Join(", ", result.Languages));

                                var releaseGroup = ReleaseGroupParser.ParseReleaseGroup(releaseGroupTitle);

                                result.Quality = QualityParser.ParseQuality(RemoveSeriesTitle(ParserCommon.SceneRepostSuffixRegex.Replace(title), releaseTitle, mappedTitle, match[0].Groups["title"], result.SeriesTitle, releaseGroup));
                                Logger.Debug("Quality parsed: {0}", result.Quality);

                                result.CoverYear = GetCoverYear(result);
                                result.ReleaseGroup = releaseGroup;

                                if (result.CoverYear.HasValue && result.ReleaseGroup != null &&
                                    result.SeriesTitle.EndsWithTitleFragment(result.ReleaseGroup) &&
                                    result.Quality.SourceDetectionSource != Qualities.QualityDetectionSource.Name &&
                                    result.Quality.ResolutionDetectionSource != Qualities.QualityDetectionSource.Name &&
                                    (!releaseGroupTitle.Contains('#') || result.IssueLabel != null || match[0].Groups["absolutechapter"].Value.Contains('.')))
                                {
                                    result.ReleaseGroup = null;
                                }

                                result.Publisher = QualityParser.ParsePublisher(title);

                                var subGroup = GetSubGroup(match);

                                if (!subGroup.IsNullOrWhiteSpace() && !ReleaseGroupParser.HasRawReleaseGroup(releaseGroupTitle))
                                {
                                    result.ReleaseGroup = subGroup;
                                }

                                Logger.Debug("Release Group parsed: {0}", result.ReleaseGroup);

                                result.ReleaseHash = GetReleaseHash(match);
                                if (!result.ReleaseHash.IsNullOrWhiteSpace())
                                {
                                    Logger.Debug("Release Hash parsed: {0}", result.ReleaseHash);
                                }

                                return result;
                            }
                        }
                        catch (InvalidDateException ex)
                        {
                            Logger.Debug(ex, ex.Message);

                            if (ex.ShouldReject)
                            {
                                return null;
                            }

                            continue;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (!title.ToLower().Contains("password") && !title.ToLower().Contains("yenc"))
                {
                    Logger.Error(e, "An error has occurred while trying to parse {0}", title);
                }
            }

            Logger.Debug("Unable to parse {0}", title);
            return null;
        }

        [GeneratedRegex(@"\b(special|ova|ovd|ncop|nced)\b", RegexOptions.IgnoreCase)]
        private static partial Regex FansubSpecialMarkerRegex();

        [GeneratedRegex(@"(?:^|[-_. (\[{])SP\d+(?:v\d)?(?=$|[-_. )\]}])", RegexOptions.IgnoreCase)]
        private static partial Regex NumberedSpecialMarkerRegex();

        [GeneratedRegex(@"^(?:(?<title>.+?) - )?[(\[{]?(?<special>SP)(?<chapter>0*\d{1,4}(?:\.\d{1,2})?)(?:(?:[-_. ]+SP|-)(?<chapter>0*\d{1,4}))*[)\]}]?(?=$|[-_ (\[]|\.(?![a-z]))", RegexOptions.IgnoreCase)]
        private static partial Regex NumberedSpecialRegex();

        [GeneratedRegex(@"^[(\[{]?SP\d+(?:\.\d{1,2})?[)\]}]?(?=$|[-_ (\[]|\.(?![a-z]))", RegexOptions.IgnoreCase)]
        private static partial Regex LeadingSpecialMarkerRegex();

        [GeneratedRegex(@"(?:^|[-_. (\[])V(?:ol(?:ume)?)?\.?[-_ ]*\d+[-_. ]+Annual[-_. ]+\d+(?=$|[-_. ()\[\]])", RegexOptions.IgnoreCase)]
        private static partial Regex NumberedAnnualAfterVolumeRegex();

        [GeneratedRegex(@"\d+\.\d+[ ]?[巻권卷册]")]
        private static partial Regex FractionalNativeVolumeRegex();

        [GeneratedRegex(@"(?<!\d)(?<!\d\.)(?<number>\d{1,4}\.\d)(?!\d)[-_. \u3000]*\[(?:SP|Extra|Omake)\]", RegexOptions.IgnoreCase)]
        private static partial Regex MarkedDecimalRegex();

        [GeneratedRegex(@"(?:^|[-_. ]|(?<=\d))C(?:h(?:ap(?:ter)?)?)?\.?[-_ ]*\d{1,4}(?:-\d{1,4})?x\d+(?=$|[-_. ()\[\]])", RegexOptions.IgnoreCase)]
        private static partial Regex ScanlationChapterSuffixRegex();

        [GeneratedRegex(@"^.+?[-_. ]+Глава[-_. ]?(?<number>\d{1,4})-\k<number>(?=$|[-_. (\[])", RegexOptions.IgnoreCase)]
        private static partial Regex RussianRepeatedChapterRegex();

        [GeneratedRegex(@"\[[^\[\]]+\]|\([^()]+\)|\{[^{}]+\}")]
        private static partial Regex FansubVolumeReleaseMetadataRegex();

        [GeneratedRegex(@"\[[^\[\]]+\]|\([^()]+\)|（[^（）]+）")]
        private static partial Regex TitleTagRegex();

        [GeneratedRegex(@"^(?<title>.+)\.\((?:19|20)\d{2}\)\..*eBook-[a-z0-9]+$", RegexOptions.IgnoreCase)]
        private static partial Regex SceneVolumeTitleRegex();

        public static ParsedWorkInfo ParseVolumeTitle(string title)
        {
            var releaseTitle = FileExtensions.RemoveFileExtension(title);
            var sceneTitle = releaseTitle;

            foreach (var replace in ParserCommon.ScenePreSubstitutionRegex)
            {
                sceneTitle = replace.Replace(sceneTitle);
            }

            if (FansubSpecialMarkerRegex().IsMatch(releaseTitle) || NumberedSpecialMarkerRegex().IsMatch(releaseTitle))
            {
                return null;
            }

            // Fansub volume packs are commonly named after the volume's own title with no volume or
            // chapter numbers. ParsingService will determine the correct series and volume number
            // from scene mappings.
            var sceneMatch = SceneVolumeTitleRegex().Match(sceneTitle);
            var seriesTitle = sceneMatch.Success ? sceneMatch.Groups["title"].Value.Replace('.', ' ') : FansubVolumeReleaseMetadataRegex().Replace(releaseTitle, " ");
            var titleYear = VolumeTitleYearRegex().Match(sceneTitle).Groups["year"].Value;
            var sourceYear = YearBeforeSourceRegex().Match(releaseTitle);

            if (sourceYear.Success && releaseTitle.IndexOfAny(['[', ']', '(', ')', '{', '}']) < 0)
            {
                seriesTitle = releaseTitle[..sourceYear.Index];
                titleYear = sourceYear.Value;
            }

            seriesTitle = ColoredEditionRegex().Replace(seriesTitle, " ");
            seriesTitle = RemoveReleaseMarkers(seriesTitle);
            seriesTitle = DuplicateSpacesRegex().Replace(seriesTitle, " ");
            seriesTitle = seriesTitle.Trim();

            // If any brackets remain we were unable to extract the volume title correctly.
            if (seriesTitle.IsNullOrWhiteSpace() || seriesTitle.IndexOfAny(['[', ']', '(', ')', '{', '}']) >= 0)
            {
                return null;
            }

            var result = new ParsedWorkInfo
            {
                ReleaseTitle = releaseTitle,
                SeriesTitle = seriesTitle,
                SeriesTitleInfo = new SeriesTitleInfo
                {
                    Title = seriesTitle,
                    TitleWithoutYear = seriesTitle,
                    Year = int.TryParse(titleYear, out var year) ? year : 0
                },
                ChapterNumbers = [],
                AbsoluteChapterNumbers = [],
                FullVolume = true,
                IsVolumeTitle = true,
                ColoredEdition = IsColoredEdition(releaseTitle),
                CollectedEdition = CollectedEditionRegex().IsMatch(releaseTitle),
                TranslationType = TranslationParser.ParseTranslationType(releaseTitle),
                Upscaled = UpscaleParser.IsUpscaled(releaseTitle),
                Webtoon = WebtoonParser.IsWebtoon(releaseTitle),
                CoverToCover = CoverToCoverParser.IsCoverToCover(releaseTitle),
                Edited = EditedParser.IsEdited(releaseTitle),
                Languages = LanguageParser.ParseLanguages(releaseTitle),
                Quality = QualityParser.ParseQuality(ParserCommon.SceneRepostSuffixRegex.Replace(title)),
                ReleaseGroup = ReleaseGroupParser.ParseReleaseGroup(releaseTitle)
            };

            Logger.Debug("Title only parse. {0}", result);

            return result;
        }

        public static string ParseSeriesName(string title)
        {
            Logger.Debug("Parsing string '{0}'", title);

            var parseResult = ParseTitle(title);

            if (parseResult == null)
            {
                return CleanSeriesTitle(title);
            }

            return parseResult.SeriesTitle;
        }

        public static string CleanSeriesTitle(this string title)
        {
            if (title.IsNullOrWhiteSpace())
            {
                return title;
            }

            title = ReleaseTitleNormalizer.NormalizeWidth(title);

            // If Title only contains numbers return it as is.
            if (long.TryParse(title, out _))
            {
                return title;
            }

            // Replace `%` with `percent` to deal with the 3% case
            title = PercentRegex().Replace(title, "percent");

            return NormalizeRegex().Replace(title, string.Empty).ToLowerInvariant().RemoveDiacritics();
        }

        public static string NormalizeChapterTitle(string title)
        {
            var match = SpecialChapterTitleRegex
                        .Select(v => v.Match(title))
                        .FirstOrDefault(v => v.Success);

            if (match != null)
            {
                title = match.Groups["chaptertitle"].Value;
            }

            // Disabled, Until we run into specific testcases for the removal of these words.
            // title = SpecialChapterWordRegex.Replace(title, string.Empty);

            title = PartRegex().Replace(title, "");
            title = PunctuationRegex().Replace(title, " ");
            title = DuplicateSpacesRegex().Replace(title, " ");

            return title.Trim().ToLower();
        }

        public static string NormalizeTitle(string title)
        {
            title = PunctuationRegex().Replace(title, string.Empty);
            title = ArticleWordRegex().Replace(title, string.Empty);
            title = DuplicateSpacesRegex().Replace(title, " ");

            return title.Trim().ToLower();
        }

        public static string RemoveFileExtension(string title)
        {
            return FileExtensions.RemoveFileExtension(title);
        }

        public static bool HasMultipleLanguages(string title)
        {
            return MultiRegex().IsMatch(title);
        }

        private static SeriesTitleInfo GetSeriesTitleInfo(string title, MatchCollection matchCollection)
        {
            var seriesTitleInfo = new SeriesTitleInfo();
            seriesTitleInfo.Title = title;

            var match = YearInTitleRegex().Match(title);

            if (!match.Success || Convert.ToInt32(match.Groups["year"].Value) > DateTime.Today.Year + 1)
            {
                seriesTitleInfo.TitleWithoutYear = title;

                if (int.TryParse(matchCollection[0].Groups["seriesyear"].Value, out var seriesYear))
                {
                    seriesTitleInfo.Year = seriesYear;
                }
            }
            else
            {
                seriesTitleInfo.TitleWithoutYear = match.Groups["title"].Value;
                seriesTitleInfo.Year = Convert.ToInt32(match.Groups["year"].Value);
            }

            var matchComponents = TitleComponentsRegex().Match(seriesTitleInfo.TitleWithoutYear);

            if (matchComponents.Success)
            {
                seriesTitleInfo.AllTitles = matchComponents.Groups["title"].Captures.OfType<Capture>().Select(v => v.Value.Trim()).ToArray();
            }
            else if (matchCollection[0].Groups["title"].Captures.Count > 1)
            {
                seriesTitleInfo.AllTitles = matchCollection[0].Groups["title"].Captures.Select(c => c.Value.Replace('.', ' ').Replace('_', ' ')).ToArray();
            }

            return seriesTitleInfo;
        }

        internal static string RemoveReleaseMarkers(string title)
        {
            string previous;

            do
            {
                previous = title;
                title = CoverToCoverParser.RemoveCoverToCoverMarkers(WebtoonParser.RemoveWebtoonMarkers(UpscaleParser.RemoveUpscaleMarkers(TranslationParser.RemoveTranslationMarkers(title))));
            }
            while (title != previous);

            return title;
        }

        private static string CleanSeriesName(string title)
        {
            var seriesName = title.Replace('.', ' ').Replace('_', ' ');
            seriesName = CollectedEditionRegex().Replace(seriesName, "");
            seriesName = ReprintEditionRegex().Replace(seriesName, "");
            seriesName = ColoredEditionRegex().Replace(seriesName, "");
            seriesName = RemoveReleaseMarkers(seriesName);
            seriesName = CompiledChapterRangeRegex().Replace(seriesName, "");
            seriesName = RequestInfoRegex().Replace(seriesName, "").Trim(' ');

            return UncensoredSuffixRegex().Replace(seriesName, "");
        }

        private static string UnmaskTitle(Group titleGroup, string releaseTitle, MappedTitle mappedTitle)
        {
            var value = titleGroup.Value;

            if (!value.Contains('X'))
            {
                return value;
            }

            var start = mappedTitle.GetOriginalStartIndex(titleGroup.Index);
            var end = mappedTitle.GetOriginalEndIndex(titleGroup.EndIndex());

            if (end - start != value.Length || end > releaseTitle.Length)
            {
                return value;
            }

            var original = releaseTitle.Substring(start, value.Length);

            return value.Select((c, i) => c == original[i] || (c == 'X' && char.IsDigit(original[i]))).All(same => same) ? original : value;
        }

        private static ParsedWorkInfo ParseMatchCollection(MatchCollection matchCollection, string releaseTitle, MappedTitle mappedTitle)
        {
            var seriesName = LanguageParser.RemoveTrailingLanguageTag(CleanSeriesName(UnmaskTitle(matchCollection[0].Groups["title"], releaseTitle, mappedTitle)), out var languageTag);

            int.TryParse(matchCollection[0].Groups["releaseyear"].Value, out var releaseyear);

            var lastVolumeChapterStringIndex = matchCollection[0].Groups["title"].EndIndex();

            ParsedWorkInfo result;

            if (matchCollection[0].Groups["issueyear"].Success)
            {
                result = ParseMagazineIssue(matchCollection[0], releaseTitle);
                lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, matchCollection[0].EndIndex());
            }
            else if (releaseyear < 1900)
            {
                result = new ParsedWorkInfo
                {
                    ReleaseTitle = releaseTitle,
                    VolumeNumbers = [0],
                    ChapterNumbers = Array.Empty<decimal>(),
                    AbsoluteChapterNumbers = Array.Empty<decimal>(),
                    NumberedSpecial = matchCollection[0].Groups["special"].Value.Equals("SP", StringComparison.OrdinalIgnoreCase)
                };

                foreach (Match matchGroup in matchCollection)
                {
                    var chapterCaptures = matchGroup.Groups["chapter"].Captures.Cast<Capture>().ToList();
                    var absoluteChapterCaptures = matchGroup.Groups["absolutechapter"].Captures.Cast<Capture>().ToList();

                    // Allows use to return a list of 0 chapters (We can handle that as a full volume release)
                    if (chapterCaptures.Any())
                    {
                        var firstStr = chapterCaptures.First().Value;
                        var lastStr = chapterCaptures.Last().Value;
                        var first = ParseDecimal(firstStr);
                        var last = ParseDecimal(lastStr);

                        if (!IsValidRange(first, last, chapterCaptures.Count))
                        {
                            return null;
                        }

                        var hasDecimal = firstStr.Contains('.') || lastStr.Contains('.');
                        var decimalEndRange = chapterCaptures.Count == 2 ? GetDecimalEndRange(first, last) : null;

                        if (decimalEndRange == null && (hasDecimal || (first % 1) != 0 || (last % 1) != 0))
                        {
                            if (chapterCaptures.Count != 1)
                            {
                                return null;
                            }

                            var workNumber = GetWorkNumber(first, result);

                            if (first >= TO_ABSOLUTE_THRESHOLD && !result.NumberedSpecial)
                            {
                                result.AbsoluteChapterNumbers = [workNumber];
                                result.ChapterNumbers = [];
                            }
                            else
                            {
                                result.ChapterNumbers = [workNumber];
                            }

                            if (matchGroup.Groups["special"].Success)
                            {
                                result.Special = true;
                            }

                            lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, chapterCaptures.First().EndIndex());
                        }
                        else
                        {
                            var count = last - first + 1;
                            var chapterRange = decimalEndRange ?? Enumerable.Range((int)first, (int)count).Select(n => (decimal)n).ToArray();

                            if (first >= TO_ABSOLUTE_THRESHOLD && !result.NumberedSpecial)
                            {
                                result.AbsoluteChapterNumbers = chapterRange;
                                result.ChapterNumbers = [];
                            }
                            else
                            {
                                result.ChapterNumbers = chapterRange;
                            }

                            if (matchGroup.Groups["special"].Success)
                            {
                                result.Special = true;
                            }

                            lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, chapterCaptures.Last().EndIndex());
                        }

                        if (matchGroup.Groups["partletter"].Success)
                        {
                            result.IsChapterPart = true;
                            var partLetter = matchGroup.Groups["partletter"].Value.ToLowerInvariant();

                            if (partLetter.Length == 1 && partLetter[0] >= 'a' && partLetter[0] <= 'd')
                            {
                                result.ChapterPart = partLetter[0] - 'a' + 1;
                            }
                        }
                    }

                    if (absoluteChapterCaptures.Any())
                    {
                        var first = ParseDecimal(absoluteChapterCaptures.First().Value);
                        var last = ParseDecimal(absoluteChapterCaptures.Last().Value);

                        if (!IsValidRange(first, last, absoluteChapterCaptures.Count))
                        {
                            return null;
                        }

                        var decimalEndRange = absoluteChapterCaptures.Count == 2 ? GetDecimalEndRange(first, last) : null;

                        if (decimalEndRange == null && ((first % 1) != 0 || (last % 1) != 0))
                        {
                            if (absoluteChapterCaptures.Count != 1)
                            {
                                return null;
                            }

                            var workNumber = absoluteChapterCaptures[0].Value.StartsWith('.') ? first : GetWorkNumber(first, result);

                            result.AbsoluteChapterNumbers = [workNumber];

                            lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, absoluteChapterCaptures.First().EndIndex());
                        }
                        else
                        {
                            var count = last - first + 1;
                            result.AbsoluteChapterNumbers = decimalEndRange ?? Enumerable.Range((int)first, (int)count).Select(n => (decimal)n).ToArray();

                            if (matchGroup.Groups["special"].Success)
                            {
                                result.Special = true;
                            }

                            lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, absoluteChapterCaptures.Last().EndIndex());
                        }
                    }

                    if (matchGroup.Groups["issuelabel"].Success)
                    {
                        result.IssueLabel = matchGroup.Groups["issuelabel"].Value;
                        lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, matchGroup.Groups["issuelabel"].EndIndex());
                    }
                    else if (!chapterCaptures.Any() && !absoluteChapterCaptures.Any())
                    {
                        // Check to see if this is an "Extras" or "SUBPACK" release, if it is, set
                        // IsVolumeExtra so they can be filtered out
                        if (!matchCollection[0].Groups["extras"].Value.IsNullOrWhiteSpace())
                        {
                            result.IsVolumeExtra = true;
                        }

                        // Partial volume packs will have a volumepart group so they can be differentiated
                        // from a full volume/single chapter release
                        var volumePart = matchCollection[0].Groups["volumepart"].Value;

                        if (volumePart.IsNotNullOrWhiteSpace())
                        {
                            result.VolumePart = Convert.ToInt32(volumePart);
                            result.IsPartialVolume = true;
                        }
                        else if (matchCollection[0].Groups["special"].Success)
                        {
                            result.Special = true;
                        }
                        else
                        {
                            result.FullVolume = true;
                        }
                    }

                    if (chapterCaptures.Count == 2 && matchCollection[0].Groups["chaptercount"].Success && chapterCaptures.Last().Value == matchCollection[0].Groups["chaptercount"].Value)
                    {
                        result.ChapterNumbers = Array.Empty<decimal>();
                        result.FullVolume = true;
                    }
                }

                if (matchCollection[0].Groups["chapterpart"].Success)
                {
                    result.IsChapterPart = true;
                    var chapterPartValue = matchCollection[0].Groups["chapterpart"].Value;

                    if (int.TryParse(chapterPartValue, out var chapterPart))
                    {
                        result.ChapterPart = chapterPart;
                    }
                    else if (chapterPartValue.Length == 1)
                    {
                        var letter = char.ToLowerInvariant(chapterPartValue[0]);

                        if (letter >= 'a' && letter <= 'd')
                        {
                            result.ChapterPart = letter - 'a' + 1;
                        }
                    }

                    if (matchCollection[0].Groups["chapterparttotal"].Success && int.TryParse(matchCollection[0].Groups["chapterparttotal"].Value, out var chapterPartTotal))
                    {
                        result.ChapterPartTotal = chapterPartTotal;
                    }
                }

                var volumes = new List<int>();

                foreach (Capture itemCapture in matchCollection[0].Groups["volumeitem"].Captures)
                {
                    var bounds = NumberRegex().Matches(itemCapture.Value).Select(m => int.TryParse(m.Value, out var number) ? number : -1).ToArray();

                    if (bounds.Any(b => b < 0))
                    {
                        continue;
                    }

                    volumes.AddRange(Enumerable.Range(bounds[0], Math.Max(1, bounds[^1] - bounds[0] + 1)));
                    lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, itemCapture.EndIndex());
                }

                foreach (Capture volumeCapture in matchCollection[0].Groups["volume"].Captures)
                {
                    if (int.TryParse(volumeCapture.Value, out var parsedVolume))
                    {
                        volumes.Add(parsedVolume);

                        lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, volumeCapture.EndIndex());
                    }
                }

                var packChapters = new List<decimal>();

                foreach (Capture packCapture in matchCollection[0].Groups["packchapteritem"].Captures)
                {
                    var bounds = NumberRegex().Matches(packCapture.Value).Select(m => decimal.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();

                    if (bounds.Length == 2 && (bounds[1] < bounds[0] || bounds[1] - bounds[0] >= MAX_CHAPTER_RANGE))
                    {
                        continue;
                    }

                    if (bounds.Length == 2 && decimal.Floor(bounds[1]) >= decimal.Ceiling(bounds[0]))
                    {
                        packChapters.AddRange(Enumerable.Range((int)decimal.Ceiling(bounds[0]), (int)decimal.Floor(bounds[1]) - (int)decimal.Ceiling(bounds[0]) + 1).Select(c => (decimal)c));
                    }

                    packChapters.AddRange(bounds);

                    lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, packCapture.EndIndex());
                }

                result.PackChapterNumbers = packChapters.Distinct().Order().ToArray();

                var distinctVolumes = volumes.Distinct().OrderBy(s => s).ToList();
                result.FullVolume &= distinctVolumes.Count > 0;

                if (distinctVolumes.Count is 1 or > 2 || matchCollection[0].Groups["list"].Success)
                {
                    result.VolumeNumbers = distinctVolumes;
                }
                else if (distinctVolumes.Count == 2)
                {
                    result.VolumeNumbers = Enumerable.Range(distinctVolumes.First(), distinctVolumes.Last() - distinctVolumes.First() + 1).ToList();
                }
                else if (result.NumberedSpecial)
                {
                    result.VolumeNumbers = [0];
                }
                else if (result.AbsoluteChapterNumbers.Empty() && result.ChapterNumbers.Any() && result.IsChapterPart)
                {
                    result.AbsoluteChapterNumbers = result.ChapterNumbers;
                    result.ChapterNumbers = [];
                }
                else if (!result.AbsoluteChapterNumbers.Any() && result.ChapterNumbers.Any())
                {
                    // If no volume was found and it's not an absolute only release it should be treated as a mini series and volume 1
                    result.VolumeNumbers = [1];
                    result.IsMiniSeries = true;
                }
            }
            else
            {
                // Try to Parse as a chronological release

                var releasemonth = 0;
                var releaseday = 0;

                if (matchCollection[0].Groups["ambiguousreleasemonth"].Success &&
                    matchCollection[0].Groups["ambiguousreleaseday"].Success)
                {
                    var ambiguousReleasemonth = Convert.ToInt32(matchCollection[0].Groups["ambiguousreleasemonth"].Value);
                    var ambiguousReleaseday = Convert.ToInt32(matchCollection[0].Groups["ambiguousreleaseday"].Value);

                    if (ambiguousReleaseday <= 12 && ambiguousReleasemonth <= 12)
                    {
                        throw new InvalidDateException("Ambiguous Date, cannot validate month and day with {0} and {1}", true, ambiguousReleasemonth, ambiguousReleaseday);
                    }

                    releasemonth = ambiguousReleasemonth;
                    releaseday = ambiguousReleaseday;
                }
                else if (matchCollection[0].Groups["shortreleasemonth"].Success)
                {
                    var shortMonthValue = matchCollection[0].Groups["shortreleasemonth"].Value;

                    if (ShortMonths.TryGetValue(shortMonthValue.ToLowerInvariant(), out var shortMonth))
                    {
                        releasemonth = shortMonth;
                        releaseday = Convert.ToInt32(matchCollection[0].Groups["releaseday"].Value);
                    }
                    else
                    {
                        throw new InvalidDateException("Unable to determine air month from month: {0}", shortMonthValue);
                    }
                }
                else
                {
                    releasemonth = Convert.ToInt32(matchCollection[0].Groups["releasemonth"].Value);
                    releaseday = Convert.ToInt32(matchCollection[0].Groups["releaseday"].Value);
                }

                // Swap day and month if month is bigger than 12 (scene fail)
                if (releasemonth > 12)
                {
                    (releaseday, releasemonth) = (releasemonth, releaseday);
                }

                DateTime releaseDate;

                try
                {
                    releaseDate = new DateTime(releaseyear, releasemonth, releaseday);
                }
                catch (Exception)
                {
                    throw new InvalidDateException("Invalid date found: {0}-{1}-{2}", true, releaseyear, releasemonth, releaseday);
                }

                // Allow early releases, but reject dates too far in the future (most likely a parse error)
                if (releaseDate > DateTime.Now.AddDays(14).Date)
                {
                    throw new InvalidDateException("Invalid date found: {0}", true, releaseDate);
                }

                // If the parsed air date is before 1970 and the title year wasn't matched (not a match for the Plex DVR format) throw an error
                if (releaseDate < new DateTime(1970, 1, 1) && matchCollection[0].Groups["titleyear"].Value.IsNullOrWhiteSpace())
                {
                    throw new InvalidDateException("Invalid date found: {0}", true, releaseDate);
                }

                lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, matchCollection[0].Groups["releaseyear"].EndIndex());
                lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, matchCollection[0].Groups["releasemonth"].EndIndex());
                lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, matchCollection[0].Groups["releaseday"].EndIndex());

                result = new ParsedWorkInfo
                {
                    ReleaseTitle = releaseTitle,
                    VolumeNumbers = [0],
                    ReleaseDate = releaseDate.ToString(Work.RELEASE_DATE_FORMAT),
                };

                var partMatch = matchCollection[0].Groups["part"];

                if (partMatch.Success)
                {
                    result.DailyPart = Convert.ToInt32(partMatch.Value);
                }
            }

            lastVolumeChapterStringIndex = mappedTitle.GetOriginalEndIndex(lastVolumeChapterStringIndex);

            if (lastVolumeChapterStringIndex < releaseTitle.Length)
            {
                var releaseTokens = releaseTitle.Substring(lastVolumeChapterStringIndex);
                var romanizedTitle = RomanizedVolumeTitleRegex().Match(releaseTokens);
                var prefix = romanizedTitle.Groups["prefix"].Value.Trim();
                var isLanguageTag = !prefix.Contains(' ') && LanguageParser.ParseLanguages(prefix).Any(l => l != Language.Unknown);

                result.ReleaseTokens = romanizedTitle.Success && !isLanguageTag ? releaseTokens.Remove(romanizedTitle.Index, romanizedTitle.Length) : releaseTokens;
            }
            else
            {
                result.ReleaseTokens = releaseTitle;
            }

            if (languageTag != null)
            {
                result.ReleaseTokens = $"{languageTag} {result.ReleaseTokens}";
            }

            result.SeriesTitle = seriesName;
            result.SeriesTitleInfo = GetSeriesTitleInfo(result.SeriesTitle, matchCollection);
            result.RunNumber = matchCollection[0].Groups["run"].Value.ParseInt32();

            Logger.Debug("Chapter Parsed. {0}", result);

            return result;
        }

        private static decimal[] GetDecimalEndRange(decimal first, decimal last)
        {
            var whole = decimal.Truncate(last);

            if ((first % 1) != 0 || whole == last || whole < first)
            {
                return null;
            }

            GetWorkNumber(last, out var chapterPart);

            if (chapterPart != null)
            {
                return null;
            }

            return Enumerable.Range((int)first, (int)(whole - first) + 1).Select(n => (decimal)n).Append(TrimTrailingZeros(last)).ToArray();
        }

        private static bool IsValidRange(decimal first, decimal last, int count)
        {
            if (first > last)
            {
                return false;
            }

            return count == 1 || (last - first < MAX_CHAPTER_RANGE && !(first < 1900 && last is >= 1900 and < 2100));
        }

        private static bool IsIncompleteMatch(MatchCollection matchCollection, string title, bool hasFileExtension)
        {
            var explicitChapter = ChapterPrefixAbsoluteRegex().Match(title);

            if (!explicitChapter.Success)
            {
                explicitChapter = EpisodePrefixAbsoluteRegex().Match(title);
            }

            foreach (Match match in matchCollection)
            {
                var label = match.Groups["issuelabel"].Value;
                var dot = label.LastIndexOf('.');

                if (dot >= 0 && IsoLanguages.FindByName(label[(dot + 1)..]) != null)
                {
                    return true;
                }

                if (match.Groups["issuelanguage"] is { Success: true } language && (hasFileExtension || IsoLanguages.FindByName(language.Value) == null))
                {
                    return true;
                }

                var numbers = match.Groups["chapter"].Captures
                    .Concat(match.Groups["absolutechapter"].Captures)
                    .ToList();

                if (numbers.Any(n => !n.Value.Contains('.') && DecimalSuffixRegex().IsMatch(title[n.EndIndex()..])))
                {
                    return true;
                }

                if (IsPartOfRange(match.Groups["chapter"], title) || IsPartOfRange(match.Groups["absolutechapter"], title))
                {
                    return true;
                }

                if (match.Groups["chapter"].Success && ChapterMarkerSuffixRegex().IsMatch(title[match.Groups["chapter"].Captures[^1].EndIndex()..]))
                {
                    return true;
                }

                if (numbers.Count == 0 && match.Groups["volume"].Success && RangeSuffixRegex().IsMatch(title[match.Groups["volume"].Captures[^1].EndIndex()..]))
                {
                    return true;
                }

                if (numbers.Count == 0 && match.Groups["volume"].Success && VolumeRangePrefixRegex().IsMatch(title[..match.Groups["volume"].Captures[0].Index]))
                {
                    return true;
                }

                if (match.Groups["volume"].Captures.Any(v => DecimalSuffixRegex().Match(title[v.EndIndex()..]) is { Success: true, Length: 2 }))
                {
                    return true;
                }

                var titleGroup = match.Groups["title"];
                var firstNumber = numbers
                    .Concat(match.Groups["volume"].Captures)
                    .Where(n => n.Index >= titleGroup.EndIndex())
                    .MinBy(n => n.Index);

                if (explicitChapter.Success && firstNumber != null &&
                    explicitChapter.Groups["absolutechapter"].Captures[0].Index < firstNumber.Index)
                {
                    return true;
                }

                if (titleGroup.Success && firstNumber != null &&
                    title[titleGroup.EndIndex()..firstNumber.Index].All(c => c is '.' or '_' or ' ') &&
                    NumberingWordAtEndRegex().IsMatch(title[..firstNumber.Index]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsAmbiguousVolumeList(MatchCollection matchCollection, string title)
        {
            var volumeItems = matchCollection[0].Groups["volumeitem"].Captures;

            if (volumeItems.Count < 2)
            {
                return false;
            }

            var lastItem = volumeItems[^1];
            var previousNumbers = NumberRegex().Matches(volumeItems[^2].Value);

            return lastItem.Value.Length >= 3 &&
                   int.TryParse(lastItem.Value, out var lastNumber) &&
                   int.TryParse(previousNumbers[^1].Value, out var previousNumber) &&
                   lastNumber != previousNumber + 1 &&
                   BareCommaRegex().IsMatch(title[volumeItems[^2].EndIndex()..lastItem.Index]) &&
                   !VolumeSuffixRegex().IsMatch(title[lastItem.EndIndex()..]);
        }

        private static bool IsPartOfRange(Group group, string title)
        {
            return group.Success &&
                   (RangePrefixRegex().IsMatch(title[..group.Captures[0].Index]) ||
                    (group.Captures.Count == 1 && RangeSuffixRegex().IsMatch(title[group.Captures[^1].EndIndex()..])));
        }

        public static bool TryParseTagNumber(string value, out decimal number)
        {
            number = 0;

            return value.IsNotNullOrWhiteSpace() &&
                   decimal.TryParse(ParserCommon.FractionNumberRegex.Replace(value.Trim()), NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        }

        public static decimal GetWorkNumber(decimal number, out int? chapterPart)
        {
            var whole = decimal.Truncate(number);
            var fraction = number - whole;

            chapterPart = null;

            if (fraction is 0.1m or 0.2m or 0.3m or 0.4m)
            {
                chapterPart = (int)(fraction * 10);

                return whole;
            }

            return TrimTrailingZeros(number);
        }

        private static decimal TrimTrailingZeros(decimal number) => number / 1.000000000000000000000000000000000m;

        public static bool IsMarkedDecimal(string title)
        {
            return MarkedDecimalRegex().IsMatch(title.Replace("【", "[").Replace("】", "]"));
        }

        private static string RemoveSeriesTitle(string title, string releaseTitle, MappedTitle mappedTitle, Group titleGroup, string seriesTitle, string releaseGroup)
        {
            if (!titleGroup.Success || titleGroup.Length == 0 || seriesTitle.IsNullOrWhiteSpace())
            {
                return title;
            }

            var start = mappedTitle.GetOriginalStartIndex(titleGroup.Captures[0].Index);
            var end = mappedTitle.GetOriginalEndIndex(titleGroup.EndIndex());

            if (end <= start || end > releaseTitle.Length || end > title.Length || string.CompareOrdinal(title, start, releaseTitle, start, end - start) != 0)
            {
                return title;
            }

            var candidate = start;

            while (candidate < end)
            {
                var seriesStart = candidate;

                while (seriesStart < end && !char.IsLetterOrDigit(title[seriesStart]))
                {
                    seriesStart++;
                }

                var seriesEnd = GetSeriesTitleEnd(title, seriesStart, end, seriesTitle);

                if (seriesEnd >= 0)
                {
                    if (releaseGroup != null && title.IndexOf("-" + releaseGroup, seriesStart, seriesEnd - seriesStart, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return title;
                    }

                    var tags = TitleTagRegex().Matches(title, seriesStart).TakeWhile(m => m.Index < seriesEnd).ToList();

                    if (tags.Count != 0)
                    {
                        seriesEnd = Math.Max(seriesEnd, tags[^1].EndIndex());
                    }

                    return title[..seriesStart] + string.Join(" ", tags.Select(m => m.Value)) + title[seriesEnd..];
                }

                var next = title.IndexOfAny([']', ')'], candidate, end - candidate);

                if (next < 0)
                {
                    break;
                }

                candidate = next + 1;
            }

            return title;
        }

        private static int GetSeriesTitleEnd(string title, int start, int end, string seriesTitle)
        {
            var letters = seriesTitle.Where(char.IsLetterOrDigit).ToList();
            var matched = 0;
            var index = start;

            for (; index < end && matched < letters.Count; index++)
            {
                if (!char.IsLetterOrDigit(title[index]))
                {
                    continue;
                }

                if (char.ToUpperInvariant(title[index]) != char.ToUpperInvariant(letters[matched]))
                {
                    return -1;
                }

                matched++;
            }

            return matched == letters.Count ? index : -1;
        }

        private static void KeepMarkedDecimal(ParsedWorkInfo result, string title)
        {
            var marked = MarkedDecimalRegex().Match(title);

            if (result.NumberedSpecial || !marked.Success)
            {
                return;
            }

            var number = TrimTrailingZeros(decimal.Parse(marked.Groups["number"].Value, CultureInfo.InvariantCulture));
            var whole = decimal.Truncate(number);

            if (!result.IsDecimalChapterPart)
            {
                if (!result.ChapterNumbers.Concat(result.AbsoluteChapterNumbers).SequenceEqual([number]))
                {
                    return;
                }
            }
            else if ((number - whole) * 10 != result.ChapterPart)
            {
                return;
            }
            else if (result.ChapterNumbers.SequenceEqual([whole]))
            {
                result.ChapterNumbers = [number];
            }
            else if (result.AbsoluteChapterNumbers.SequenceEqual([whole]))
            {
                result.AbsoluteChapterNumbers = [number];
            }
            else
            {
                return;
            }

            result.IsChapterPart = false;
            result.IsDecimalChapterPart = false;
            result.ChapterPart = null;
            result.ChapterPartTotal = null;
            result.Special = true;
        }

        private static decimal GetWorkNumber(decimal number, ParsedWorkInfo result)
        {
            var workNumber = GetWorkNumber(number, out var chapterPart);

            if (chapterPart.HasValue)
            {
                result.IsChapterPart = true;
                result.IsDecimalChapterPart = true;
                result.ChapterPart = chapterPart;
            }

            return workNumber;
        }

        private static bool ValidateBeforeParsing(string title)
        {
            if (title.ToLower().Contains("password") && title.ToLower().Contains("yenc"))
            {
                Logger.Debug("");
                return false;
            }

            if (!title.Any(char.IsLetterOrDigit))
            {
                return false;
            }

            var titleWithoutExtension = FileExtensions.RemoveFileExtension(title);

            if (RejectHashedReleasesRegexes.Any(v => v.IsMatch(titleWithoutExtension)))
            {
                Logger.Debug("Rejected Hashed Release Title: " + title);
                return false;
            }

            if (VolumeFolderRegexes.Any(v => v.IsMatch(titleWithoutExtension)))
            {
                Logger.Debug("Rejected Volume Folder Release Title: " + title);
                return false;
            }

            return true;
        }

        private static string GetSubGroup(MatchCollection matchCollection)
        {
            var subGroup = matchCollection[0].Groups["subgroup"];

            if (subGroup.Success && !subGroup.Value.All(char.IsDigit) && !subGroup.Value.EndsWith("コミック") && !ReleaseGroupParser.IsBracketTagWord(subGroup.Value))
            {
                return subGroup.Value;
            }

            return string.Empty;
        }

        private static string GetReleaseHash(MatchCollection matchCollection)
        {
            var hash = matchCollection[0].Groups["hash"];

            if (hash.Success)
            {
                var hashValue = hash.Value.Trim('[', ']', '(', ')');

                if (hashValue.Equals("1280x720"))
                {
                    return string.Empty;
                }

                return hashValue;
            }

            return string.Empty;
        }

        private static int ParseNumber(string value)
        {
            var normalized = ConvertToNumerals(value.Normalize(NormalizationForm.FormKC));

            if (int.TryParse(normalized, out var number))
            {
                return number;
            }

            number = Array.IndexOf(Numbers, value.ToLower());

            if (number != -1)
            {
                return number;
            }

            throw new FormatException(string.Format("{0} isn't a number", value));
        }

        private static decimal ParseDecimal(string value)
        {
            var normalized = ConvertToNumerals(value.Normalize(NormalizationForm.FormKC));

            if (decimal.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            {
                return number;
            }

            throw new FormatException(string.Format("{0} isn't a number", value));
        }

        private static string ConvertToNumerals(string input)
        {
            var result = new StringBuilder(input.Length);

            foreach (var c in input.ToCharArray())
            {
                if (char.IsNumber(c))
                {
                    result.Append(char.GetNumericValue(c));
                }
                else
                {
                    result.Append(c);
                }
            }

            return result.ToString();
        }

        public static bool IsColoredEdition(string title)
        {
            if (title.IsNullOrWhiteSpace())
            {
                return false;
            }

            title = FileExtensions.RemoveFileExtension(title).Replace("【", "[").Replace("】", "]");

            if (!title.Contains(' ') && title.Contains("__"))
            {
                title = UnderscoresRegex().Replace(title, " ");
            }

            return ColoredEditionRegex().IsMatch(title.Replace('_', ' '));
        }
    }
}
