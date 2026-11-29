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
            DailyChapterWithYearInTitleRegex(),
            DailyChaptersWithoutTitleRegex(),
            MultiPartChaptersNoTitleVRegex(),
            MultiPartChaptersNoTitleXRegex(),
            ChaptersNoTitleMultiRegex(),
            SplitChaptersRegex(),
            SplitChapterLetterRegex(),
            SplitChapterPartOfTotalRegex(),
            SplitChapterPartSlashTotalRegex(),
            SplitChapterPartSlashRegex(),
            SplitChapterPartLetterRegex(),
            SplitChapterPartOnlyRegex(),
            ChapterVolumeExplicitRegex(),
            SplitChapterDecimalWithVolumeRegex(),
            SplitChapterDecimalRegex(),
            ChaptersNoTitleSingleRegex(),
            VolumeNumberedSubtitleRegex(),
            VolumeRangeChapterRangeRegex(),
            AnimeSubGroupTitleAbsoluteVolumeChapterParenRegex(),
            AnimeSubGroupTitleAbsoluteVolumeChapterDashRegex(),
            AnimeSubGroupTitleVolumeChapterRegex(),
            AnimeSubGroupTitleChapterAbsoluteRegex(),
            AnimeSubGroupTitleAbsolutePlusVolumeChapterRegex(),
            AnimeSubGroupTitleMultiChapterPlusAbsoluteRegex(),
            AnimeSubGroupTitleVolumePlusAbsoluteRegex(),
            AnimeSubGroupTitleBatchTildeRegex(),
            AnimeSubGroupTitleVolumeBracketsRegex(),
            AnimeSubGroupTitleTrailing3DigitSubtitleRegex(),
            AnimeSubGroupTitleTrailingNumberAbsoluteRegex(),
            VolumePackWithChaptersRegex(),
            VolumeRangeListRegex(),
            CommaVolumeListRegex(),
            SubGroupMultiVolumePackRegex(),
            SubGroupPartialVolumePackRegex(),
            AnimeSubGroupTitleFullVolumeRegex(),
            JapaneseMangaSubGroupChapterRangeRegex(),
            JapaneseMangaSubGroupSingleChapterRegex(),
            AnimeSubGroupTitleTrailing3DigitAbsoluteRegex(),
            AnimeSubGroupTitleDashAbsoluteRegex(),
            AnimeSubGroupTitleBatchRangeRegex(),
            VolumeChapterNoTitleRegex(),
            ComicSubGroupIssueRegex(),
            ExplicitBracketedVolumeRegex(),
            AnimeSubGroupTitleAbsoluteRegex(),
            MultiChapterRepeatedVRegex(),
            MultiChapterRepeatedXRegex(),
            SingleChapterSpecialPointFiveRegex(),
            SingleChapterTrailingSlashRegex(),
            AnimeTitleVolumeChapterAbsoluteSubGroupRegex(),
            MultiChapterTrailingSlashRegex(),
            AnimeTitleChapterSubGroupHashRegex(),
            AnimeTitleAbsolute3DigitSubGroupHashRegex(),
            AnimeTitleAbsoluteYearSubGroupRegex(),
            AnimeTitleTrailingAbsoluteHashRegex(),
            JapaneseVarietyShowRegex(),
            JapaneseVarietyShowAbsoluteRegex(),
            ComicIssueOfTotalRegex(),
            ComicRunIssueYearRegex(),
            ComicIssueNumberRegex(),
            ChaptersReleaseDateVolumeChapterOnlyRegex(),
            ChaptersReleaseDateVolumeChapterRegex(),
            ComicVolChRegex(),
            AnimeTitleAbsoluteHashRegex(),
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
            Anime4DigitAbsoluteBatchRegex(),
            Anime4DigitAbsoluteRegex(),
            MiniSeriesChapterReleaseDateRegex(),
            ChaptersReleaseDatePartRegex(),
            ChaptersReleaseDateRegex(),
            AnimeTitle4DigitAbsoluteSubGroupRegex(),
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
            AnimeTitleVolumeAbsoluteEPRegex(),
            AnimeFrenchTitleSingleChapterRegex(),
            AnimeAbsoluteSquareBracketsRegex(),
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
            AnimeTitleAbsoluteC195Regex(),
            DailyChaptersShortMonthRegex(),
            DutchFlemishRegex(),
            ChaptersSingleDigitRegex(),
            ITunesVolumeRegex(),
            ITunesDashRegex(),
            MiniSeriesPartNumberRegex(),
            MiniSeriesPartWordRegex(),
            AnimeRangeEpRegex(),
            AnimeTitleAbsoluteE66Regex(),
            ChapterPrefixAbsoluteRegex(),
            EpisodePrefixAbsoluteRegex(),
            AnimeTitleChapterAbsoluteRegex(),
            AnimeRange1to10Regex(),
            AnimeTitleChapitreAbsoluteRegex(),
            AnimeAniLibriaTVRegex(),
            SimpleVolumeTemporadaRegex(),
            BareSplitChapterLetterRegex(),
            FacsimileEditionAbsoluteChapterRegex(),
            AnimeTitleAbsoluteChapterRegex(),
            AnimeTitleAbsoluteBracesRegex(),
            ExtantMultiChapterRegex(),
            VolumeOnlyPoorlyNamedAnimeRegex(),
            ChaptersNoTitleSingleDigitRegex(),
            AnimeOVASpecialRegex(),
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

            // TODO: Skip for anime specials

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

                releaseTitle = releaseTitle.Replace("【", "[").Replace("】", "]");

                if (!releaseTitle.Contains(' ') && releaseTitle.Contains("__"))
                {
                    releaseTitle = UnderscoresRegex().Replace(releaseTitle, " ").Trim();
                }

                foreach (var replace in ParserCommon.PreSubstitutionRegex)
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
                        if (IsIncompleteMatch(match, simpleTitle))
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

                                result.CollectedEdition = CollectedEditionRegex().IsMatch(releaseTitle);
                                result.ColoredEdition = IsColoredEdition(releaseTitle);
                                result.TranslationType = TranslationParser.ParseTranslationType(releaseTitle);
                                result.Upscaled = UpscaleParser.IsUpscaled(title);
                                result.Webtoon = WebtoonParser.IsWebtoon(title);
                                result.CoverToCover = CoverToCoverParser.IsCoverToCover(title);
                                result.Languages = LanguageParser.ParseReleaseLanguages(result.ReleaseTokens, title);
                                Logger.Debug("Languages parsed: {0}", string.Join(", ", result.Languages));

                                result.Quality = QualityParser.ParseQuality(title);
                                Logger.Debug("Quality parsed: {0}", result.Quality);

                                result.ReleaseGroup = ReleaseGroupParser.ParseReleaseGroup(releaseGroupTitle);
                                result.Publisher = QualityParser.ParsePublisher(title);

                                var subGroup = GetSubGroup(match);

                                if (!subGroup.IsNullOrWhiteSpace() && !ReleaseGroupParser.HasRawReleaseGroup(releaseGroupTitle))
                                {
                                    result.ReleaseGroup = subGroup;
                                }

                                Logger.Debug("Release Group parsed: {0}", result.ReleaseGroup);

                                result.CoverYear = GetCoverYear(result);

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
        private static partial Regex AnimeSpecialMarkerRegex();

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

        [GeneratedRegex(@"(?:^|[-_. ]|(?<=\d))C(?:h(?:ap(?:ter)?)?)?\.?[-_ ]*\d{1,4}(?:-\d{1,4})?x\d+(?=$|[-_. ()\[\]])", RegexOptions.IgnoreCase)]
        private static partial Regex ScanlationChapterSuffixRegex();

        [GeneratedRegex(@"^.+?[-_. ]+Глава[-_. ]?(?<number>\d{1,4})-\k<number>(?=$|[-_. (\[])", RegexOptions.IgnoreCase)]
        private static partial Regex RussianRepeatedChapterRegex();

        [GeneratedRegex(@"\[[^\[\]]+\]|\([^()]+\)|\{[^{}]+\}")]
        private static partial Regex AnimeVolumeReleaseMetadataRegex();

        public static ParsedWorkInfo ParseVolumeTitle(string title)
        {
            var releaseTitle = FileExtensions.RemoveFileExtension(title);

            if (AnimeSpecialMarkerRegex().IsMatch(releaseTitle) || NumberedSpecialMarkerRegex().IsMatch(releaseTitle))
            {
                return null;
            }

            // Anime volume packs are commonly named after the volume's own title with no volume or
            // chapter numbers. ParsingService will determine the correct series and volume number
            // from scene mappings.
            var seriesTitle = AnimeVolumeReleaseMetadataRegex().Replace(releaseTitle, " ");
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
                    Year = int.TryParse(VolumeTitleYearRegex().Match(releaseTitle).Groups["year"].Value, out var year) ? year : 0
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
                Languages = LanguageParser.ParseLanguages(releaseTitle),
                Quality = QualityParser.ParseQuality(title),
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

            if (!match.Success)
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
            seriesName = ColoredEditionRegex().Replace(seriesName, "");
            seriesName = RemoveReleaseMarkers(seriesName);
            seriesName = CompiledChapterRangeRegex().Replace(seriesName, "");
            seriesName = RequestInfoRegex().Replace(seriesName, "").Trim(' ');

            return UncensoredSuffixRegex().Replace(seriesName, "");
        }

        private static ParsedWorkInfo ParseMatchCollection(MatchCollection matchCollection, string releaseTitle, MappedTitle mappedTitle)
        {
            var seriesName = LanguageParser.RemoveTrailingLanguageTag(CleanSeriesName(matchCollection[0].Groups["title"].Value), out var languageTag);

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

                        if (hasDecimal || (first % 1) != 0 || (last % 1) != 0)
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
                            var chapterRange = Enumerable.Range((int)first, (int)count).Select(n => (decimal)n).ToArray();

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

                        if (matchGroup.Groups["splitchapter"].Success)
                        {
                            result.IsSplitChapter = true;
                            var splitLetter = matchGroup.Groups["splitchapter"].Value.ToLowerInvariant();

                            if (splitLetter.Length == 1 && splitLetter[0] >= 'a' && splitLetter[0] <= 'd')
                            {
                                result.SplitPart = splitLetter[0] - 'a' + 1;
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

                        if ((first % 1) != 0 || (last % 1) != 0)
                        {
                            if (absoluteChapterCaptures.Count != 1)
                            {
                                return null;
                            }

                            var workNumber = GetWorkNumber(first, result);

                            result.AbsoluteChapterNumbers = [workNumber];

                            lastVolumeChapterStringIndex = Math.Max(lastVolumeChapterStringIndex, absoluteChapterCaptures.First().EndIndex());
                        }
                        else
                        {
                            var count = last - first + 1;
                            result.AbsoluteChapterNumbers = Enumerable.Range((int)first, (int)count).Select(n => (decimal)n).ToArray();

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

                if (matchCollection[0].Groups["splitpart"].Success)
                {
                    result.IsSplitChapter = true;
                    var splitPartValue = matchCollection[0].Groups["splitpart"].Value;

                    if (int.TryParse(splitPartValue, out var splitPart))
                    {
                        result.SplitPart = splitPart;
                    }
                    else if (splitPartValue.Length == 1)
                    {
                        var letter = char.ToLowerInvariant(splitPartValue[0]);

                        if (letter >= 'a' && letter <= 'd')
                        {
                            result.SplitPart = letter - 'a' + 1;
                        }
                    }

                    if (matchCollection[0].Groups["splittotal"].Success && int.TryParse(matchCollection[0].Groups["splittotal"].Value, out var splitTotal))
                    {
                        result.SplitTotal = splitTotal;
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
                else if (result.AbsoluteChapterNumbers.Empty() && result.ChapterNumbers.Any() && result.IsSplitChapter)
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
                // Try to Parse as a daily show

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

            Logger.Debug("Chapter Parsed. {0}", result);

            return result;
        }

        private static bool IsValidRange(decimal first, decimal last, int count)
        {
            if (first > last)
            {
                return false;
            }

            return count == 1 || (last - first < MAX_CHAPTER_RANGE && !(first < 1900 && last is >= 1900 and < 2100));
        }

        private static bool IsIncompleteMatch(MatchCollection matchCollection, string title)
        {
            var explicitChapter = ChapterPrefixAbsoluteRegex().Match(title);

            if (!explicitChapter.Success)
            {
                explicitChapter = EpisodePrefixAbsoluteRegex().Match(title);
            }

            foreach (Match match in matchCollection)
            {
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

        public static decimal GetWorkNumber(decimal number, out int? splitPart)
        {
            var whole = decimal.Truncate(number);
            var fraction = number - whole;

            splitPart = null;

            if (fraction is 0.1m or 0.2m or 0.3m or 0.4m)
            {
                splitPart = (int)(fraction * 10);

                return whole;
            }

            return TrimTrailingZeros(number);
        }

        private static decimal TrimTrailingZeros(decimal number) => number / 1.000000000000000000000000000000000m;

        private static decimal GetWorkNumber(decimal number, ParsedWorkInfo result)
        {
            var workNumber = GetWorkNumber(number, out var splitPart);

            if (splitPart.HasValue)
            {
                result.IsSplitChapter = true;
                result.IsDecimalSplit = true;
                result.SplitPart = splitPart;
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

            if (subGroup.Success && !subGroup.Value.All(char.IsDigit) && !subGroup.Value.EndsWith("コミック"))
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

        // ==================== ReportTitleRegex Patterns ====================

        // Daily chapter with year in series title and release time after date (Plex DVR format)
        [GeneratedRegex(@"^^(?<title>.+?\((?<titleyear>\d{4})\))[-_. ]+(?<releaseyear>19[4-9]\d|20\d\d)(?<sep>[-_]?)(?<releasemonth>0\d|1[0-2])\k<sep>(?<releaseday>[0-2]\d|3[01])[-_. ]\d{2}[-_. ]\d{2}[-_. ]\d{2}", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex DailyChapterWithYearInTitleRegex();

        [GeneratedRegex(@"\((?<year>(?:19|20)\d{2})\)", RegexOptions.Compiled)]
        private static partial Regex VolumeTitleYearRegex();

        // Daily chapters without title (2018-10-12, 20181012)
        [GeneratedRegex(@"^(?<releaseyear>19[6-9]\d|20\d\d)(?<sep>[-_]?)(?<releasemonth>0\d|1[0-2])\k<sep>(?<releaseday>[0-2]\d|3[01])(?!\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex DailyChaptersWithoutTitleRegex();

        // Multi-Part chapters without a title (V01C05.V01C06, v03.Ch.001.v03.Ch.002)
        [GeneratedRegex(@"^(?:\W*(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,3}(?!\d+))[-_. ]*(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?){1,2}(?<chapter>\d{1,3}(?!\d+)))+){2,}", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiPartChaptersNoTitleVRegex();

        // Multi-Part chapters without a title (1x05.1x06)
        [GeneratedRegex(@"^(?:\W*(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:x{1,2}(?<chapter>\d{1,3}(?!\d+)))+){2,}", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiPartChaptersNoTitleXRegex();

        // Chapters without a title, Multi (V01C04C05, 1x04x05, etc)
        [GeneratedRegex(@"^(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:[-_]|C(?:h(?:ap(?:ter)?)?)?|x){1,2}(?<chapter>\d{2,3}(?!\d+))){2,})", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersNoTitleMultiRegex();

        // Split chapters (V01C05a, V01C05b, etc)
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:[-_ ]?(?:C(?:h(?:ap(?:ter)?)?)?|x))(?<chapter>\d{2,3}(?!\d+))(?<splitchapter>[a-d])(?:[ _.])))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SplitChaptersRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>[^\]]+)\][-_. ]?)?(?<title>[^\[\]()]+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_. ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:Ch(?:ap(?:ter)?)?\.?[-_. ]*(?<chapter>\d{1,4})|C[-_. ]?(?<chapter>\d{2,4}))(?<splitchapter>[a-d])(?=[-_. ()\[\]]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SplitChapterLetterRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>[^\]]+)\][-_. ]?)?(?<title>[^\[\]()]+?)[-_. ]+(?<!\d[-.])(?<chapter>\d{1,4})(?<splitchapter>[ab])(?=[-_. ()\[\]]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex BareSplitChapterLetterRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>[^\]]+)\][-_. ]?)?(?<title>.+?\bNo\.?[-_. ]*\d{1,4}[-_. ]+Facsimile[-_. ]+Edition)[-_. ]+(?<absolutechapter>(?<!\d)\d{2,4}(\.\d{1,2})?)(?!\d|[ip])(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex FacsimileEditionAbsoluteChapterRegex();

        // Split chapters with "Part X of Y" format, with optional volume (Title.v01.Ch.012.Part.1.of.3 or Title - Chapter 12 Part 1 of 3)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_ ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<chapter>\d{1,4})[-_. ]+\(?(?:Part|Pt\.?)[-_. ]?(?<splitpart>\d{1,2})[-_. ]+(?:of[-_. ]?)(?<splittotal>\d{1,2})\)?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SplitChapterPartOfTotalRegex();

        // Split chapters with X/Y format, with optional volume (Title.v02.Ch.008[1/3] or Title c012 [2/3])
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_ ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<chapter>\d{1,4})[-_. ]*[(\[]?(?<splitpart>\d{1,2})[/\\](?<splittotal>\d{1,2})[)\]]?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SplitChapterPartSlashTotalRegex();

        // Split chapters with "Part X/Y" format (Title.v05.Ch.015.Part.2/3)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_ ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<chapter>\d{1,4})[-_. ]+(?:Part[-_. ]?)(?<splitpart>\d{1,2})[/\\](?<splittotal>\d{1,2})", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SplitChapterPartSlashRegex();

        // Split chapters with "Part X" only (no total), with optional volume (Title.v04.Ch.009.Part.1 or Title.v04.Ch.009.Fade.Out.Part.1)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_ ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<chapter>\d{1,4})(?:[-_. ]+[A-Za-z]+)*[-_. ]+\(?(?:Part|Pt\.?)[-_. ]?(?<splitpart>\d{1,2})\)?(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SplitChapterPartOnlyRegex();

        // Split chapters with letter-based Part (Part.A, Part.B, Part.C) or Side (Side.A, Side.B), with optional volume
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?\.?[-_ ]?)(?<volume>(?<!\d+)\d{1,4}(?!\d+))[-_. ]+)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<chapter>\d{1,4})[-_. ]+(?:Part|Side)[-_. ]?(?<splitpart>[A-Da-d])(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SplitChapterPartLetterRegex();

        // Split chapters with decimal notation and volume (Title.v01.Ch.3.2, Title_v02_Ch.25.1)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:V(?:ol(?:ume)?)?\.?\s*)(?<volume>(?<!\d+)\d{1,3}(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?\.?\s*)(?<chapter>\d{1,4}\.[1-46-9])(?!\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SplitChapterDecimalWithVolumeRegex();

        // Split chapters with decimal notation without volume (Title - c012.1, Title Chapter 12.2, Title - 012.3)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*)(?<absolutechapter>\d{1,4}\.[1-46-9])(?!\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SplitChapterDecimalRegex();

        // Chapters without a title, Single (V01C05, 1x05)
        [GeneratedRegex(@"^(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:[-_ ]?(?:C(?:h(?:ap(?:ter)?)?)?|x))(?<chapter>\d{2,3}(?!\d+))))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersNoTitleSingleRegex();

        // Anime - [SubGroup] Title Absolute (Volume+Chapter)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+))(?:[-_. ])+\((?:(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}(?<chapter>\d{2}(?!\d+))))(?:v\d+)?(?:\)(?!\d+)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleAbsoluteVolumeChapterParenRegex();

        // Anime - [SubGroup] Title Absolute - Volume+Chapter
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+))(?:[-_. ](?<![()\[!]))+(?:(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}(?<chapter>\d{2}(?!\d+))))(?:v\d+)?(?:[_. ](?!\d+)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleAbsoluteVolumeChapterDashRegex();

        // Anime - [SubGroup] Title Volume+Chapter
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:[-_\W](?<![()\\[!]))+(?:(?:V(?:ol(?:ume)?)?[-_. ]?(?<volume>(?<!\d+)\d{1,3}(?!\d+))|(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?![ ]-[ ]))[-_. ]*(?:(?:C(?:h(?:ap(?:ter)?)?)?|x)[-_. ]?(?<chapter>\d{2,3}(?:\.\d{1,2}(?!\d|\.\d))?(?!\d+))(?:-(?<chapter>\d{2,3}(?!\d+)))?)+)(?:[-_. ](?<absolutechapter>\d{3,4}))?(?:v\d+)?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleVolumeChapterRegex();

        // Anime - [SubGroup] Title Chapter Absolute Chapter Number
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?))(?:[-_. ]*(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+)))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleChapterAbsoluteRegex();

        // Anime - [SubGroup] Title Absolute Chapter Number + Volume+Chapter
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?<absolutechapter>\d{2,3}(\.\d{1,2})?))+(?:_|-|\s|\.)+\(?(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}(?<chapter>\d{2}(?!\d+)))+)\)?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleAbsolutePlusVolumeChapterRegex();

        // Anime - [SubGroup] Title Volume+Chapter + Absolute Chapter Number
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:V?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}(?<chapter>\d{2}(?!\d+))){2,})(?:(?:_|-|\s|\.)+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+|\-[a-z])))*.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleMultiChapterPlusAbsoluteRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\](?:_|-|\s|\.)?)(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:V?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}(?<chapter>\d{2}(?!\d+)))+)(?:(?:_|-|\s|\.)+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+|\-[a-z])))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleVolumePlusAbsoluteRegex();

        // Anime - [SubGroup] Title with trailing number Absolute Chapter Number - Batch separated with tilde
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?[^-]+?)(?:(?<![-_. ]|\b[0]\d+) - )[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+))\s?~\s?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+))(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleBatchTildeRegex();

        // Anime - [SubGroup] Title with volume number in brackets Absolute Chapter Number
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>[^-]+?)[_. ]+?\((?:V(?:ol(?:ume)?)?)[_. ](?<volume>\d+)\)[-_. ]+?(?:[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleVolumeBracketsRegex();

        // Anime - [SubGroup] Title with trailing 3-digit number and sub title - Absolute Chapter Number
        [GeneratedRegex(@"^\[(?<subgroup>[^\]]+?)\][-_. ]?(?<title>[^]]+?)(?:[-_. ]{3}?(?<absolutechapter>\d{2}(\.\d{1,2})?(?!-?\d+|-[a-z]+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleTrailing3DigitSubtitleRegex();

        // Anime - [SubGroup] Title with trailing number Absolute Chapter Number
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>[^-]+?)(?:(?<![-_. ]|\b[0]\d+) - )(?:[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleTrailingNumberAbsoluteRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+V(?:ol(?:ume)?)?\.?[_. ]?(?<volume>(?<!\d)\d{1,3})(?:[_. ]*(?<list>,)[_. ]*(?:V(?:ol(?:ume)?)?\.?[_. ]?)?(?<volume>\d{1,3})(?!\d))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex CommaVolumeListRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+\(?V(?:ol(?:ume)?)?\.?[_. ]?(?<volumeitem>(?<![0-9])[0-9]{1,3}(?:-V?[0-9]{1,3})?)(?:[_. ]*(?<list>,|[&+](?=[_. ]*V))[_. ]*(?:V(?:ol(?:ume)?)?\.?[_. ]?)?(?<volumeitem>[0-9]{1,3}(?:-V?[0-9]{1,3})?)(?![0-9a-z]))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex VolumeRangeListRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+\(?V(?:ol(?:ume)?)?\.?[_. ]?(?<volumeitem>(?<![0-9])[0-9]{1,3}(?:-V?[0-9]{1,3})?)(?:[_. ]*(?<list>,|[&+＋])[_. ]*V(?:ol(?:ume)?)?\.?[_. ]?(?<volumeitem>[0-9]{1,3}(?:-V?[0-9]{1,3})?))*(?:[_. ]*[&+＋][_. ]*(?:C(?:h(?:ap(?:ter)?)?)?\.?[_. ]?)?(?<packchapteritem>[0-9]{3,4}(?:\.[0-9]{1,2})?(?:-[0-9]{3,4}(?:\.[0-9]{1,2})?)?)|[_. ]*,[_. ]*(?:C(?:h(?:ap(?:ter)?)?)?\.?[_. ]?(?<packchapteritem>[0-9]{3,4}(?:\.[0-9]{1,2})?(?:-[0-9]{3,4}(?:\.[0-9]{1,2})?)?)|(?<packchapteritem>[0-9]{3,4}(?:\.[0-9]{1,2})?-[0-9]{3,4}(?:\.[0-9]{1,2})?|[0-9]{4}(?:\.[0-9]{1,2})?)))(?![0-9a-z])", RegexOptions.IgnoreCase)]
        public static partial Regex VolumePackWithChaptersRegex();

        [GeneratedRegex(@"[-_. ]+[0-9]{3,4}-[0-9]{3,4}[-_. ]+as[-_. ]*$", RegexOptions.IgnoreCase)]
        private static partial Regex CompiledChapterRangeRegex();

        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)[-_. ]+(?:V(?:ol(?:ume)?)?|T(?:ome)?|Том[а]?)\.?[_. ]?(?<volume>(?<!\d)\d{1,3})(?:(?:[-~](?:V(?:ol(?:ume)?)?|T(?:ome)?|Том[а]?)?|[-_. ]{1,3}(?:V(?:ol(?:ume)?)?|T(?:ome)?|Том[а]?))\.?(?<volume>\d{1,3})(?!\d))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SubGroupMultiVolumePackRegex();

        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)(?:\W+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))\W+(?:(?:Part\W?|p)(?<volumepart>\d{1,2}(?!\d+)))+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SubGroupPartialVolumePackRegex();

        // Anime - [SubGroup] Title with trailing number V## (Full volume)
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)[-_. ]+(?:V(?:ol(?:ume)?)?|T(?:ome)?|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]?(?<volume>(?<!\d+)\d{1,3}(?![cx]?\d+))(?![-~]\d)(?![-_. ]*C(?:h(?:ap(?:ter)?)?)?[-_. ]?\d).+?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleFullVolumeRegex();

        // Anime - [SubGroup] Title with trailing number Absolute Chapter Number (3 digit)
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>[^-]+?)(?:(?<![-_. ]|\b[0]\d+)[_ ]+)(?:[-_. ]?(?<absolutechapter>\d{3}(\.\d{1,2})?(?!\d+|-[a-z]+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleTrailing3DigitAbsoluteRegex();

        // Anime - [SubGroup] Title - Absolute Chapter Number
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)(?:(?<!\b[0]\d+))(?:[. ]-[. ](?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-])))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleDashAbsoluteRegex();

        // Anime - [SubGroup] Title Absolute Chapter Number - Absolute Chapter Number (batches)
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)(?:(?<!\b[0]\d+))(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-]))[. ]-[. ](?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-]))(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleBatchRangeRegex();

        // Comic - [SubGroup] Title Issue(s) #X-Y
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)[-_. ]+Issues?[-_. ]?#?(?<absolutechapter>\d{1,4}(\.\d{1,2})?)(?:[-~](?<absolutechapter>\d{1,4}(\.\d{1,2})?))?(?:[-_. ]+\(?(?:S\d+|V\d+)\)?)?.*?(?<hash>[(\[]\w{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ComicSubGroupIssueRegex();

        // Anime - [SubGroup] Title Absolute Chapter Number
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)[-_. ]+\(?(?:[-_. ]?#?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|-[a-z]+|\.\d|[ ]?[巻권卷册話화话]))(?:[-~](?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))?)+\)?(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$|\.mkv)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeSubGroupTitleAbsoluteRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+\(?(?:V(?:ol(?:ume)?)?[-_. ]?(?<volume>(?<!\d)\d{1,3})-(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>\d{1,3})[-_. ]*(?!C2C)C(?:h(?:ap(?:ter)?)?)?[-_. ]?|(?<volume>(?<!\d)\d{1,3})-(?<volume>\d{1,3})[-_. ]*x)(?<chapter>\d{1,5}(?!\d))(?:(?:[-_. ]*x|-|[-_. ]*(?=C(?!2C)))(?!C2C)(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)?(?<chapter>\d{1,5}(?!\d)))*", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex VolumeRangeChapterRangeRegex();

        // Multi-chapter Repeated (V01C05 - V01C06, v07.Ch.022 - v07.Ch.023, v42.Ch.10688 - Ch.10692)
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,3}(?!\d+))[-_. ]*(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?){1,2}(?<chapter>\d{1,5}(?!\d+)))(?:(?:[-_\W](?<![()\[!]))+(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?:\d{1,3}[-_. ]*)?)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>\d{1,5}(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiChapterRepeatedVRegex();

        // Multi-chapter Repeated (1x05 - 1x06)
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:x{1,2}(?<chapter>\d{1,3}(?!\d+)))+){2,}", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiChapterRepeatedXRegex();

        // Single chapters with a title followed by ".0/.5 [SP|Extra|Omake]"
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*)?(?<chapter>\d{1,4}\.[05])(?<special>[-_. ]*\[(?:SP|Extra|Omake)\]))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SingleChapterSpecialPointFiveRegex();

        // Single chapters with trailing info in slashes
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*(?<chapter>\d{2,3}(?!\d+|(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_|-){1,2}\d+))).+?(?:\[.+?\])(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SingleChapterTrailingSlashRegex();

        // Anime - Title Volume ChapterNumber + Absolute Chapter Number [SubGroup]
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|-){1,2}[-_. ]*(?<chapter>(?<!\d+)\d{2}(?!\d+)))+)[-_. (]+?(?:[-_. ]?(?<absolutechapter>(?<!\d+)\d{3}(\.\d{1,2})?(?!\d+|[pi])))+.+?\[(?<subgroup>.+?)\](?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleVolumeChapterAbsoluteSubGroupRegex();

        // Multi-Chapter with trailing info in slashes
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*(?<chapter>\d{2,3}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*(?<chapter>\d{2,3}(?!\d+)))+).+?(?:\[.+?\])(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiChapterTrailingSlashRegex();

        // Anime - Title Absolute Chapter Number [SubGroup] [Hash]? (Series Title Chapter 99-100)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]Chapter(?:[-_. ]+(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:.+?)\[(?<subgroup>.+?)\].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleChapterSubGroupHashRegex();

        // Anime - Title Absolute Chapter Number [SubGroup] [Hash]
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:_|-|\s|\.)+(?<absolutechapter>\d{3}(\.\d{1,2})(?!\d+)))+(?:.+?)\[(?<subgroup>.+?)\].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleAbsolute3DigitSubGroupHashRegex();

        // Anime - Title Absolute Chapter Number (Year) [SubGroup]
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{2}(?!\d+))[-_. ](\(\d{4}\))[-_. ]\[(?<subgroup>.+?)\]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleAbsoluteYearSubGroupRegex();

        // Anime - Title with trailing number, Absolute Chapter Number and hash
        [GeneratedRegex(@"^(?<title>[^-]+?)(?:(?<![-_. ]|\b[0]\d+) - )(?:[-_. ]?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+)))+(?:[-_. ]+(?<special>special|ova|ovd))?.*?(?<hash>[(\[][0-9A-F]{8}[)\]])(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleTrailingAbsoluteHashRegex();

        // Anime - Title Absolute Chapter Number [Hash]
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:_|-|\s|\.)+(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|\.\d)))+(?:[-_. ]+(?<special>special|ova|ovd))?[-_. ]+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleAbsoluteHashRegex();

        // Chapters with releasedate AND volume/chapter number, capture volume/chapter only
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<releasedate>\d{4}\W+[0-1][0-9]\W+[0-3][0-9])(?!\W+[0-3][0-9])[-_. ](?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+)))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x)(?<chapter>(?<!\d+)(?:\d{1,3})(?!\d+)))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersReleaseDateVolumeChapterOnlyRegex();

        // Chapters with releasedate AND volume/chapter number
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<releaseyear>\d{4})\W+(?<releasemonth>[0-1][0-9])\W+(?<releaseday>[0-3][0-9])(?!\W+[0-3][0-9]).+?(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+)))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x)(?<chapter>(?<!\d+)(?:\d{1,3})(?!\d+)))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersReleaseDateVolumeChapterRegex();

        // Chapters with absolute chapter number AND releasedate (TJET Wrestling)
        [GeneratedRegex(@"^(?<title>.+?)?[-_. ](?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)\d{2,3}(?!\d+))[-_. ](?<releaseyear>\d{4})\W+(?<releasemonth>[0-1][0-9])\W+(?<releaseday>[0-3][0-9])(?!\W+[0-3][0-9]).+?(?:\[[a-z]+\])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersAbsoluteReleaseDateRegex();

        // Single or multi chapter releases with multiple titles (Title1 / Title2 / ... / V1C1-2 of 6)
        [GeneratedRegex(@"^((?<title>.*?)[ ._]\/[ ._])+\(?V(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)?[ ._]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+))(?:-(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))?(?:[ ._]of[ ._](?<chaptercount>\d{1,2}))?\)?[ ._][\(\[]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiTitleVolumeChapterRegex();

        // Multi-chapter with title (V01C99-100, V01C05-06, V01.Ch.009-010, V22.Ch.5363-5366)
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)(?:\d{1,3})(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>\d{2,4}(?!\d+))(?:-(?<chapter>\d{2,4}(?!\d+)))+(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiChapterTitleVCRangeRegex();

        // Multi-chapter with title (V01C05-06, V01C05-6, V01.Ch.05-06)
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:(?:V(?:ol(?:ume)?)?|Band|Bd\.|Tom[eo])[-_. ]?)(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))[-_. ]*(?:(?:C(?:h(?:ap(?:ter)?)?)?|Cap(?:[íi]tulo|\.)?|Kap(?:itel|\.)?)[-_. ]?)(?<chapter>\d{1,2}(?!\d+))(?:-(?<chapter>\d{1,2}(?!\d+)))+(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiChapterTitleSEShortRangeRegex();

        // Chapters with Chinese and English title
        [GeneratedRegex(@"^(?<title>[\u4E00-\u9FCC]+)[_. ](?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}[-_. ]*(?<chapter>\d{2,3}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*(?<chapter>\d{2,3}(?!\d+)))*)(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersChineseEnglishTitleRegex();

        // Chapters with a title, Single chapters (V01C05, V01.Ch.05, 1x05, etc) & Multi-chapter (V01C05-06, V01C05C06)
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?(?<volume>(?<!\d+)(?:\d{1,3})(?!\d+))[-_. ]*|(?<volume>(?<!\d+)0\d{1,2}(?!\d+))[-_. ]*|(?<volume>(?<!\d+|\bNo\.?[-_. ]*)(?:\d{1,3})(?!\d+))(?=\W?x))(?:C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]){1,2}[-_. ]*(?<chapter>\d{2,4}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}[-_. ]*(?<chapter>\d{2,4}(?!\d+)))*)(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersTitleSingleMultiRegex();

        // Chapters with year prefix, Single (Y2016C05, 2016.C05, etc) - treats 4-digit as year metadata, chapter as absolute
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<releaseyear>(?<!\d+)(?:\d{4})(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?|\WC(?:h(?:ap(?:ter)?)?)?|_){1,2}(?<absolutechapter>\d{2,4}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|\WC(?:h(?:ap(?:ter)?)?)?|_){1,2}(?<absolutechapter>\d{2,3}(?!\d+)))*)\W?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersTitle4DigitVolumeSRegex();

        // Chapters with year prefix using x separator (2016x05, etc) - treats 4-digit as year metadata, chapter as absolute
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+(?<releaseyear>(?<!\d+)(?:\d{4})(?!\d+))(?:x|\Wx){1,2}(?<absolutechapter>\d{2,4}(?!\d+))(?:(?:\-|x|\Wx|_){1,2}(?<absolutechapter>\d{2,3}(?!\d+)))*)\W?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersTitle4DigitVolumeXRegex();

        // Chapters with a title, Single chapters (v01.05)
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_\W](?<![()\[!]))+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)(?:\d{2})(?!\d+))(?:\.)(?<chapter>\d{2,3}(?!\d+))(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersTitleDotSeparatorRegex();

        // Multi-volume pack
        [GeneratedRegex(@"^(?<title>(?:(?!第?\d{1,3}[-‐~～]\d{1,3}[巻권卷册]|第\d{1,3}巻).)+?)(Complete Series)?[-_. ]+(?:V(?:ol(?:ume)?s?)?|T(?:om[eo]s?)?|Band|Bände|Bd\.?|Books|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[_. ]{0,2}(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:(?:(?:[-_. ]{1}|[-_. ]{3}|[ ]?[–—~][ ]?|[ ](?:to|à|bis)[ ])(?:(?:V(?:ol(?:ume)?)?|T(?:om[eo])?|Band|Bd)\.?)?[_. ]?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+)))+|(?<list>[ ]?[+&][ ]?)(?:(?:V(?:ol(?:ume)?)?|T(?:om[eo])?|Band|Bd)\.?)?[_. ]?(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+)))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiVolumePackRegex();

        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+Том[а]?[-_. ]?(?<volume>\d{1,3})[-_. ]+(?<chapter>\d{1,4})-(?<chapter>\d{1,4})[-_. ]+Глав[аы](?=$|[-_. (\[])", RegexOptions.IgnoreCase)]
        public static partial Regex RussianPostfixChapterRangeRegex();

        // Partial volume pack
        [GeneratedRegex(@"^(?<title>.+?)(?:\W+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))\W+(?:(?:(?:Part|Vol)\W?|(?<!\d+\W+)C(?:h(?:ap(?:ter)?)?)?|p)(?<volumepart>\d{1,2}(?!\d+)))+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex PartialVolumePackRegex();

        // Anime - 4 digit absolute chapter number in batch (1017-1088)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?\(?(?<absolutechapter>\d{4}(\.\d{1,2})?(?!\d+))[-](?<absolutechapter>\d{4}(\.\d{1,2})?(?!\d+))\)?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex Anime4DigitAbsoluteBatchRegex();

        // Anime - 4 digit absolute chapter number
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?(?<absolutechapter>\d{4}(\.\d{1,2})?(?!\d+))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex Anime4DigitAbsoluteRegex();

        // Anime - Title 4-digit Absolute Chapter Number [SubGroup]
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)\d{4}(?!\d+))[-_. ]\[(?<subgroup>.+?)\]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitle4DigitAbsoluteSubGroupRegex();

        // Mini-Series with year in title, treated as volume 1
        [GeneratedRegex(@"^(?<title>.+?\d{4})(?:\W+(?:(?:Part\W?|C(?!h))(?<chapter>\d{1,2}(?!\d+))(?!(?!v\d)[a-z]))+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MiniSeriesYearInTitleRegex();

        // Mini-Series multi chapters labelled as C1-C2
        [GeneratedRegex(@"^(?<title>.+?)(?:[-._ ][cC])(?<chapter>\d{2,3}(?!\d+))(?:(?:\-?[cC])(?<chapter>\d{2,3}(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MiniSeriesMultiChapterCRegex();

        // Mini-Series with chapter and release date (Korean format: Title.CXX.YYMMDD → Title.CXX.YYYY.MM.DD after preprocessing)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:C(?:h(?:ap(?:ter)?)?)?|E)[-_. ]?(?<chapter>\d{1,4})[-_. ]+\d{4}[-_. ]+[0-1][0-9][-_. ]+[0-3][0-9]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MiniSeriesChapterReleaseDateRegex();

        // Chapters with releasedate and part (2018.04.28.Part.2)
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<releaseyear>\d{4})[-_. ]+(?<releasemonth>[0-1][0-9])[-_. ]+(?<releaseday>[0-3][0-9])(?![-_. ]+[0-3][0-9])[-_. ]+Part[-_. ]?(?<part>[1-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersReleaseDatePartRegex();

        // 3-digit volume number (Title.V001C01)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{3}(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{2}(?!\d+))(?:-[cx](?<chapter>(?<!\d+)\d{2}(?!\d+)))?([_. ]|$)(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ThreeDigitVolumeRegex();

        // Mini-Series, chapters labelled as XofY
        [GeneratedRegex(@"^(?<title>.+?)(?:\W+(?:(?<chapter>(?<!\d+)\d{1,2}(?!\d+))of\d+)+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MiniSeriesXofYRegex();

        // Supports Volume 01 Chapter 03
        [GeneratedRegex(@"(?:.*(?:""|^))(?<title>.*?)(?:[-_\W](?<![()\[]))+(?:\W?Volume\W?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)+(?:Chapter\W)(?:[-_. ]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex VolumeChapterExplicitRegex();

        [GeneratedRegex(@"^(?!.*?(?<![a-z])(?:V(?:ol(?:ume)?)?|Band|Bd|Tom[eo])\.?[-_ ]*\d.*?Chapter)(?<title>.+?)[-_. ]+Chapter[._ ]+(?<chapter>\d{1,4}(?:\.\d{1,2})?)[_. ]+Volume[._ ]+(?<volume>\d{1,3})(?=$|[-_. (\[])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChapterVolumeExplicitRegex();

        // Comic - Vol.N Ch.N (single chapter only, not ranges like C01-15 or C2-3 or "Ch.3 and 4")
        [GeneratedRegex(@"^(?:\[(?<subgroup>[^\]]+)\][-_. ]*)?[(\[]*(?<title>.+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?|Band|Bd|Tom[eo])\.?\s*)(?<volume>(?<!\d+)0*\d{1,3}(?!\d+))[-_. ]*(?:(?:C(?:h(?:apter)?)?|Cap(?:[íi]tulo)?|Kap(?:itel)?)\.?\s*)(?<chapter>(?<!\d+)\d{1,4}(?:\.\d{1,2}(?!\.\d))?)(?:(?:-|[ ]-[ ]|[ ]?[–—~][ ]?)(?:C(?:h(?:apter)?)?\.?\s*)?(?<chapter>\d{1,4})(?:v\d)?(?=[ ]*(?:$|[\[(])|[ ]-[ ](?!\d)|\.[a-z0-9]{2,4}$)|(?!\d+|-\d))(?![-_. ]+and[-_. ]+\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ComicVolChRegex();

        // Comic - Issue/# number (supports ranges like #1-5, #Issue10, Issue#1, Issue 1, i.42)
        [GeneratedRegex(@"(?:.*(?:""|^))(?<title>.+?)(?:[-_. ]+V(?:(?<seriesyear>(?:19|20)\d{2})|\d{1,3}))?[-_. ]+(?:Issues?[-_. ]*#(?:[_. ]|-(?!0*[1-9](?!\d|\.\d)))*|#(?:[_. ]|-(?!0*[1-9](?!\d|\.\d)))*(?:Issues?(?:[_. ]|-(?!0*[1-9](?!\d|\.\d)))*)?|Issues?(?:[_. ]|-(?!0*[1-9](?!\d|\.\d)))*|i[-_. ]*)(?<absolutechapter>-?(?<!\d+)\d{1,4}(?:\.\d{1,2})?(?!\d+))(?:(?:[-~]|[ ]?[–—][ ]?|[ ]-[ ](?=\d+(?:v\d)?(?:[ ]*(?:$|[\[(])|[ ]-[ ](?!\d))))(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?))?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ComicIssueNumberRegex();

        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. ]+V(?:(?<seriesyear>(?:19|20)\d{2})|\d{1,3}))?(?:(?:[-_. ]+Issues?[-_. ]*|[-_. ]+)#[ ]?(?<issuelabel>\d{1,4}(?:\.\d{1,2})?\.[A-Z]{1,4}|\d{1,4}(?-i:[A-Z]{1,3})|(?-i:[A-Z])\d{1,3})(?=$|[ (\[{]|[._-]+(?:[(\[{]|v\d))|(?:[-_. ]+Issues?[-_. ]*|[-_. ]+)#[ ]?(?<issuelabel>(?-i:[A-Z](?:[a-z]{1,7})?))(?=[ ]*$|[-_. ]*[(\[{]|[-_. ]+v\d)|(?<!(?:^|[-_. ])Ch(?:ap(?:ter)?)?\.?)[ ](?<issuelabel>\d{1,4}\.(?!(?:U?HQ|E?LQ|MQ|SD|F?HD|UHD)(?![A-Z]))(?-i:[A-Z]{2,4}))(?=$|[ ]+(?:v\d|[(\[{])))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ComicIssueLabelRegex();

        [GeneratedRegex(@"^(?<title>.+?)(?:[._ ]Issues?)?[._](?<absolutechapter>-0*\d{1,4})(?=[._ ]*[(\[])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ComicNegativeIssueRegex();

        [GeneratedRegex(@"^(?!.*[(\[][0-9A-F]{8}[)\]]$)(?:\[(?:DEU|GER|FRA?|ITA|SPA|NLD|HRV|ELL|JPN|HUN|SWE|DAN|SRP|POR|KOR)\][ ]+)?(?!\[)(?<title>(?:(?!(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Part|(?<!\d)[SE]|x(?!-)|(?<!\.)(?-i:[ciI])|(?<![-.])(?-i:C)|(?<!\.)(?-i:C)(?=\d)|Глав[аы]|Issues?|No)[-_. ]*\d|\d[ ]*(?:,(?!\d{3}(?!\d))|[+&~–—-]|bis|à|of)[ ]*\d|(?<![\d.])(?:\d{1,3}|\d+\.\d+)[ ]+-[ ]|#|[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่).)+?)(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|Issues?|No))(?<!(?:^|[_. ])[ci])(?<!-(?-i:[ciI]))(?<![ ]-)[ ]#?(?:(?<issuelabel>\d{0,4}½|\d{1,4}(?-i:[A-Z]{1,2}))|(?<absolutechapter>1000000|(?<!(?<!\p{L}-\d*)\d[ ]#?)\d{1,2}(?:\.\d{1,2})?|\d{3,4}(?:\.\d{1,2})?))[ ]\((?:19|20)\d{2}\)(?=[ ]*$|[ ]+\()", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ComicScanIssueYearRegex();

        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+V(?:ol(?:ume)?)?(?:[ ]?\.+[ ]?|[ _])?(?<!\d)\d{1,2}[_ ]+(?<absolutechapter>\d{1,2})(?!\d)(?=[-_. ]*(?:$|[(\[{]|V(?:19|20)\d{2}\b|\d{1,4}p\b|-[ ]))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ComicRunShortIssueRegex();

        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+V[1-9](?:[_. ]+(?<absolutechapter>\d{3})(?=[_. ]+\((?:19|20)\d{2}\)(?:$|[-_. (\[]))|-(?<absolutechapter>\d{3})$)", RegexOptions.IgnoreCase)]
        public static partial Regex ComicRunIssueYearRegex();

        [GeneratedRegex(@"^(?<title>.+?)(?<![-_. \d])(?:[-_. ]+\([ ]*(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?)[ ]+of[ ]+\d{1,4}[ ]*\)|(?<!(?:#|(?<![\d.])(?:\d{1,3}|\d+\.\d+)[ ]+-[ ]).*)(?:[ ]+V\d{1,2})?[ ]+(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?)[ ]+(?:\(of[ ]+\d{1,4}\)|(?<!\b(?:Part|Pt|Book|Bk)\.?[ ]+\d{1,4}(?:\.\d{1,2})?[ ]+)of[ ]+\d{1,4}))(?=$|[-_. (\[])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ComicIssueOfTotalRegex();

        [GeneratedRegex(@"^(?:\[(?<subgroup>[^\]]+)\][-_. ]*)?(?<title>.+?)[-_. ]+V(?:ol(?:ume)?)?\.?[-_ ]?(?<volume>0*\d{1,3})(?!\d|\.\d)[ ]+-[ ]+(?=[1-9]\d*(?:st|nd|rd|th)?[ ]+\p{L}|(?:19|20)\d{2}[-–—](?:19|20)\d{2}(?=$|[ (\[]))(?!.*?(?:\b(?:Ch(?:ap(?:ters?)?)?|c|Issue)\.?[ ]?\d|#[ ]?\d))", RegexOptions.IgnoreCase)]
        public static partial Regex VolumeNumberedSubtitleRegex();

        [GeneratedRegex(ChapterPrefixTitle + "(?:" + ChapterPrefixWords + ")" + ChapterPrefixNumber + ChapterPrefixRange + ChapterPrefixEnd, RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChapterPrefixAbsoluteRegex();

        [GeneratedRegex(ChapterPrefixTitle + "(?:" + ChapterPrefixEpisode + ")" + ChapterPrefixNumber + ChapterPrefixRange + ChapterPrefixEnd, RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex EpisodePrefixAbsoluteRegex();

        [GeneratedRegex(@"^\.\d{1,2}(?=$|[ _\[(]|v\d|\.(?!\d)|-|[–—~])", RegexOptions.IgnoreCase)]
        private static partial Regex DecimalSuffixRegex();

        [GeneratedRegex(@"^(?:-|[ ]?[–—~][ ]?|[ ]-[ ](?=\d+(?:\.\d{1,2})?(?:v\d)?(?:[ ]*(?:$|[\[(])|[ ]-[ ](?!\d))))\d{1,4}(?:\.\d{1,2})?(?=$|[ \[(]|v\d|\.[a-z0-9]{2,4}$)", RegexOptions.IgnoreCase)]
        private static partial Regex RangeSuffixRegex();

        [GeneratedRegex(@"(?:Ch(?:ap(?:ters?)?)?|c|Cap(?:[íi]tulo)?|Kap(?:itel)?|#)\.?[ ]?\d{1,4}(?:\.\d{1,2})?(?:-|[ ]?[–—~][ ]?|[ ]-[ ])$", RegexOptions.IgnoreCase)]
        private static partial Regex RangePrefixRegex();

        [GeneratedRegex(@"^[-_.]?(?!C2C(?:\b|_))C\d", RegexOptions.IgnoreCase)]
        private static partial Regex ChapterMarkerSuffixRegex();

        [GeneratedRegex(@"[ ._]*[(\[]?\b(?:The[ ._]|L')?(?:(?:Omnibus|Kanzenban|[2-9][ ._-]?in[ ._-]?1|Int[ée]grale|Doppelband)(?:[ ._]Edition)?|(?:Deluxe|Perfect|Collector'?s|Ultimate)[ ._]Edition)\b[)\]]?", RegexOptions.IgnoreCase)]
        public static partial Regex CollectedEditionRegex();

        [GeneratedRegex(@"[ ._]*(?:-[ ._]*)?[(\[]?\b(?:(?:Digital[ ._])?(?:Official[ ._])?(?:Full[ ._-]?)?Colou?r(?:ed)?[ ._](?:Comics|Edition|Version)|(?:Official[ ._]Colou?red|Full[ ._-]?Colou?r(?:ed)?)(?=[)\]]|[ ._-]*(?:$|[(\[]|v(?:ol(?:ume)?)?\.?[-_. ]?\d|第|\d)))\b[)\]]?|[ ._]*(?:セミ|フル)?カラー版", RegexOptions.IgnoreCase)]
        public static partial Regex ColoredEditionRegex();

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

        [GeneratedRegex(@"(?<=\S) +(?:Uncensored|\(Uncensored\)|\[Uncensored\]) *$", RegexOptions.IgnoreCase)]
        private static partial Regex UncensoredSuffixRegex();

        [GeneratedRegex(@"^(?:(?:第|제)[ ]?(?:\d{1,4}[ ]?[巻권卷册話화话])?|\d{1,4}[ ]?[巻권卷册話화话])?[ ]?[-~～—–]?$")]
        private static partial Regex NumberingOnlyTitleRegex();

        [GeneratedRegex(@"(?<![\d.]|시즌[ ]?|[\p{L}-[第제]])\d{1,3}[-~～]$")]
        private static partial Regex VolumeRangePrefixRegex();

        [GeneratedRegex(@"(?:(?:^|[-_. ])(?:Vol(?:ume)?|Ch(?:ap(?:ters?)?)?|Ep(?:isode)?|Band|Bd|Tom[eo]|Cap[íi]tulo|Kapitel)[._ ]*|(?:^|[-_ ])(?:Cap|Kap)\.[_ ]+)$", RegexOptions.IgnoreCase)]
        private static partial Regex NumberingWordAtEndRegex();

        // Comic - Vol only release
        [GeneratedRegex(@"(?:.*(?:""|^))(?<title>(?:(?!第?\d{1,3}[-‐~～]\d{1,3}[巻권卷册]|第?\d{1,3}[巻권卷册話화话](?!\p{L})|[(\[]V(?:ol(?:ume)?)?\.?[ ]?\d).)+?)[-_. ]+(?:(?:V(?:ol(?:ume)?)?|Band|Bd|Tom[eo]|T(?=(?:\d{1,2}|1\d{2}(?!.*[-_. ]V(?:ol(?:ume)?)?\.?\s*\d))(?:[-_. ]|$)))[._\s]*)(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?![-_. ]*(?:(?:C(?:h(?:ap(?:ter)?)?)?|Cap(?:[íi]tulo)?|Kap(?:itel)?)\.?[-_. ]*\d|#|\d))[-_. ]*(?<extras>EXTRAS|SUBPACK)?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ComicVolOnlyRegex();

        // Japanese Manga - [SubGroup][第XX話] Title
        [GeneratedRegex(@"^\[(?<subgroup>[^\]]+)\]\[第(?<absolutechapter>\d{1,4})話\][-_. ]?(?<title>.+?)(?:$|\.)")]
        public static partial Regex JapaneseMangaSubGroupChapterPrefixRegex();

        // Japanese Manga - [第XX話]Title
        [GeneratedRegex(@"^\[第(?<absolutechapter>\d{1,4})話\](?<title>.+?)(?:$|\.)")]
        public static partial Regex JapaneseMangaChapterPrefixRegex();

        // Japanese Manga - 【第XX話】Title
        [GeneratedRegex(@"^【第(?<absolutechapter>\d{1,4})話】(?<title>.+?)(?:$|\.)")]
        public static partial Regex JapaneseMangaChapterBracketRegex();

        // Japanese Manga - [XX話]Title without 第
        [GeneratedRegex(@"^\[(?<absolutechapter>\d{1,4})話\](?<title>.+?)(?:$|\.)")]
        public static partial Regex JapaneseMangaChapterSimpleRegex();

        // Japanese Manga - Title 第XX-YY巻 volume range
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. ]+[(\[]?|(?<=\p{L})(?<!第)(?<!(?<!\p{L})제))(?:raw[-_. ]+)?(?:(?:第|(?<=[-_. (\[])제)[ ]?)?(?<!시즌[ ]?)(?<volume>\d{1,3})(?:[ ]?[巻권卷册]|(?<![\p{L}-[第제]]\d{1,4}))[ ]?[-‐~～—–][ ]?(?:(?:第|제)[ ]?)?(?<volume>\d{1,3})[ ]?[巻권卷册]")]
        public static partial Regex JapaneseMangaVolumeRangeRegex();

        [GeneratedRegex(@"^(?<title>.+?)[-_. \u3000]+(?:raw[-_. ]+)?第(?<volumeitem>\d{1,3}(?:巻?[ ]?(?<volumerange>[-‐~～])[ ]?第?\d{1,3})?)(?:(?<list>[、,])(?<volumeitem>\d{1,3}(?:[-‐~～]\d{1,3})?))*巻(?:(?:(?:[-_. \u3000]*[(\[（【][^)\]）】]*[)\]）】])*[-_. \u3000]*[＋+][-_. \u3000]*|(?(list)|(?(volumerange)|(?!)))(?:[-_. \u3000]*[(\[（【][^)\]）】]*[)\]）】])*(?:[-_. \u3000]+|[-_. \u3000]*[(\[（【]))(?:(?:第|제)[ ]?)?(?<packchapteritem>\d{1,4}(?:[話话화]?[ ]?[-‐~～][ ]?(?:(?:第|제)[ ]?)?\d{1,4})?)[話话화][)\]）】]?|(?![-_. \u3000]*第?\d{1,4}(?:[-‐~～]\d{1,4})?[話话화]))")]
        public static partial Regex JapaneseMangaVolumeSetRegex();

        [GeneratedRegex(@"^(?<title>.+?)[-_. \u3000]+(?:第|제[ ]?|(?<=[ \u3000])(?=0\d{1,2}[、,]|\d{1,3}[、,](?!\d{3}(?!\d))))(?<volumeitem>\d{1,3})(?:(?<list>[、,])(?<volumeitem>\d{1,3}))+[ ]?[巻卷권](?:(?:[-_. \u3000]*[(\[（【][^)\]）】]*[)\]）】])*(?:[-_. \u3000]*[＋+][-_. \u3000]*|[-_. \u3000]+|[-_. \u3000]*[(\[（【])(?:(?:第|제)[ ]?)?(?<packchapteritem>\d{1,4}(?:[話话화]?[ ]?[-‐~～][ ]?(?:(?:第|제)[ ]?)?\d{1,4})?)[話话화][)\]）】]?)?(?!(?:[^(\[（【\d]|[(\[（【][^)\]）】]*[)\]）】])*\d)")]
        public static partial Regex CjkVolumeListRegex();

        // Japanese Manga - Title 第XX巻 single volume
        [GeneratedRegex(@"^(?<title>.+?)[-_. \u3000]*(?:raw[-_. ]+)?第(?<volume>\d{1,3})巻")]
        public static partial Regex JapaneseMangaSingleVolumeRegex();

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
        public static partial Regex NativeVolumePostfixRegex();

        // Native CJK prefix volume-only: 卷XX, 册XX (without 第)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+[卷册](?<volume>\d{1,3})(?:[-_. ]|$)")]
        public static partial Regex NativeVolumePrefixRegex();

        // Japanese Manga - Title vol XX-YY
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+v(?:ol)?[-_. ]?(?<volume>\d{1,3})[-~](?<volume>\d{1,3})(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex JapaneseMangaVolRangeRegex();

        // Japanese Manga - [SubGroup][Title][第XX-YY話] chapter range
        [GeneratedRegex(@"^\[(?<subgroup>[^\]]+)\]\[(?<title>[^\]]+)\]\[第(?<absolutechapter>\d{1,4})[-~](?<absolutechapter>\d{1,4})話\]")]
        public static partial Regex JapaneseMangaSubGroupChapterRangeRegex();

        // Japanese Manga - [SubGroup][Title][第XX話] single chapter
        [GeneratedRegex(@"^\[(?<subgroup>[^\]]+)\]\[(?<title>[^\]]+)\]\[第(?<absolutechapter>\d{1,4})話\]")]
        public static partial Regex JapaneseMangaSubGroupSingleChapterRegex();

        // CJK - Title XX-YY[話화话] chapter range, unit optional after the first number
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. \u3000]+|(?<=\p{L})(?<!第)(?<!(?<!\p{L})제))(?<!\d\.|시즌[ ]?)(?<absolutechapter>\d{1,4})(?:[話话화]|(?<![\p{L}-[第제]]\d{1,4}))[ ]?[-~～—–][ ]?(?:(?:第|제)[ ]?)?(?<absolutechapter>\d{1,4})[話话화](?=$|[-_. \u3000(\[])(?:.*?(?<hash>[(\[][0-9A-Fa-f]{8}[)\]]))?")]
        private static partial Regex NativeChapterRangeRegex();

        // CJK - Title XX~YY unitless tilde range
        [GeneratedRegex(@"^(?<title>.+?)[-_. \u3000]+(?<absolutechapter>\d{1,3})[ ]?[~～](?<absolutechapter>\d{1,3})(?=$|[-_. \u3000(\[])(?:.*?(?<hash>[(\[][0-9A-Fa-f]{8}[)\]]))?")]
        private static partial Regex TildeAbsoluteRangeRegex();

        // Japanese Manga - Title 第XX話 chapter suffix
        [GeneratedRegex(@"^(?<title>.+?)(?<![-_. \u3000第제]\d+[ ]?[-~～—–][-_. \u3000]*|\d[話话화][-_. \u3000~～—–]*)(?!(?<=[-_. \u3000第제]\d+)[ ]?[-~～—–])(?:[-_. \u3000]*第|[-_. \u3000]+제)[ ]?(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?)(?:[話话화]?[ ]?[-~～—–][ ]?(?:第|제)?[ ]?(?<absolutechapter>\d{1,4}))?(?:[話话화]|回(?=$|[-_. \u3000(\[]))(?![ ]?[-~～—–][ ]?(?:第|제)?[ ]?\d{1,4}(?:\.\d{1,2})?(?:[話话화]|(?=$|[-_. \u3000(\[])))")]
        public static partial Regex JapaneseMangaChapterSuffixRegex();

        [GeneratedRegex(@"^(?:(?<title>.+?)[-_. \u3000]*)?[卷册](?<volume>\d{1,3})[-_. \u3000]*第(?<chapter>\d{1,4})[話话]")]
        public static partial Regex ChinesePrefixVolumeChapterRegex();

        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. \u3000]+|(?<=\p{L})(?<!第)(?<!(?<!\p{L})제))(?:(?<!\d[-.]|\d[話话화][ ]?[-~～—–][ ]?(?:(?:第|제)[ ]?)?)(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?)[화話话]|(?:บทที่|ตอนที่)[-_. \u3000]+(?<absolutechapter>\d{1,4}(?:\.\d{1,2})?))(?=$|[-_. \u3000(\[])(?:.*?(?<hash>[(\[][0-9A-Fa-f]{8}[)\]]))?")]
        public static partial Regex NativeChapterOnlyRegex();

        // Japanese Manga - Title + Chapter XX-YY
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+\+[-_. ]+第(?<absolutechapter>\d{1,4})[-~](?<absolutechapter>\d{1,4})話")]
        public static partial Regex JapaneseMangaPlusChapterRangeRegex();

        // CJK - Title [第]XX[巻권卷册] [第]YY-ZZ[話화话] (Volume + Chapter Range) - Japanese/Korean/Chinese consolidated
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. ]+|(?<=\p{L})(?<!第)(?<!(?<!\p{L})제))(?:(?:第|(?<=[-_. (\[])제)[ ]?)?(?<volume>\d{1,3})[ ]?[巻권卷册][-_. ]+(?:(?:第|제)[ ]?)?(?<chapter>\d{1,4})[話화话]?[ ]?[-~～—–][ ]?(?:(?:第|제)[ ]?)?(?<chapter>\d{1,4})[話화话]")]
        public static partial Regex NativeVolumeChapterRangeRegex();

        // CJK - Title [第]XX[巻권卷册] [第]YY[話화话] (Volume + Single Chapter) - Japanese/Korean/Chinese consolidated
        [GeneratedRegex(@"^(?<title>.+?)(?:[-_. ]+|(?<=\p{L})(?<!第)(?<!(?<!\p{L})제))(?:(?:第|(?<=[-_. (\[])제)[ ]?)?(?<volume>\d{1,3})[ ]?[巻권卷册][-_. ]+(?:(?:第|제)[ ]?)?(?<chapter>\d{1,4})[話화话]")]
        public static partial Regex NativeVolumeChapterRegex();

        // Thai - Title เล่ม XX บทที่/ตอนที่ YY (Volume XX Chapter YY)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+เล่ม(?:ที่)?[-_. ]?(?<volume>\d{1,3})[-_. ]+(?:บทที่|ตอนที่)[-_. ]?(?<chapter>\d{1,4})")]
        public static partial Regex ThaiVolumeChapterRegex();

        // Russian - Title Том XX Глава YY (Volume XX Chapter YY)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+Том[а]?[-_. ]?(?<volume>\d{1,3})[-_. ]+Глав[аы][-_. ]?(?<chapter>\d{1,4})")]
        public static partial Regex RussianVolumeChapterRegex();

        // Russian - Title Глава XX (Chapter XX only)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+Глав[аы][-_. ]?(?<absolutechapter>\d{1,4})")]
        public static partial Regex RussianChapterOnlyRegex();

        // Multi-chapter with chapters in square brackets [V01C11C12]
        [GeneratedRegex(@"(?:.*(?:^))(?<title>.*?)[-._ ]+\[V(?<volume>(?<!\d+)\d{2}(?!\d+))(?:[C-]{1,2}(?<chapter>(?<!\d+)\d{2}(?!\d+)))+\]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiChapterSquareBracketsRegex();

        // Multi-chapter with chapters in brackets (V01C11C12, v05.Ch.006-008)
        [GeneratedRegex(@"(?:.*(?:^))(?<title>.*?)[-._ ]+\((?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,4}(?!\d+))(?:(?:-|C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,4}(?!\d+)))*(?:[._ ]+of[._ ]+[\dx]+)?\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiChapterParenthesesRegex();

        // Multi-chapter release with no space between title and volume (V01C11C12)
        [GeneratedRegex(@"(?:.*(?:^))(?<title>.*?)(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{2}(?!\d+))(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{2}(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiChapterNoSpaceRegex();

        // Multi-chapter with single chapter numbers (V6.C1-C2, V6.C1C2, V6C1C2, Ch.3 and 4, etc)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ](?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:[-_. ]?(?:C(?:h(?:ap(?:ter)?)?)?|x|and)?[-_. ]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiChapterSingleDigitRegex();

        // Single or multi chapter releases with multiple titles in brackets
        [GeneratedRegex(@"^(?<title>.*?)[ ._]\((?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)?(?:C(?:h(?:ap(?:ter)?)?)?)?[ ._]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+))(?:-(?<chapter>(?<!\d+)\d{1,2}(?!\d+)))?\)(?:[ ._]\/[ ._])(?<title>.*?)[ ._]\(", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiTitleInBracketsRegex();

        // Multi-chapter with chapters in brackets (V1C11-12, v5.Ch.06-08)
        [GeneratedRegex(@"(?:.*(?:^))(?<title>.*?)[-._ ]+\((?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1}(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,4}(?!\d+))(?:(?:-|C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,4}(?!\d+)))*(?:[._ ]+of[._ ]+[\dx]+)?\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MultiChapterParenthesesSingleDigitVolumeRegex();

        // Single chapter volume or chapter V1C1 or V1-C1 or V1.Ch1 or Vol1C1
        [GeneratedRegex(@"(?:.*(?:""|^))(?<title>.*?)(?:\W?|_)V(?:ol(?:ume)?)?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:\W|_)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)?[ ._]?(?<chapter>(?<!\d+)\d{1,2}(?!\d+))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SingleChapterVChRegex();

        // Compact volume+chapter without separators: Vol.3Chap.3, V3C3, v03Ch03, volume03chap03
        [GeneratedRegex(@"^(?<title>.*?)(?:V(?:ol(?:ume)?)?\.?\s?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:C(?:h(?:ap(?:ter)?)?)?\.?\s?)(?<chapter>(?<!\d+)\d{1,2}(?!\d+))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex CompactVolumeChapterRegex();

        // Volume+chapter at start without title: v06.Ch.002, v02.Ch.004-005
        [GeneratedRegex(@"^(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{1,2}(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,4}(?:\.\d{1,2})?(?!\d+))(?:-(?<chapter>\d{1,4}))*", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex VolumeChapterNoTitleRegex();

        // 3 digit volume V010C05
        [GeneratedRegex(@"(?:.*(?:""|^))(?<title>.*?)(?:\W?|_)(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>(?<!\d+)\d{3}(?!\d+))(?:\W|_)?(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{1,2}(?!\d+))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ThreeDigitVolumeV010C05Regex();

        // 5 digit chapter number with a title (absolute chapter)
        [GeneratedRegex(@"^(?:(?<title>.+?)(?:_|-|\s|\.)+)(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,3}(?!\d+)))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}(?<absolutechapter>(?<!\d+)\d{5}(?!\d+)))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex FiveDigitChapterRegex();

        // 5 digit multi-chapter with a title
        [GeneratedRegex(@"^(?:(?<title>.+?)(?:_|-|\s|\.)+)(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,2}(?!\d+)))(?:(?:[-_. ]{1,3}C(?:h(?:ap(?:ter)?)?)?){1,2}(?<chapter>(?<!\d+)\d{5}(?!\d+)))+", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex FiveDigitMultiChapterRegex();

        // Separated volume and chapter numbers V01 - C01
        [GeneratedRegex(@"^(?<title>.+?)(?:_|-|\s|\.)+(?:V(?:ol(?:ume)?)?[-_. ]?)(?<volume>\d{2}(?!\d+))(\W-\W)(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>(?<!\d+)\d{2}(?!\d+))(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SeparatedVolumeChapterRegex();

        // Slash-separated volume format: Title (Year/V01/Quality)
        [GeneratedRegex(@"^(?<title>.+?)\s*\((?:\d{4})/V(?:ol(?:ume)?)?(?<volume>\d{1,2})(?:/[^)]+)?\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SlashSeparatedVolumeRegex();

        // Volume and chapter numbers in square brackets [02x01], [v02.Ch.001], [v02.Ch.001-002]
        [GeneratedRegex(@"^(?<title>.+?)?(?:[-_ ]+)\[(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,2}(?!\d+))[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?|x)(?<chapter>\d{1,3})(?:(?:-|x|C(?:h(?:ap(?:ter)?)?)?[-_. ]?)(?<chapter>\d{1,3}))*\]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex VolumeChapterSquareBracketsRegex();

        // Anime - Title with volume number - Absolute Chapter Number (Title V01 - CH14)
        [GeneratedRegex(@"^(?<title>.+?(?:V(?:ol)?)\d{1,2})[-_. ]{3,}(?:C(?:H|h(?:ap(?:ter)?)?)?)?(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+|[-]))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleVolumeAbsoluteEPRegex();

        // Anime - French titles with single chapter numbers
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+?(?:Chapter[-_. ]+?)(?<absolutechapter>\d{1}(\.\d{1,2})?(?!\d+))(?![-_. ]*[-–—~][-_. ]*(?:Chapter[-_. ]*)?\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeFrenchTitleSingleChapterRegex();

        // Anime - Absolute chapter number in square brackets
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)(?<title>.+?)[-_. ]+?\[(?<absolutechapter>\d{2,3}(\.\d{1,2})?(?!\d+))\]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeAbsoluteSquareBracketsRegex();

        // Japanese variety shows with leading date
        [GeneratedRegex(@"^(?<releaseyear>\d{2})(?<releasemonth>[0-1][0-9])(?<releaseday>[0-3][0-9])(?![-_. ]+[0-3][0-9])[-_. ](?<title>.+?)[-_. ](?:Volume[-_. ]?)(?<volume>\d{1,2})[-_. ](?:C(?:h(?:ap(?:ter)?)?)?|#)(?<chapter>\d{1,4})", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex JapaneseVarietyShowRegex();

        // Japanese variety shows with leading date, no volume (absolute chapter)
        [GeneratedRegex(@"^(?<releaseyear>\d{2})(?<releasemonth>[0-1][0-9])(?<releaseday>[0-3][0-9])(?![-_. ]+[0-3][0-9])[-_. ](?<title>.+?)[-_. ](?:C(?:h(?:ap(?:ter)?)?)?|#)(?<absolutechapter>\d{1,4})", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex JapaneseVarietyShowAbsoluteRegex();

        // Volume only releases followed by year
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+?(?:V(?:ol(?:ume)?)?|T(?:om[eo])?|Band|Bd\.?|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]?(?<volume>\d{1,3}(?=[-_. ]\d{4}[-_. ]+))(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex VolumeOnlyFollowedByYearRegex();

        // Volume only releases (negative lookahead excludes chapter markers like Ch.XXX
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+?(?:V(?:ol(?:ume)?)?|T(?:om[eo])?|Band|Bd\.?|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]?(?<volume>\d{1,3})(?![-_. ]+\d{3,})(?![-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?|Cap(?:[íi]tulo)?|Kap(?:itel)?)\.?[-_. ]?\d)(?:[-_. ]|$)+(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex VolumeOnlyRegex();

        // 4 digit year-based releases (V2016, etc) - treats as year metadata, not actual volume
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+?(?:V(?:ol(?:ume)?)?|T(?:ome)?|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]?(?<releaseyear>\d{4}(?![-_. ]?\d+))(\W+|_|$)(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex FourDigitVolumeOnlyRegex();

        // Spanish tracker releases
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_. ]+?Temporada.+?|\[.+?\])\[Cap)(?:[-_. ]+(?<volume>(?<!\d+)\d{1,2})(?<chapter>(?<!c|x)(?:[1-9][0-9]|[0][1-9])))+(?:\])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SpanishTrackerRegex();

        // Supports 103/113 naming
        [GeneratedRegex(@"^(?<title>.+?)?(?<!(?<![a-z0-9])c(?:h(?:ap(?:ter)?)?)?)(?:(?:[_.-](?<![()\[!]))+(?<volume>(?<!\d+)[1-9])(?<chapter>[1-9][0-9]|[0][1-9])(?![a-z]|\d+))+(?:[_.]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex Naming103113Regex();

        // 4 digit chapter number - Chapters without a title (absolute chapter, volume optional)
        [GeneratedRegex(@"^(?:V?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}(?<absolutechapter>\d{4}(?!\d+|i|p)))+)(\W+|_|$)(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex FourDigitChapterNoTitleRegex();

        // 4 digit chapter number - Chapters with a title (absolute chapter, volume optional)
        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]|\d{1,2}-))+V?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x|\W[cx]|_){1,2}(?<absolutechapter>\d{4}(?!\d+|i|p)))+)\W?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex FourDigitChapterWithTitleRegex();

        // Chapters with releasedate (2018.04.28)
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<releaseyear>\d{4})[-_. ]+(?<releasemonth>[0-1][0-9])[-_. ]+(?<releaseday>[0-3][0-9])(?![-_. ]+[0-3][0-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersReleaseDateRegex();

        // Cover year directly after a western issue number (X-23 003 (2011))
        [GeneratedRegex(@"^[ ._]*\((?<year>(?:19|20)\d{2})\)", RegexOptions.Compiled)]
        private static partial Regex CoverYearRegex();

        // Japanese magazine issues (2017年9月号, 2018年36・37合併号, 2026年35号（2026年7月29日発売号）)
        [GeneratedRegex(@"^(?:\[[^\]]+\][ ]*)?(?:デジタル版)?(?<title>(?:(?!(?:19|20)\d{2}[-.]\d).)+?)[-_. ]*(?<issueyear>[1１][9９]\d{2}|[2２][0０]\d{2})年[ ]*(?:(?:No\.?|#)[ ]*(?<issueofyear>\d{1,2})(?!\d)|(?<issueofyear>\d{1,2})(?:[-・](?<issueofyear>\d{1,2}))?(?:月号?|合併号|号)(?!号?増刊))(?:[ ]*[(（\[](?<issuedateyear>[1１][9９]\d{2}|[2２][0０]\d{2})年(?<issuedatemonth>\d{1,2})月(?<issuedateday>\d{1,2})日発売号?[)）\]])?", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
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
        [GeneratedRegex(@"^" + MagazineTitle + @"[-_. –—]+\(?(?<issuemonth>" + MagazineMonth + @")(?:(?:[ ]?[-/][ ]?|[ ])" + MagazineMonth + @")?(?:[ ](?<issueday>\d{1,2}),?)?[ ]+(?<issueyear>(?:19|20)\d{2})(?:[ ]?-[ ]?" + MagazineMonth + @"[ ]+(?:19|20)\d{2})?(?!\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MagazineCoverDateRegex();

        // Seasonal magazine issues (Spring 2024, Fall/Winter 2024, Winter 2024/2025)
        [GeneratedRegex(@"^" + MagazineTitle + @"[-_. –—]+(?<issueseason>" + MagazineSeason + @")(?:/(?<issueseason>" + MagazineSeason + @"))?[ ]+(?<issueyear>(?:19|20)\d{2})(?:/(?<issueyear>(?:19|20)\d{2}))?(?=$|[-_. \[(])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MagazineSeasonRegex();

        // Magazine issue of the year (Young Gangan 2014-17, Uncut Magazine - 2013.02)
        [GeneratedRegex(@"^(?<title>(?:(?!(?:19|20)\d{2}年|#\d).)+?)[ ]+(?:-[ ]+)?(?<issueyear>(?:19|20)\d{2})[-.](?<issueofyear>\d{1,2})(?![-.]?\d)(?=$|[ _\[(])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        private static partial Regex MagazineIssueOfYearRegex();

        // Chapters with year and full month name (2024 June, 2024 Mai, 2024 5月, 2024 5월)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?<issueyear>19[4-9]\d|20\d\d)[-_. ]+(?<issuemonth>(?:\d{1,2}[月월M]|[A-Za-zА-Яа-яёЁ\u00C0-\u017F]+))(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersReleaseMonthNameRegex();

        // Chapters with year and week number (2024 W32, 2024 week 32, 2024 Woche 10, 2024 32周, 2024 32#)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?<issueyear>19[4-9]\d|20\d\d)[-_. ]+(?<issueweek>(?:W|week|Woche|semaine|неделя|semana)[-_. ]*\d{1,2}|\d{1,2}[-_. ]*(?:#|周|주|неделя))(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersReleaseWeekNumberRegex();

        // Turkish tracker releases
        [GeneratedRegex(@"^(?<title>.+?)[_. ](?<absolutechapter>\d{1,4})(?:[_. ]+)(?:BLM|B[oö]l[uü]m)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex TurkishTrackerRegex();

        // Chapters with releasedate (04.28.2018)
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<ambiguousreleasemonth>[0-1][0-9])[-_. ]+(?<ambiguousreleaseday>[0-3][0-9])[-_. ]+(?<releaseyear>\d{4})(?!\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersReleaseDateMDYRegex();

        // Chapters with releasedate (28.04.2018)
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<ambiguousreleaseday>[0-3][0-9])[-_. ]+(?<ambiguousreleasemonth>[0-1][0-9])[-_. ]+(?<releaseyear>\d{4})(?!\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersReleaseDateDMYRegex();

        // Chapters with releasedate (20180428)
        [GeneratedRegex(@"^(?<title>.+?)?\W*(?<!\d+)(?<releaseyear>\d{4})(?<releasemonth>[0-1][0-9])(?<releaseday>[0-3][0-9])(?!\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersReleaseDateCompactRegex();

        // Anime - Title Absolute Chapter Number (C195 or C1206)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:(?:_|-|\s|\.)+(?:C(?:h(?:ap(?:ter)?)?)?\.?)(?<absolutechapter>(\d{3}|\d{4})(\.\d{1,2})?))+[-_. ].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleAbsoluteC195Regex();

        // Daily chapters that use short month format
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+(?<releaseday>[1-2]\d|3[01]|[1-9])(?:th|st|rd)[-_. ](?<shortreleasemonth>jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)[-_. ](?<releaseyear>19[4-9]\d|20\d\d)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex DailyChaptersShortMonthRegex();

        // Dutch/Flemish release titles
        [GeneratedRegex(@"^(?<title>.+?)[-_. ](?:V(?:ol)?\.(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:[-_ ]?afl\.)(?<chapter>\d{1,3}(?!\d+))(?:(?:[-]|[-_ ]en[-_ ])(?<chapter>\d{1,3}(?!\d+)))*))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex DutchFlemishRegex();

        // Chapters with single digit chapter number (V01C1, V01C5C6, etc)
        [GeneratedRegex(@"^(?<title>.*?)(?:(?:[-_\W](?<![()\[!]))+V?(?<volume>(?<!\d+)\d{1,2}(?!\d+))(?:(?:\-|C(?:h(?:ap(?:ter)?)?)?|x){1,2}(?<chapter>\d{1}))+)+(\W+|_|$)(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersSingleDigitRegex();

        // iTunes Volume 1\05 Title
        [GeneratedRegex(@"^(?:Volume(?:_|-|\s|\.)(?<volume>(?<!\d+)\d{1,2}(?!\d+)))(?:_|-|\s|\.)(?<chapter>(?<!\d+)\d{1,2}(?!\d+))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ITunesVolumeRegex();

        // iTunes 1-05 Title
        [GeneratedRegex(@"^(?:(?<volume>(?<!\d+)(?:\d{1,2})(?!\d+))(?:-(?<chapter>\d{2,3}(?!\d+))))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ITunesDashRegex();

        // Mini-Series, chapters labelled as Part01, Part 01, Part.1
        [GeneratedRegex(@"^(?<title>.+?)(?:\W+(?:(?:(?<!\()Part\W?|(?<!\d+\W+)c(?!h)(?!\d{1,2}c))(?<chapter>\d{1,2}(?!\d+|\)|-\d)))+)", RegexOptions.Compiled)]
        public static partial Regex MiniSeriesPartNumberRegex();

        // Mini-Series, chapters labelled as Part One/Two/Three/...Nine
        [GeneratedRegex(@"^(?<title>.+?)(?:\W+(?:Part[-._ ](?<chapter>One|Two|Three|Four|Five|Six|Seven|Eight|Nine)(?>[-._ ])))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex MiniSeriesPartWordRegex();

        // Anime Range - Title Absolute Chapter Number (ch01-12)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:_|\s|\.)+(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?))(?<absolutechapter>\d{2,3}(\.\d{1,2})?)-(?<absolutechapter>(?<!\d+)\d{1,2}(\.\d{1,2})?(?!\d+|-)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeRangeEpRegex();

        // Anime - Title Absolute Chapter Number (c66)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:(?:_|-|\s|\.)+(?:(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]?))(?<absolutechapter>\d{2,4}(\.\d{1,2})?)(?:[-~](?<absolutechapter>\d{2,4}(\.\d{1,2})?))?)+[-_. ].*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleAbsoluteE66Regex();

        // Anime - Title Chapter Absolute Chapter Number
        [GeneratedRegex(@"^(?<title>.+?)[-_. ](?:Chapter)(?:[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+)))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleChapterAbsoluteRegex();

        // Anime Range - Title Absolute Chapter Number (1-10)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[_. ]+(?<absolutechapter>(?<!\d+)\d{1,2}(\.\d{1,2})?(?!\d+))-(?<absolutechapter>(?<!\d+)\d{1,2}(\.\d{1,2})?(?!\d+|-)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeRange1to10Regex();

        // Anime - Title Chapter Absolute Chapter Number (International)
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+(?:Chapter|章|장|话|章節|Chapitre|Kapitel|Cap[íi]tulo|บทที่|ตอนที่|Глав[аы])(?:[-_. ]+(?<absolutechapter>(?<!\d+)\d{2,4}(\.\d{1,2})?(?!\d+|[ip])))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleChapitreAbsoluteRegex();

        // Anime - Title [Absolute Chapter Number] from AniLibriaTV
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:[-_. ]\[)(?:(?:-?)(?<absolutechapter>(?<!\d+)\d{2,3}(\.\d{1,2})?(?!\d+|[ip])))+(?:\][-_. ]).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeAniLibriaTVRegex();

        // Simple volume releases - Temporada volume
        [GeneratedRegex(@"^(?<title>.+?)[_. ]-[_. ](?:Temporada)[-_. ]?(?<volume>\d{1,2}(?![_. ]?\d+))(?:[_. ]|$)+(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SimpleVolumeTemporadaRegex();

        // Anime - Title Absolute Chapter Number
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)[-_. ]+(?<absolutechapter>(?<!\d+)(?<!\p{L}-)\d{2,4}(\.\d{1,2})?(?!\d+|[ip]))(?:[-_. ]+(?<absolutechapter>(?<!\d+)(?<!\p{L}-)\d{2,4}(\.\d{1,2})?(?!\d+|[ip])(?!(?<=[ ]-[ ]\d+(?:\.\d{1,2})?)[ ]+(?!(?:END|Complete|Batch)\b)\p{L})))*.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleAbsoluteChapterRegex();

        // Anime - Title {Absolute Chapter Number}
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ]?)?(?<title>.+?)(?:(?:[-_\W](?<![()\[!']))+(?<absolutechapter>(?<!\d+)(?<!\p{L}-)\d{2,3}(\.\d{1,2})?(?!\d+|[ip])))+.*?(?<hash>[(\[][0-9A-F]{8}[)\]])?$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeTitleAbsoluteBracesRegex();

        // Extant multi-chapter naming (extant.10708.hdtv-lol.mp4)
        [GeneratedRegex(@"^(?<title>.+?)[-_. ](?<volume>[0]?\d?)(?:(?<chapter>\d{2}){2}(?!\d+))[-_. ]", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ExtantMultiChapterRegex();

        // A complete explicit Volume tag takes precedence over otherwise ambiguous absolute numbers.
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ])?(?<title>.+?)[-_. ]+?[\[(]Volume[-_. ]?(?<volume>\d{1,3})[)\]][-_. ]*(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ExplicitBracketedVolumeRegex();

        // Volume only releases for poorly named anime/manga
        [GeneratedRegex(@"^(?:\[(?<subgroup>.+?)\][-_. ])?(?<title>.+?)[-_. ]+?[\[(](?:(?:V(?:ol(?:ume)?)?|T(?:om[eo])?|Band|Bd|Sezon)\.?|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]?(?<volume>\d{1,3}(?![-_. ]?\d+))(?:[-~][ ]?(?:V(?:ol(?:ume)?)?\.?[ ]?)?(?<volume>\d{1,3}(?!\d+)))?(?:[-_. )\]]|$)+(?<extras>EXTRAS|SUBPACK)?(?!\\)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex VolumeOnlyPoorlyNamedAnimeRegex();

        // Chapters without a title, Single chapter numbers (V1C1, 1x1)
        [GeneratedRegex(@"^(?:(?:V(?:ol(?:ume)?)?[-_. ]?)?(?<volume>(?<!\d+)\d{1,3}(?!\d+))(?:(?:[-_ ]?(?:C(?:h(?:ap(?:ter)?)?)?|x))(?<chapter>\d{1}(?!\d+))))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersNoTitleSingleDigitRegex();

        // Anime OVA special
        [GeneratedRegex(@"^\[(?<subgroup>.+?)\][-_. ]?(?<title>.+?)(?:[-_. ]+(?<special>special|ova|ovd|ncop|nced)).*?(?<hash>[(\[][0-9A-F]{8}[)\]])?(?:$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex AnimeOVASpecialRegex();

        [GeneratedRegex(@"^(?<title>.+?)(?:(?:[-_\W](?<![()\[!]))+S?(?<volume>(?<!\d+)(?:\d{3})(?!\d+))(?:[ex]|\W[ex]){1,2}(?<chapter>\d{2,3}(?!\d+))(?:(?:\-|[ex]|\W[ex]|_){1,2}(?<chapter>\d{2,3}(?!\d+)))*)(?:[-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex ChaptersTitleThreeDigitVolumeRegex();

        // ==================== SpecialChapterTitleRegex ====================

        [GeneratedRegex(@"(?:C(?:h(?:apter)?)?|C)\.?\s*\d+(?:\.\d+)?[\s.\-]+(?<chaptertitle>.+?)(?:[\s.\-](?:(?:Scan|Retail|Hybrid|Digital|WebRip|Master|CAM|SD|LQ|MQ|HD|HQ|FHD|UHD|Vector)(?:[\s.\-]?)){1,2}(?=[\s.\-\(\[\{]|$)|\s*[\(\[\{]|\-[A-Z][A-Za-z0-9]+$|\.\w{2,4}$|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SpecialChapterTitleCXXRegex();

        [GeneratedRegex(@"(?:V(?:ol(?:ume)?)?|T(?:ome)?)\.?\s*\d+[\s.\-]+(?:C(?:h(?:apter)?)?|C)\.?\s*\d+(?:\.\d+)?[\s.\-]+(?<chaptertitle>.+?)(?:[\s.\-](?:Scan|Retail|Hybrid|Digital|WebRip|Master)(?:[\s.\-]?(?:CAM|SD|LQ|MQ|HD|HQ|FHD|UHD|Vector))?|\s*[\(\[\{]|\-[A-Z][A-Za-z0-9]+$|\.\w{2,4}$|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SpecialChapterTitleSpecialRegex();

        [GeneratedRegex(@"(?:V(?:ol(?:ume)?)?|T(?:ome)?)\.?\s*\d+[\s.\-]+(?:Special|Extra|Bonus|Omake)[\s.\-]+(?<chaptertitle>.+?)(?:[\s.\-](?:Scan|Retail|Hybrid|Digital|WebRip|Master)(?:[\s.\-]?(?:CAM|SD|LQ|MQ|HD|HQ|FHD|UHD|Vector))?|\s*[\(\[\{]|\-[A-Z][A-Za-z0-9]+$|\.\w{2,4}$|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        public static partial Regex SpecialChapterTitleSpecialDesignatorRegex();

        // ==================== RejectHashedReleasesRegexes ====================

        [GeneratedRegex(@"^[0-9a-zA-Z]{32}")]
        public static partial Regex RejectHashedMd5Regex();

        [GeneratedRegex(@"^[a-z0-9]{24}$")]
        public static partial Regex RejectHashedLowerCase24Regex();

        [GeneratedRegex(@"^[A-Z]{11}\d{3}$")]
        public static partial Regex RejectHashedNZBGeekUpperRegex();

        [GeneratedRegex(@"^[a-z]{12}\d{3}$")]
        public static partial Regex RejectHashedNZBGeekLowerRegex();

        [GeneratedRegex(@"^Backup_\d{5,}S\d{2}-\d{2}$")]
        public static partial Regex RejectHashedBackupRegex();

        [GeneratedRegex(@"^123$")]
        public static partial Regex RejectHashed123Regex();

        [GeneratedRegex(@"^abc$", RegexOptions.IgnoreCase)]
        public static partial Regex RejectHashedAbcRegex();

        [GeneratedRegex(@"^abc[-_. ]xyz", RegexOptions.IgnoreCase)]
        public static partial Regex RejectHashedAbcXyzRegex();

        [GeneratedRegex(@"^b00bs$", RegexOptions.IgnoreCase)]
        public static partial Regex RejectHashedB00bsRegex();

        [GeneratedRegex(@"^\d{6}_\d{2}$")]
        public static partial Regex RejectHashed170424Regex();

        [GeneratedRegex(@"^[0-9a-zA-Z]{30}")]
        public static partial Regex RejectHashedMixed30Regex();

        [GeneratedRegex(@"^[0-9a-zA-Z]{26}")]
        public static partial Regex RejectHashedMixed26Regex();

        [GeneratedRegex(@"^[0-9a-zA-Z]{39}")]
        public static partial Regex RejectHashedMixed39Regex();

        [GeneratedRegex(@"^[0-9a-zA-Z]{24}")]
        public static partial Regex RejectHashedMixed24Regex();

        // ==================== VolumeFolderRegexes ====================

        [GeneratedRegex(@"^(Volume[ ._-]*\d+|Specials)$")]
        public static partial Regex VolumeFolderPatternRegex();

        // ==================== Other Utility Regexes ====================

        // Reversed title detection - detects reversed source, quality, and chapter/volume markers
        // Sources reversed: nacS (Scan), liaiteR (Retail), dirbyH (Hybrid), latigiD (Digital), piRbeW (WebRip), retsaM (Master)
        // Quality reversed: DH (HD), DHF (FHD), DHU (UHD), QM (MQ), QH (HQ), QHU (UHQ), QL (LQ), DS (SD)
        // Chapter/Volume reversed: hC (Ch), retpahC (Chapter), loV (Vol)
        [GeneratedRegex(@"(?:^|[-._ ])(?:nacS|liaiteR|dirbyH|latigiD|piRbeW|retsaM|\d+[. ]hC|\d+[. ]loV|\d{2,3}C-?\d{1,2}V)(?:[-._ ]|$)")]
        public static partial Regex ReversedTitleRegex();

        // Percent in text
        [GeneratedRegex(@"(?<=\b\d+)%")]
        public static partial Regex PercentRegex();

        // Six digit release date
        [GeneratedRegex(@"(?<=[_.-])(?<releasedate>(?<!\d)(?<releaseyear>[1-9]\d{1})(?<releasemonth>[0-1][0-9])(?<releaseday>[0-3][0-9]))(?=[_.-])", RegexOptions.IgnoreCase)]
        public static partial Regex SixDigitReleaseDateRegex();

        // Clean quality brackets
        [GeneratedRegex(@"\[[a-z0-9 ._-]+\]$", RegexOptions.IgnoreCase)]
        public static partial Regex CleanQualityBracketsRegex();

        // Year in title
        [GeneratedRegex(@"^(?<title>.+?)[-_. ]+?[\(\[]?(?<year>\d{4})[\]\)]?", RegexOptions.IgnoreCase)]
        public static partial Regex YearInTitleRegex();

        // Title components
        [GeneratedRegex(@"^(?:(?<title>.+?)\s*\((?<title>.+?)\)|(?<title>.+?)\s*\|\s*(?<title>.+?)|(?<title>.+?)\s+AKA\s+(?<title>.+?)|(?<title>.+?)\s*/\s*(?<title>[^/]+))(?:\s*/\s*)?$", RegexOptions.IgnoreCase)]
        public static partial Regex TitleComponentsRegex();

        // Part in parentheses
        [GeneratedRegex(@"\(\d+\)$")]
        public static partial Regex PartRegex();

        // Punctuation
        [GeneratedRegex(@"[^\w\s]")]
        public static partial Regex PunctuationRegex();

        // Article words
        [GeneratedRegex(@"^(a|an|the)\s", RegexOptions.IgnoreCase)]
        public static partial Regex ArticleWordRegex();

        // Special chapter words
        [GeneratedRegex(@"\b(part|special|edition|christmas)\b\s?", RegexOptions.IgnoreCase)]
        public static partial Regex SpecialChapterWordRegex();

        // Duplicate spaces
        [GeneratedRegex(@"\s{2,}")]
        public static partial Regex DuplicateSpacesRegex();

        // Volume folder
        [GeneratedRegex(@"^(?:V(?:ol(?:ume)?)?|T(?:ome)?|Sezon|巻|권|卷|册|เล่ม(?:ที่)?|Том[а]?)[-_. ]*(?<volume>(?<!\d+)\d{1,4}(?!\d+))(?:[_. ]+(?!\d+)|$)", RegexOptions.IgnoreCase)]
        public static partial Regex VolumeFolderRegex();

        [GeneratedRegex(@"^V(?:ol(?:ume)?)?\.?[-_ ]*(?<volume>\d{1,3})[_. ]+C(?:h(?:ap(?:ter)?)?)?\.?[-_ ]*(?<chapter>\d{1,4})(?=$|[ _]+[-(\[])", RegexOptions.IgnoreCase)]
        public static partial Regex VolumeChapterFolderRegex();

        // Simple chapter number
        [GeneratedRegex(@"^(?:C(?:h(?:ap(?:ter)?)?)?|x)?(?<chapter>(?<!\d+)\d{1,3}(?!\d+))(?:(?:C(?:h(?:ap(?:ter)?)?)?|x|-)(?<chapter>(?<!\d+)\d{1,3}(?!\d+)))?(?:[_. ](?!\d+)(?<remaining>.+)|$)", RegexOptions.IgnoreCase)]
        public static partial Regex SimpleChapterNumberRegex();

        // Request info
        [GeneratedRegex(@"^(?:\[.+?\])+")]
        public static partial Regex RequestInfoRegex();

        // Multi language
        [GeneratedRegex(@"[-_. \[](?<multi>multi|multilang|multilanguage)[-_. \]]", RegexOptions.IgnoreCase)]
        public static partial Regex MultiRegex();

        // ==================== RegexReplace Patterns ====================

        // Normalize - removes articles, special characters
        [GeneratedRegex(@"((?:\b|_)(?<!^)([aà](?!$)|an|the|and|or|of)(?!$)(?:\b|_))|\W|_", RegexOptions.IgnoreCase)]
        public static partial Regex NormalizeRegex();

        [GeneratedRegex(@"[\(\[{]\s*(?:19|20)\d{2}\s*[-~]\s*(?:19|20)\d{2}\s*[\)\]}]")]
        private static partial Regex YearRangeRegex();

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
        public static partial Regex SimpleTitleRegex();

        [GeneratedRegex(@"^(?:\[[^\]]*\][-_. ]*)+")]
        private static partial Regex LeadingSubGroupRegex();
    }
}
