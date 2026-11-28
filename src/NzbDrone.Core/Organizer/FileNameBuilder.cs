using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Organizer
{
    public interface IBuildFileNames
    {
        string BuildFileName(List<Work> chapters, Series series, WorkFile workFile, string extension = "", NamingConfig namingConfig = null, List<CustomFormat> customFormats = null);
        string BuildFilePath(List<Work> chapters, Series series, WorkFile workFile, string extension, NamingConfig namingConfig = null, List<CustomFormat> customFormats = null);
        string BuildVolumePath(Series series, int volumeNumber);
        string GetSeriesFolder(Series series, NamingConfig namingConfig = null);
        string GetSeriesFolder(Series series, string title, NamingConfig namingConfig = null);
        string GetVolumeFolder(Series series, int volumeNumber, NamingConfig namingConfig = null);
        string GetVolumeFolder(Series series, int volumeNumber, string volumeTitle, NamingConfig namingConfig = null);
        bool RequiresChapterTitle(Series series, List<Work> chapters);
        bool RequiresAbsoluteChapterNumber();
    }

    public class FileNameBuilder : IBuildFileNames
    {
        private const int MaxSeriesFolderLength = 150;
        private const int MinSeriesTitleLength = 10;
        private const string FolderEllipsis = "…";

        private readonly INamingConfigService _namingConfigService;
        private readonly IQualityDefinitionService _qualityDefinitionService;
        private readonly IUpdateComicInfo _mediaInfoUpdater;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly ISeriesExternalLinkService _seriesExternalLinkService;
        private readonly IWorkService _workService;
        private readonly ISeriesRepository _seriesRepository;
        private readonly ICached<ChapterFormat[]> _chapterFormatCache;
        private readonly ICached<AbsoluteChapterFormat[]> _absoluteChapterFormatCache;
        private readonly ICached<bool> _requiresChapterTitleCache;
        private readonly ICached<bool> _requiresAbsoluteChapterNumberCache;
        private readonly ICached<bool> _patternHasChapterIdentifierCache;
        private readonly Logger _logger;

        private static readonly Regex TitleRegex = new Regex(@"(?<escaped>\{\{|\}\})|\{(?<prefix>[- ._\[(]*)(?<token>(?:[a-z0-9]+)(?:(?<separator>[- ._]+)(?:[a-z0-9]+))*)(?::(?<customFormat>[ ,a-z0-9+-]+(?<![- ])))?(?<suffix>[- ._)\]]*)\}",
                                                             RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static readonly Regex ChapterRegex = new Regex(@"(?<chapter>\{chapter(?:\:0+)?})",
                                                               RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex VolumeRegex = new Regex(@"(?<volume>\{volume(?:\:0+)?})",
                                                              RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex AbsoluteChapterRegex = new Regex(@"(?<absolute>\{absolute(?:\:0+)?})",
                                                               RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex VolumeChapterPatternRegex = new Regex(@"(?<separator>(?<=})[- ._]+?)?(?<volumeChapter>(?:V(?:ol(?:ume)?)?[-_. ]*)?{volume(?:\:0+)?}(?<chapterSeparator>[-_. ]*(?:C(?:h(?:ap(?:ter)?)?)?[-_. ]*|x|\W[cx]))(?<chapter>{chapter(?:\:0+)?}))(?<separator>[- ._]+?(?={))?",
                                                                            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex VolumePrefixRegex = new Regex(@"^(?:V(?:ol(?:ume)?)?[-_. ]*)?{volume(?:\:0+)?}[-_. ]*(?:\W?x(?={chapter))?",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex VolumeSeparatorRegex = new Regex(@"^\W?x$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex AbsoluteChapterPatternRegex = new Regex(@"(?<separator>(?<=})[- ._]+?)?(?<absolute>{absolute(?:\:0+)?})(?<separator>[- ._]+?(?={))?",
                                                                    RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex ReleaseDateRegex = new Regex(@"\{Release(\s|\W|_)Date\}", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex SeriesTitleRegex = new Regex(@"(?<token>\{(?:Series)(?<separator>[- ._])(Clean)?Title(The)?(Without)?(Year)?(?::(?<customFormat>[0-9-]+))?\})",
                                                                            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex FileNameCleanupRegex = new Regex(@"([- ._])(\1)+", RegexOptions.Compiled);
        private static readonly Regex TrimSeparatorsRegex = new Regex(@"[- ._]+$", RegexOptions.Compiled);

        private static readonly Regex DuplicateSpecialSeparatorRegex = new Regex(@"(?<=\S)(?:[ ._]*-){2,}[ ._]*$", RegexOptions.Compiled);

        private static readonly Regex SpecialMarkerRegex = new Regex(@"(?:^|(?<=[-\s(\[]))[(\[]?SP\d+(?:\.\d{1,2})?[)\]]?(?=$|[-_ (\[)\]]|\.(?![a-z]))", RegexOptions.Compiled);

        private static readonly Regex LeadingSpecialSeparatorRegex = new Regex(@"^[- ._]+(?=[(\[{]?SP\d)", RegexOptions.Compiled);

        private static readonly Regex ScenifyRemoveChars = new Regex(@"(?<=\s)(,|<|>|\/|\\|;|:|'|""|\||`|’|~|!|\?|@|$|%|^|\*|-|_|=){1}(?=\s)|('|`|’|:|\?|,)(?=(?:(?:s|m|t|ve|ll|d|re)\s)|\s|$)|(\(|\)|\[|\]|\{|\})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ScenifyReplaceChars = new Regex(@"[\/]", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // TODO: Support Written numbers (One, Two, etc) and Roman Numerals (I, II, III etc)
        private static readonly Regex MultiPartCleanupRegex = new Regex(@"(?:\:?\s?(?:\(\d+\)|(Part|Pt\.?)\s?\d+))$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly char[] ChapterTitleTrimCharacters = new[] { ' ', '.', '?' };

        private static readonly Regex TitlePrefixRegex = new Regex(@"^(The|An|A) (.*?)((?: *\([^)]+\))*)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex YearRegex = new Regex(@"\(\d{4}\)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex ReservedDeviceNamesRegex = new Regex(@"^(?:aux|com[1-9]|con|lpt[1-9]|nul|prn)\.", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // Schema revision requirements for comic info tokens (none currently require specific versions)
        private static readonly Dictionary<string, int> MinimumMediaInfoSchemaRevisions = new Dictionary<string, int>(FileNameBuilderTokenEqualityComparer.Instance)
        {
            // Add entries here if any ComicInfo tokens require minimum schema versions in the future
            // Example: { "{ComicInfo ColorProfile}", 2 }
        };

        // generated from https://www.loc.gov/standards/iso639-2/ISO-639-2_utf-8.txt
        public static readonly ImmutableDictionary<string, string> Iso639BTMap = new Dictionary<string, string>
        {
            { "alb", "sqi" },
            { "arm", "hye" },
            { "baq", "eus" },
            { "bur", "mya" },
            { "chi", "zho" },
            { "cze", "ces" },
            { "dut", "nld" },
            { "fre", "fra" },
            { "geo", "kat" },
            { "ger", "deu" },
            { "gre", "ell" },
            { "gsw", "deu" },
            { "ice", "isl" },
            { "mac", "mkd" },
            { "mao", "mri" },
            { "may", "msa" },
            { "per", "fas" },
            { "rum", "ron" },
            { "slo", "slk" },
            { "tib", "bod" },
            { "wel", "cym" }
        }.ToImmutableDictionary();

        public static readonly ImmutableArray<string> BadCharacters = ImmutableArray.Create("\\", "/", "<", ">", "?", "*", "|", "\"");
        public static readonly ImmutableArray<string> GoodCharacters = ImmutableArray.Create("+", "+", "", "", "!", "-", "", "");

        public FileNameBuilder(INamingConfigService namingConfigService,
                               IQualityDefinitionService qualityDefinitionService,
                               ICacheManager cacheManager,
                               IUpdateComicInfo mediaInfoUpdater,
                               ICustomFormatCalculationService formatCalculator,
                               ISeriesExternalLinkService seriesExternalLinkService,
                               IWorkService workService,
                               ISeriesRepository seriesRepository,
                               Logger logger)
        {
            _namingConfigService = namingConfigService;
            _qualityDefinitionService = qualityDefinitionService;
            _mediaInfoUpdater = mediaInfoUpdater;
            _formatCalculator = formatCalculator;
            _seriesExternalLinkService = seriesExternalLinkService;
            _workService = workService;
            _seriesRepository = seriesRepository;
            _chapterFormatCache = cacheManager.GetCache<ChapterFormat[]>(GetType(), "chapterFormat");
            _absoluteChapterFormatCache = cacheManager.GetCache<AbsoluteChapterFormat[]>(GetType(), "absoluteChapterFormat");
            _requiresChapterTitleCache = cacheManager.GetCache<bool>(GetType(), "requiresChapterTitle");
            _requiresAbsoluteChapterNumberCache = cacheManager.GetCache<bool>(GetType(), "requiresAbsoluteChapterNumber");
            _patternHasChapterIdentifierCache = cacheManager.GetCache<bool>(GetType(), "patternHasChapterIdentifier");
            _logger = logger;
        }

        private string BuildFileName(List<Work> chapters, Series series, WorkFile workFile, string extension, int maxPath, NamingConfig namingConfig = null, List<CustomFormat> customFormats = null)
        {
            if (namingConfig == null)
            {
                namingConfig = _namingConfigService.GetConfig();
            }

            if (!namingConfig.RenameChapters)
            {
                return GetOriginalTitle(workFile, true) + extension;
            }

            var fileWorks = chapters;
            chapters = ExpandVolumes(chapters, series);

            if (namingConfig.HierarchicalChapterFormat.IsNullOrWhiteSpace() && series.Ordering == Order.Hierarchical)
            {
                throw new NamingFormatException("Hierarchical chapter format cannot be empty");
            }

            if (namingConfig.ChronologicalChapterFormat.IsNullOrWhiteSpace() && series.Ordering == Order.Chronological)
            {
                throw new NamingFormatException("Chronological chapter format cannot be empty");
            }

            if (namingConfig.SequentialChapterFormat.IsNullOrWhiteSpace() && series.Ordering == Order.Sequential)
            {
                throw new NamingFormatException("Sequential chapter format cannot be empty");
            }

            var pattern = namingConfig.HierarchicalChapterFormat;

            chapters = chapters.OrderBy(e => e.VolumeNumber).ThenBy(e => e.Number).ToList();

            if (series.Ordering == Order.Chronological && chapters.First().VolumeNumber > 0)
            {
                pattern = namingConfig.ChronologicalChapterFormat;
            }

            if (series.Ordering == Order.Sequential &&
                (chapters.All(e => e.AbsoluteNumber.HasValue) ||
                !RequiresAbsoluteChapterNumber()))
            {
                pattern = namingConfig.SequentialChapterFormat;
            }

            var splitOffset = chapters.Count == 1 ? SplitChapterValidator.GetNumberOffset(workFile) : 0m;
            var splitPatterns = pattern.Split(new char[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            var components = new List<string>();

            for (var i = 0; i < splitPatterns.Length; i++)
            {
                var splitPattern = splitPatterns[i];
                var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);
                var patternHasChapterIdentifier = GetPatternHasChapterIdentifier(splitPattern);

                splitPattern = AddVolumeChapterNumberingTokens(splitPattern, tokenHandlers, chapters, namingConfig, splitOffset);

                if (splitPattern.IsNullOrWhiteSpace())
                {
                    if (i < splitPatterns.Length - 1)
                    {
                        continue;
                    }

                    splitPattern = "{Series Title}";
                }

                splitPattern = AddAbsoluteNumberingTokens(splitPattern, tokenHandlers, series, chapters, namingConfig, splitOffset);
                splitPattern = splitPattern.Replace("...", "{{ellipsis}}");

                UpdateMediaInfoIfNeeded(splitPattern, workFile, series);

                AddSeriesTokens(tokenHandlers, series, series.Title);
                AddLinkedSeriesTokens(tokenHandlers, series, fileWorks);
                AddIdTokens(tokenHandlers, series);
                AddCreatorTokens(tokenHandlers, series);
                AddChapterTokens(tokenHandlers, chapters);
                AddChapterTitlePlaceholderTokens(tokenHandlers);
                AddWorkFileTokens(tokenHandlers, workFile, !patternHasChapterIdentifier || workFile.Id == 0);
                AddQualityTokens(tokenHandlers, series, workFile);
                AddMediaInfoTokens(tokenHandlers, workFile);
                AddCustomFormats(tokenHandlers, series, workFile, customFormats);

                var component = ReplaceTokens(splitPattern, tokenHandlers, namingConfig, true).Trim();
                var maxPathSegmentLength = Math.Min(LongPathSupport.MaxFileNameLength, maxPath);
                if (i == splitPatterns.Length - 1)
                {
                    maxPathSegmentLength -= extension.GetByteCount();
                }

                var maxChapterTitleLength = maxPathSegmentLength - GetLengthWithoutChapterTitle(component, namingConfig);

                var titleLength = series.Title.GetByteCount();

                while (maxChapterTitleLength < 0 && titleLength > MinSeriesTitleLength)
                {
                    titleLength = Math.Max(MinSeriesTitleLength, titleLength + maxChapterTitleLength - 3);

                    AddSeriesTokens(tokenHandlers, series, $"{series.Title.Truncate(titleLength).TrimEnd(' ', '.')}{{ellipsis}}");
                    component = ReplaceTokens(splitPattern, tokenHandlers, namingConfig, true).Trim();
                    maxChapterTitleLength = maxPathSegmentLength - GetLengthWithoutChapterTitle(component, namingConfig);
                }

                AddChapterTitleTokens(tokenHandlers, chapters, maxChapterTitleLength);
                component = ReplaceTokens(component, tokenHandlers, namingConfig).Trim();

                component = FileNameCleanupRegex.Replace(component, match => match.Captures[0].Value[0].ToString());
                component = TrimSeparatorsRegex.Replace(component, string.Empty);

                if (chapters.All(c => c.VolumeNumber == 0))
                {
                    component = LeadingSpecialSeparatorRegex.Replace(component, string.Empty);

                    var marker = SpecialMarkerRegex.Match(component);

                    if (marker.Success)
                    {
                        component = DuplicateSpecialSeparatorRegex.Replace(component[..marker.Index], " - ") + component[marker.Index..];
                    }
                }

                if (component.IsNullOrWhiteSpace() && IsWithoutNumber(chapters, splitOffset))
                {
                    if (i < splitPatterns.Length - 1)
                    {
                        continue;
                    }

                    component = CleanFileName(series.Title, namingConfig);
                }

                component = component.Replace("{ellipsis}", "...");
                component = ReplaceReservedDeviceNames(component);

                components.Add(component);
            }

            return string.Join(Path.DirectorySeparatorChar.ToString(), components) + extension;
        }

        private List<Work> ExpandVolumes(List<Work> works, Series series)
        {
            var seriesWorks = works.Any(w => w.Kind == WorkKind.Volume) ? _workService.GetSeriesWorks(series.Id) : null;

            if (seriesWorks == null)
            {
                return works;
            }

            return works.SelectMany(work =>
            {
                var children = work.Kind == WorkKind.Volume ? seriesWorks.GetChildren(work) : new List<Work>();

                if (children.Empty())
                {
                    return new List<Work> { work };
                }

                return children.Select(child => new Work
                {
                    Id = child.Id,
                    SeriesId = child.SeriesId,
                    Kind = child.Kind,
                    CountType = child.CountType,
                    Number = child.Number,
                    NumberLabel = child.NumberLabel,
                    VolumeNumber = work.VolumeNumber,
                    AbsoluteNumber = child.AbsoluteNumber,
                    Title = child.Title,
                    ReleaseDate = child.ReleaseDate,
                    ReleaseDateUtc = child.ReleaseDateUtc,
                    PageCount = child.PageCount
                });
            }).ToList();
        }

        public string BuildFileName(List<Work> chapters, Series series, WorkFile workFile, string extension = "", NamingConfig namingConfig = null, List<CustomFormat> customFormats = null)
        {
            return BuildFileName(chapters, series, workFile, extension, LongPathSupport.MaxFilePathLength, namingConfig, customFormats);
        }

        public string BuildFilePath(List<Work> chapters, Series series, WorkFile workFile, string extension, NamingConfig namingConfig = null, List<CustomFormat> customFormats = null)
        {
            Ensure.That(extension, () => extension).IsNotNullOrWhiteSpace();

            var volumePath = BuildVolumePath(series, chapters.First().VolumeNumber ?? 0);
            var remainingPathLength = LongPathSupport.MaxFilePathLength - volumePath.GetByteCount() - 1;
            var fileName = BuildFileName(chapters, series, workFile, extension, remainingPathLength, namingConfig, customFormats);

            return Path.Combine(volumePath, fileName);
        }

        public string BuildVolumePath(Series series, int volumeNumber)
        {
            var path = series.Path;

            if (series.VolumeFolder)
            {
                var volumeFolder = GetVolumeFolder(series, volumeNumber);

                volumeFolder = CleanFileName(volumeFolder);

                path = Path.Combine(path, volumeFolder);
            }

            return path;
        }

        public string GetSeriesFolder(Series series, NamingConfig namingConfig = null)
        {
            return GetSeriesFolder(series, series.Title, namingConfig);
        }

        public string GetSeriesFolder(Series series, string title, NamingConfig namingConfig = null)
        {
            if (namingConfig == null)
            {
                namingConfig = _namingConfigService.GetConfig();
            }

            var maxLength = Math.Min(MaxSeriesFolderLength, LongPathSupport.MaxFileNameLength);
            var folderName = BuildSeriesFolder(series, title, namingConfig);
            var titleLength = title?.GetByteCount() ?? 0;

            while (folderName.GetByteCount() > maxLength && titleLength > MinSeriesTitleLength)
            {
                titleLength = Math.Max(MinSeriesTitleLength, titleLength - (folderName.GetByteCount() - maxLength) - FolderEllipsis.GetByteCount());
                folderName = BuildSeriesFolder(series, $"{title.Truncate(titleLength).TrimEnd(' ', '.')}{FolderEllipsis}", namingConfig);
            }

            if (folderName.GetByteCount() <= maxLength)
            {
                return folderName;
            }

            return $"{folderName.Truncate(maxLength - FolderEllipsis.GetByteCount()).TrimEnd(' ', '.')}{FolderEllipsis}";
        }

        private string BuildSeriesFolder(Series series, string title, NamingConfig namingConfig)
        {
            var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);

            AddSeriesTokens(tokenHandlers, series, title);
            AddIdTokens(tokenHandlers, series);
            AddCreatorTokens(tokenHandlers, series);

            var folderName = ReplaceTokens(namingConfig.SeriesFolderFormat, tokenHandlers, namingConfig);

            folderName = CleanFolderName(folderName);
            folderName = ReplaceReservedDeviceNames(folderName);

            return folderName.Replace("{ellipsis}", "...");
        }

        public string GetVolumeFolder(Series series, int volumeNumber, NamingConfig namingConfig = null)
        {
            return GetVolumeFolder(series, volumeNumber, new Lazy<string>(() => GetVolumeTitle(series, volumeNumber)), namingConfig);
        }

        public string GetVolumeFolder(Series series, int volumeNumber, string volumeTitle, NamingConfig namingConfig = null)
        {
            return GetVolumeFolder(series, volumeNumber, new Lazy<string>(volumeTitle), namingConfig);
        }

        private string GetVolumeFolder(Series series, int volumeNumber, Lazy<string> volumeTitle, NamingConfig namingConfig)
        {
            if (namingConfig == null)
            {
                namingConfig = _namingConfigService.GetConfig();
            }

            var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);

            AddSeriesTokens(tokenHandlers, series, series.Title);
            AddIdTokens(tokenHandlers, series);
            AddCreatorTokens(tokenHandlers, series);
            AddVolumeNumberToken(tokenHandlers, volumeNumber);
            AddVolumeTitleToken(tokenHandlers, volumeTitle);

            var format = volumeNumber == 0 ? namingConfig.SpecialsFolderFormat : namingConfig.VolumeFolderFormat;
            var folderName = ReplaceTokens(format, tokenHandlers, namingConfig);

            folderName = CleanFolderName(folderName).Trim(' ', '.', '-', '_');
            folderName = ReplaceReservedDeviceNames(folderName);
            folderName = folderName.Replace("{ellipsis}", "...");

            return folderName;
        }

        public static string CleanTitle(string title)
        {
            title = title.Replace("&", "and");
            title = ScenifyReplaceChars.Replace(title, " ");
            title = ScenifyRemoveChars.Replace(title, string.Empty);

            return title.RemoveDiacritics();
        }

        public static string TitleThe(string title)
        {
            return TitlePrefixRegex.Replace(title, "$2, $1$3");
        }

        public static string CleanTitleThe(string title)
        {
            if (TitlePrefixRegex.IsMatch(title))
            {
                var splitResult = TitlePrefixRegex.Split(title);
                return $"{CleanTitle(splitResult[2]).Trim()}, {splitResult[1]}{CleanTitle(splitResult[3])}";
            }

            return CleanTitle(title);
        }

        public static string TitleYear(string title, int year)
        {
            // Don't use 0 for the year.
            if (year == 0)
            {
                return title;
            }

            // Regex match in case the year in the title doesn't match the year, for whatever reason.
            if (YearRegex.IsMatch(title))
            {
                return title;
            }

            return $"{title} ({year})";
        }

        public static string CleanTitleTheYear(string title, int year)
        {
            // Don't use 0 for the year.
            if (year == 0)
            {
                return CleanTitleThe(title);
            }

            // Regex match in case the year in the title doesn't match the year, for whatever reason.
            if (YearRegex.IsMatch(title))
            {
                var splitReturn = YearRegex.Split(title);
                var yearMatch = YearRegex.Match(title);
                return $"{CleanTitleThe(splitReturn[0].Trim())} {yearMatch.Value[1..5]}";
            }

            return $"{CleanTitleThe(title)} {year}";
        }

        public static string TitleWithoutYear(string title)
        {
            title = YearRegex.Replace(title, "");

            return title;
        }

        public static string TitleFirstCharacter(string title)
        {
            if (char.IsLetterOrDigit(title[0]))
            {
                return title.Substring(0, 1).ToUpper().RemoveDiacritics()[0].ToString();
            }

            // Try the second character if the first was non alphanumeric
            if (char.IsLetterOrDigit(title[1]))
            {
                return title.Substring(1, 1).ToUpper().RemoveDiacritics()[0].ToString();
            }

            // Default to "_" if no alphanumeric character can be found in the first 2 positions
            return "_";
        }

        public static string CleanFileName(string name)
        {
            return CleanFileName(name, NamingConfig.Default);
        }

        public static string CleanFolderName(string name)
        {
            name = FileNameCleanupRegex.Replace(name, match => match.Captures[0].Value[0].ToString());

            return name.Trim(' ', '.');
        }

        public bool RequiresChapterTitle(Series series, List<Work> chapters)
        {
            var namingConfig = _namingConfigService.GetConfig();
            var pattern = namingConfig.HierarchicalChapterFormat;

            if (!namingConfig.RenameChapters)
            {
                return false;
            }

            if (series.Ordering == Order.Chronological)
            {
                pattern = namingConfig.ChronologicalChapterFormat;
            }

            if (series.Ordering == Order.Sequential && chapters.All(e => e.AbsoluteNumber.HasValue))
            {
                pattern = namingConfig.SequentialChapterFormat;
            }

            return _requiresChapterTitleCache.Get(pattern, () =>
            {
                var matches = TitleRegex.Matches(pattern);

                foreach (Match match in matches)
                {
                    var token = match.Groups["token"].Value;

                    if (FileNameBuilderTokenEqualityComparer.Instance.Equals(token, "{Chapter Title}") ||
                        FileNameBuilderTokenEqualityComparer.Instance.Equals(token, "{Chapter CleanTitle}"))
                    {
                        return true;
                    }
                }

                return false;
            });
        }

        public bool RequiresAbsoluteChapterNumber()
        {
            var namingConfig = _namingConfigService.GetConfig();
            var pattern = namingConfig.SequentialChapterFormat;

            return _requiresAbsoluteChapterNumberCache.Get(pattern, () =>
            {
                var matches = AbsoluteChapterRegex.Matches(pattern);

                return matches.Count > 0;
            });
        }

        private void AddLinkedSeriesTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Series series, List<Work> works)
        {
            var title = new Lazy<string>(() => GetLinkedSeriesTitle(series, works));

            tokenHandlers["{Linked Series Title}"] = m => Truncate(title.Value, m.CustomFormat);
        }

        private string GetLinkedSeriesTitle(Series series, List<Work> works)
        {
            var workIds = works.Select(w => w.Id).Distinct().ToList();

            if (series.SeriesType != SeriesType.Magazine || workIds.Empty())
            {
                return string.Empty;
            }

            var seriesIds = _workService.GetWorkLinks(workIds).SeriesLinkedToAll(workIds);

            var linked = _seriesRepository.FindByIds(seriesIds)
                                  .Where(s => s.SeriesType != SeriesType.Magazine)
                                  .OrderByOwner()
                                  .FirstOrDefault();

            return linked?.Title ?? string.Empty;
        }

        private void AddSeriesTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Series series, string title)
        {
            tokenHandlers["{Series Title}"] = m => Truncate(title, m.CustomFormat);
            tokenHandlers["{Series CleanTitle}"] = m => Truncate(CleanTitle(title), m.CustomFormat);
            tokenHandlers["{Series TitleYear}"] = m => Truncate(TitleYear(title, series.Year), m.CustomFormat);
            tokenHandlers["{Series CleanTitleYear}"] = m => Truncate(CleanTitle(TitleYear(title, series.Year)), m.CustomFormat);
            tokenHandlers["{Series TitleWithoutYear}"] = m => Truncate(TitleWithoutYear(title), m.CustomFormat);
            tokenHandlers["{Series CleanTitleWithoutYear}"] = m => Truncate(CleanTitle(TitleWithoutYear(title)), m.CustomFormat);
            tokenHandlers["{Series TitleThe}"] = m => Truncate(TitleThe(title), m.CustomFormat);
            tokenHandlers["{Series CleanTitleThe}"] = m => Truncate(CleanTitleThe(title), m.CustomFormat);
            tokenHandlers["{Series TitleTheYear}"] = m => Truncate(TitleYear(TitleThe(title), series.Year), m.CustomFormat);
            tokenHandlers["{Series CleanTitleTheYear}"] = m => Truncate(CleanTitleTheYear(title, series.Year), m.CustomFormat);
            tokenHandlers["{Series TitleTheWithoutYear}"] = m => Truncate(TitleWithoutYear(TitleThe(title)), m.CustomFormat);
            tokenHandlers["{Series CleanTitleTheWithoutYear}"] = m => Truncate(CleanTitleThe(TitleWithoutYear(title)), m.CustomFormat);
            tokenHandlers["{Series TitleFirstCharacter}"] = m => Truncate(TitleFirstCharacter(TitleThe(title)), m.CustomFormat);
            tokenHandlers["{Series Year}"] = m => series.Year.ToString();

            tokenHandlers["{Series Status}"] = m => series.Status.ToString();
            tokenHandlers["{Series Type}"] = m => series.SeriesType.ToString();
            tokenHandlers["{Series ContentRating}"] = m => series.ContentRating ?? string.Empty;
            tokenHandlers["{Series Genres}"] = m => series.Genres != null ? string.Join(", ", series.Genres) : string.Empty;
            tokenHandlers["{Series Publisher}"] = m => series.GetMainPublisher() ?? string.Empty;
            tokenHandlers["{Series Publishers}"] = m => string.Join(", ", series.GetPublisherNames());
            tokenHandlers["{Series GutterId}"] = m => series.ForeignSeriesId.ToString();
        }

        private void AddCreatorTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Series series)
        {
            var creators = series.Creators ?? [];

            tokenHandlers["{Creator Story}"] = m => GetCreatorsByRole(creators, CreatorRole.Story);
            tokenHandlers["{Creator Art}"] = m => GetCreatorsByRole(creators, CreatorRole.Art);
            tokenHandlers["{Creator StoryAndArt}"] = m => GetCreatorsByRole(creators, CreatorRole.StoryAndArt);
            tokenHandlers["{Creator Translator}"] = m => GetCreatorsByRole(creators, CreatorRole.Translator);
            tokenHandlers["{Creator Editor}"] = m => GetCreatorsByRole(creators, CreatorRole.Editor);
            tokenHandlers["{Creator Lettering}"] = m => GetCreatorsByRole(creators, CreatorRole.Lettering);
            tokenHandlers["{Creator Colorist}"] = m => GetCreatorsByRole(creators, CreatorRole.Colorist);
            tokenHandlers["{Creator CoverArtist}"] = m => GetCreatorsByRole(creators, CreatorRole.CoverArtist);
            tokenHandlers["{Creator OriginalCreator}"] = m => GetCreatorsByRole(creators, CreatorRole.OriginalCreator);
            tokenHandlers["{Creator Assistant}"] = m => GetCreatorsByRole(creators, CreatorRole.Assistant);
            tokenHandlers["{Creator All}"] = m => string.Join(", ", creators.Select(c => c.Name));

            tokenHandlers["{Creator Original Story}"] = m => GetOriginalCreatorsByRole(creators, CreatorRole.Story);
            tokenHandlers["{Creator Original Art}"] = m => GetOriginalCreatorsByRole(creators, CreatorRole.Art);
            tokenHandlers["{Creator Original StoryAndArt}"] = m => GetOriginalCreatorsByRole(creators, CreatorRole.StoryAndArt);
            tokenHandlers["{Creator Original All}"] = m => string.Join(", ", creators.Select(c => c.OriginalName ?? c.Name));
        }

        private static string GetCreatorsByRole(List<Creator> creators, CreatorRole role) =>
            string.Join(", ", creators.Where(c => c.Roles.Contains(role)).Select(c => c.Name));

        private static string GetOriginalCreatorsByRole(List<Creator> creators, CreatorRole role) =>
            string.Join(", ", creators.Where(c => c.Roles.Contains(role)).Select(c => c.OriginalName ?? c.Name));

        private static bool IsWithoutNumber(List<Work> chapters, decimal splitOffset)
        {
            return splitOffset == 0 && chapters.All(c => c.VolumeNumber == null && !c.HasNumber);
        }

        private string AddVolumeChapterNumberingTokens(string pattern, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, List<Work> chapters, NamingConfig namingConfig, decimal splitOffset)
        {
            var chapterFormats = GetChapterFormat(pattern).DistinctBy(v => v.VolumeChapterPattern).ToList();
            var withoutVolume = chapters.All(c => c.VolumeNumber == null);
            var withoutNumber = IsWithoutNumber(chapters, splitOffset);
            var special = chapters.All(c => c.VolumeNumber == 0);

            var index = 1;
            foreach (var chapterFormat in chapterFormats)
            {
                if (withoutNumber)
                {
                    var volumeChapter = Regex.Escape(chapterFormat.VolumeChapterPattern);
                    var wrapped = $@"(?:\([-_. ]*{volumeChapter}[-_. ]*\)|\[[-_. ]*{volumeChapter}[-_. ]*\]|{volumeChapter})";
                    pattern = Regex.Replace(pattern, $@"^[-_. ]*{wrapped}[-_. ]*|[-_. ]*{wrapped}", string.Empty);
                    continue;
                }

                var basePattern = special ? "SP" + chapterFormat.ChapterPattern : withoutVolume ? VolumePrefixRegex.Replace(chapterFormat.VolumeChapterPattern, string.Empty) : chapterFormat.VolumeChapterPattern;
                var chapterSeparator = special ? "-SP" : withoutVolume ? VolumeSeparatorRegex.Replace(chapterFormat.ChapterSeparator, string.Empty) : chapterFormat.ChapterSeparator;
                var volumeChapterPattern = basePattern;
                string formatPattern;

                switch ((MultiChapterStyle)namingConfig.MultiChapterStyle)
                {
                    case MultiChapterStyle.Duplicate:
                        formatPattern = (special && chapterFormat.Separator.IsNullOrWhiteSpace() ? " " : chapterFormat.Separator) + basePattern;
                        volumeChapterPattern = FormatNumberTokens(volumeChapterPattern, formatPattern, chapters, splitOffset);
                        break;

                    case MultiChapterStyle.Repeat:
                        formatPattern = chapterSeparator + chapterFormat.ChapterPattern;
                        volumeChapterPattern = FormatNumberTokens(volumeChapterPattern, formatPattern, chapters, splitOffset);
                        break;

                    case MultiChapterStyle.Scene:
                        formatPattern = "-" + chapterSeparator.TrimStart(' ', '.', '_', '-') + chapterFormat.ChapterPattern;
                        volumeChapterPattern = FormatNumberTokens(volumeChapterPattern, formatPattern, chapters, splitOffset);
                        break;

                    case MultiChapterStyle.Range:
                        formatPattern = "-" + chapterFormat.ChapterPattern;
                        volumeChapterPattern = FormatRangeNumberTokens(volumeChapterPattern, formatPattern, chapters, splitOffset);
                        break;

                    case MultiChapterStyle.PrefixedRange:
                        formatPattern = "-" + chapterSeparator.TrimStart(' ', '.', '_', '-') + chapterFormat.ChapterPattern;
                        volumeChapterPattern = FormatRangeNumberTokens(volumeChapterPattern, formatPattern, chapters, splitOffset);
                        break;

                    // MultiChapterStyle.Extend
                    default:
                        formatPattern = "-" + chapterFormat.ChapterPattern;
                        volumeChapterPattern = FormatNumberTokens(volumeChapterPattern, formatPattern, chapters, splitOffset);
                        break;
                }

                var token = string.Format("{{Volume Chapter{0}}}", index++);
                pattern = pattern.Replace(chapterFormat.VolumeChapterPattern, token);

                if (special)
                {
                    var specialPattern = pattern;
                    pattern = Regex.Replace(pattern,
                        @"[-_. ]*(?:\([-_. ]*" + Regex.Escape(token) + @"[-_. ]*\)|\[[-_. ]*" + Regex.Escape(token) + @"[-_. ]*\]|" + Regex.Escape(token) + @")(?<after>[-_. ]*)(?<conditional>\{[-_. ]+(?=[a-z]))?",
                        m =>
                        {
                            var end = m.Index + m.Length;
                            var before = m.Index > 0 && "([".IndexOf(specialPattern[m.Index - 1]) < 0 ? " - " : string.Empty;
                            var after = end < specialPattern.Length && ")]".IndexOf(specialPattern[end]) < 0 ? (m.Groups["after"].Value.Contains('-') ? " - " : " ") : string.Empty;

                            return before + token + after + (m.Groups["conditional"].Success ? "{" : string.Empty);
                        },
                        RegexOptions.IgnoreCase);
                    pattern = Regex.Replace(pattern, @"(?<=\S)[-_. ]*(?<open>[(\[])" + Regex.Escape(token), " - ${open}" + token);
                }

                tokenHandlers[token] = m => volumeChapterPattern;
            }

            AddVolumeNumberToken(tokenHandlers, chapters.First().VolumeNumber ?? 0);

            if (chapters.Count > 1)
            {
                tokenHandlers["{Chapter}"] = m => FormatChapterNumber(chapters.First(), m.CustomFormat, 0m) + "-" + FormatChapterNumber(chapters.Last(), m.CustomFormat, 0m);
            }
            else
            {
                tokenHandlers["{Chapter}"] = m => FormatChapterNumber(chapters.First(), m.CustomFormat, 0m);
            }

            return pattern;
        }

        private string AddAbsoluteNumberingTokens(string pattern, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Series series, List<Work> chapters, NamingConfig namingConfig, decimal splitOffset)
        {
            var absoluteChapterFormats = GetAbsoluteFormat(pattern).DistinctBy(v => v.AbsoluteChapterPattern).ToList();

            var index = 1;
            foreach (var absoluteChapterFormat in absoluteChapterFormats)
            {
                if (series.Ordering != Order.Sequential || chapters.Any(e => !e.AbsoluteNumber.HasValue))
                {
                    pattern = pattern.Replace(absoluteChapterFormat.AbsoluteChapterPattern, "");
                    continue;
                }

                var absoluteChapterPattern = absoluteChapterFormat.AbsoluteChapterPattern;
                string formatPattern;

                switch ((MultiChapterStyle)namingConfig.MultiChapterStyle)
                {
                    case MultiChapterStyle.Duplicate:
                        formatPattern = absoluteChapterFormat.Separator + absoluteChapterFormat.AbsoluteChapterPattern;
                        absoluteChapterPattern = FormatAbsoluteNumberTokens(absoluteChapterPattern, formatPattern, chapters, splitOffset);
                        break;

                    case MultiChapterStyle.Repeat:
                        var repeatSeparator = absoluteChapterFormat.Separator.Trim().IsNullOrWhiteSpace() ? " " : absoluteChapterFormat.Separator.Trim();

                        formatPattern = repeatSeparator + absoluteChapterFormat.AbsoluteChapterPattern;
                        absoluteChapterPattern = FormatAbsoluteNumberTokens(absoluteChapterPattern, formatPattern, chapters, splitOffset);
                        break;

                    case MultiChapterStyle.Scene:
                        formatPattern = "-" + absoluteChapterFormat.AbsoluteChapterPattern;
                        absoluteChapterPattern = FormatAbsoluteNumberTokens(absoluteChapterPattern, formatPattern, chapters, splitOffset);
                        break;

                    case MultiChapterStyle.Range:
                    case MultiChapterStyle.PrefixedRange:
                        formatPattern = "-" + absoluteChapterFormat.AbsoluteChapterPattern;
                        var eps = new List<Work> { chapters.First() };

                        if (chapters.Count > 1)
                        {
                            eps.Add(chapters.Last());
                        }

                        absoluteChapterPattern = FormatAbsoluteNumberTokens(absoluteChapterPattern, formatPattern, eps, splitOffset);
                        break;

                        // MultiChapterStyle.Extend
                    default:
                        formatPattern = "-" + absoluteChapterFormat.AbsoluteChapterPattern;
                        absoluteChapterPattern = FormatAbsoluteNumberTokens(absoluteChapterPattern, formatPattern, chapters, splitOffset);
                        break;
                }

                var token = string.Format("{{Absolute Pattern{0}}}", index++);
                pattern = pattern.Replace(absoluteChapterFormat.AbsoluteChapterPattern, token);
                tokenHandlers[token] = m => absoluteChapterPattern;
            }

            return pattern;
        }

        private string GetVolumeTitle(Series series, int volumeNumber)
        {
            if (series.Id == 0)
            {
                return null;
            }

            return _workService.GetWorksBySeries(series.Id)
                .Where(w => w.Kind == WorkKind.Volume && w.InEdition && w.MatchesNumber(volumeNumber))
                .Select(w => w.Title)
                .FirstOrDefault(t => t.IsNotNullOrWhiteSpace());
        }

        private void AddVolumeNumberToken(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, int volumeNumber)
        {
            tokenHandlers["{Volume}"] = m => volumeNumber.ToString(m.CustomFormat);
        }

        private void AddVolumeTitleToken(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Lazy<string> title)
        {
            tokenHandlers["{Volume Title}"] = m => title.Value.IsNullOrWhiteSpace() ? string.Empty : Truncate(title.Value, m.CustomFormat);
            tokenHandlers["{Volume CleanTitle}"] = m => title.Value.IsNullOrWhiteSpace() ? string.Empty : Truncate(CleanTitle(title.Value), m.CustomFormat);
        }

        private void AddChapterTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, List<Work> chapters)
        {
            var first = chapters.First();

            tokenHandlers["{Release Date}"] = m => first.ReleaseDate.IsNullOrWhiteSpace()
                ? "Unknown"
                : first.ReleaseDate.Replace('-', ' ');

            tokenHandlers["{Chapter PageCount}"] = m => first.PageCount > 0 ? first.PageCount.ToString() : string.Empty;

            tokenHandlers["{Chapter Year}"] = m =>
                DateTime.TryParse(first.ReleaseDate, out var date)
                    ? date.Year.ToString()
                    : first.HasPartialReleaseDate && int.TryParse(first.ReleaseDate[..4], out var year)
                        ? year.ToString()
                        : string.Empty;
        }

        private void AddChapterTitlePlaceholderTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers)
        {
            tokenHandlers["{Chapter Title}"] = m => null;
            tokenHandlers["{Chapter CleanTitle}"] = m => null;
        }

        private void AddChapterTitleTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, List<Work> chapters, int maxLength)
        {
            tokenHandlers["{Chapter Title}"] = m => GetChapterTitle(GetChapterTitles(chapters), "+", maxLength, m.CustomFormat);
            tokenHandlers["{Chapter CleanTitle}"] = m => GetChapterTitle(GetChapterTitles(chapters).Select(CleanTitle).ToList(), "and", maxLength, m.CustomFormat);
        }

        private void AddWorkFileTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, WorkFile workFile, bool useCurrentFilenameAsFallback)
        {
            tokenHandlers["{Original Title}"] = m => GetOriginalTitle(workFile, useCurrentFilenameAsFallback);
            tokenHandlers["{Original Filename}"] = m => GetOriginalFileName(workFile, useCurrentFilenameAsFallback);
            tokenHandlers["{Release Group}"] = m => workFile.ReleaseGroup.IsNullOrWhiteSpace() ? m.DefaultValue("Ocularr") : Truncate(workFile.ReleaseGroup, m.CustomFormat);
            tokenHandlers["{Release Hash}"] = m => workFile.ReleaseHash ?? string.Empty;
            tokenHandlers["{Release Type}"] = m => workFile.ReleaseType.ToString();
        }

        private void AddQualityTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Series series, WorkFile workFile)
        {
            var qualityTitle = _qualityDefinitionService.Get(workFile.Quality.Quality).Title;
            var qualityProper = GetQualityProper(series, workFile.Quality);
            var qualityReal = GetQualityReal(series, workFile.Quality);

            tokenHandlers["{Quality Full}"] = m => string.Format("{0} {1} {2}", qualityTitle, qualityProper, qualityReal);
            tokenHandlers["{Quality Title}"] = m => qualityTitle;
            tokenHandlers["{Quality Proper}"] = m => qualityProper;
            tokenHandlers["{Quality Real}"] = m => qualityReal;
        }

        private void AddMediaInfoTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, WorkFile workFile)
        {
            if (workFile.MediaInfo == null)
            {
                _logger.Trace("Media info is unavailable for {0}", workFile);

                tokenHandlers["{ComicInfo Container}"] = m => "Unknown";
                tokenHandlers["{ComicInfo ImageFormat}"] = m => "Unknown";
                tokenHandlers["{ComicInfo ColorProfile}"] = m => "Unknown";
                tokenHandlers["{ComicInfo Translation}"] = m => string.Empty;
                tokenHandlers["{ComicInfo Upscaled}"] = m => string.Empty;
                tokenHandlers["{ComicInfo Webtoon}"] = m => string.Empty;
                tokenHandlers["{ComicInfo C2C}"] = m => string.Empty;
                tokenHandlers["{ComicInfo Resolution}"] = m => "Unknown";
                tokenHandlers["{ComicInfo PageCount}"] = m => "Unknown";
                tokenHandlers["{ComicInfo ReadingDirection}"] = m => "Unknown";
                tokenHandlers["{ComicInfo Language}"] = m => "Unknown";
                tokenHandlers["{ComicInfo Publisher}"] = m => string.Empty;
                tokenHandlers["{ComicInfo Writers}"] = m => string.Empty;
                tokenHandlers["{ComicInfo StoryArc}"] = m => string.Empty;
                tokenHandlers["{ComicInfo ContentRating}"] = m => string.Empty;

                return;
            }

            var containerFormat = ComicInfoFormatter.FormatContainerFormat(workFile.MediaInfo);
            var imageFormat = ComicInfoFormatter.FormatImageFormat(workFile.MediaInfo);
            var colorProfile = ComicInfoFormatter.FormatColorProfile(workFile.MediaInfo);
            var translation = ComicInfoFormatter.FormatTranslationToken(workFile.MediaInfo);
            var upscaled = ComicInfoFormatter.FormatUpscaledToken(workFile.MediaInfo);
            var webtoon = ComicInfoFormatter.FormatWebtoonToken(workFile.MediaInfo);
            var coverToCover = ComicInfoFormatter.FormatCoverToCoverToken(workFile.MediaInfo);
            var resolution = ComicInfoFormatter.FormatResolution(workFile.MediaInfo);
            var readingDirection = ComicInfoFormatter.FormatReadingDirection(workFile.MediaInfo);
            var pageCount = workFile.MediaInfo.PageCount.ToString();
            var language = workFile.MediaInfo.LanguageISO ?? string.Empty;

            tokenHandlers["{ComicInfo Container}"] = m => containerFormat;
            tokenHandlers["{ComicInfo ImageFormat}"] = m => imageFormat;
            tokenHandlers["{ComicInfo ColorProfile}"] = m => colorProfile;
            tokenHandlers["{ComicInfo Translation}"] = m => translation;
            tokenHandlers["{ComicInfo Upscaled}"] = m => upscaled;
            tokenHandlers["{ComicInfo Webtoon}"] = m => webtoon;
            tokenHandlers["{ComicInfo C2C}"] = m => coverToCover;
            tokenHandlers["{ComicInfo Resolution}"] = m => resolution;
            tokenHandlers["{ComicInfo PageCount}"] = m => pageCount;
            tokenHandlers["{ComicInfo ReadingDirection}"] = m => readingDirection;
            tokenHandlers["{ComicInfo Language}"] = m => language;
            tokenHandlers["{ComicInfo Publisher}"] = m => workFile.MediaInfo.Publisher ?? string.Empty;
            tokenHandlers["{ComicInfo Writers}"] = m => workFile.MediaInfo.Writers ?? string.Empty;
            tokenHandlers["{ComicInfo StoryArc}"] = m => workFile.MediaInfo.StoryArc ?? string.Empty;
            tokenHandlers["{ComicInfo ContentRating}"] = m => workFile.MediaInfo.ContentRating ?? string.Empty;
        }

        private void AddCustomFormats(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Series series, WorkFile workFile, List<CustomFormat> customFormats = null)
        {
            if (customFormats == null)
            {
                workFile.Series = series;
                customFormats = _formatCalculator.ParseCustomFormat(workFile, series);
            }

            tokenHandlers["{Custom Formats}"] = m => GetCustomFormatsToken(customFormats, m.CustomFormat);
            tokenHandlers["{Custom Format}"] = m =>
            {
                if (m.CustomFormat.IsNullOrWhiteSpace())
                {
                    return string.Empty;
                }

                return customFormats.FirstOrDefault(x => x.IncludeCustomFormatWhenRenaming && x.Name == m.CustomFormat)?.ToString() ?? string.Empty;
            };
        }

        private void AddIdTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Series series)
        {
            var externalLinks = _seriesExternalLinkService.GetBySeriesId(series.Id) ?? [];

            foreach (var externalLink in externalLinks)
            {
                var tokenName = "{" + externalLink.Name + "Id}";
                tokenHandlers[tokenName] = m => externalLink.ExternalId ?? string.Empty;
            }
        }

        private string GetCustomFormatsToken(List<CustomFormat> customFormats, string filter)
        {
            var tokens = customFormats.Where(x => x.IncludeCustomFormatWhenRenaming).ToList();

            var filteredTokens = tokens;

            if (filter.IsNotNullOrWhiteSpace())
            {
                if (filter.StartsWith("-"))
                {
                    var splitFilter = filter.Substring(1).Split(',');
                    filteredTokens = tokens.Where(c => !splitFilter.Contains(c.Name)).ToList();
                }
                else
                {
                    var splitFilter = filter.Split(',');
                    filteredTokens = tokens.Where(c => splitFilter.Contains(c.Name)).ToList();
                }
            }

            return string.Join(" ", filteredTokens);
        }

        private void UpdateMediaInfoIfNeeded(string pattern, WorkFile workFile, Series series)
        {
            if (series.Path.IsNullOrWhiteSpace())
            {
                return;
            }

            var schemaRevision = workFile.MediaInfo != null ? workFile.MediaInfo.SchemaRevision : 0;
            var matches = TitleRegex.Matches(pattern);

            var shouldUpdateMediaInfo = matches.Cast<Match>()
                .Select(m => MinimumMediaInfoSchemaRevisions.GetValueOrDefault(m.Value, -1))
                .Any(r => schemaRevision < r);

            if (shouldUpdateMediaInfo)
            {
                _mediaInfoUpdater.Update(workFile, series);
            }
        }

        private string ReplaceTokens(string pattern, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, NamingConfig namingConfig, bool escape = false)
        {
            return TitleRegex.Replace(pattern, match => ReplaceToken(match, tokenHandlers, namingConfig, escape));
        }

        private string ReplaceToken(Match match, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, NamingConfig namingConfig, bool escape)
        {
            if (match.Groups["escaped"].Success)
            {
                if (escape)
                {
                    return match.Value;
                }
                else if (match.Value == "{{")
                {
                    return "{";
                }
                else if (match.Value == "}}")
                {
                    return "}";
                }
            }

            var tokenMatch = new TokenMatch
            {
                RegexMatch = match,
                Prefix = match.Groups["prefix"].Value,
                Separator = match.Groups["separator"].Value,
                Suffix = match.Groups["suffix"].Value,
                Token = match.Groups["token"].Value,
                CustomFormat = match.Groups["customFormat"].Value
            };

            if (tokenMatch.CustomFormat.IsNullOrWhiteSpace())
            {
                tokenMatch.CustomFormat = null;
            }

            var tokenHandler = tokenHandlers.GetValueOrDefault(tokenMatch.Token, m => string.Empty);

            var replacementText = tokenHandler(tokenMatch);

            if (replacementText == null)
            {
                // Preserve original token if handler returned null
                return match.Value;
            }

            replacementText = replacementText.Trim();

            if (tokenMatch.Token.All(t => !char.IsLetter(t) || char.IsLower(t)))
            {
                replacementText = replacementText.ToLower();
            }
            else if (tokenMatch.Token.All(t => !char.IsLetter(t) || char.IsUpper(t)))
            {
                replacementText = replacementText.ToUpper();
            }

            if (!tokenMatch.Separator.IsNullOrWhiteSpace())
            {
                replacementText = replacementText.Replace(" ", tokenMatch.Separator);
            }

            replacementText = CleanFileName(replacementText, namingConfig);

            if (!replacementText.IsNullOrWhiteSpace())
            {
                replacementText = tokenMatch.Prefix + replacementText + tokenMatch.Suffix;
            }

            if (escape)
            {
                replacementText = replacementText.Replace("{", "{{").Replace("}", "}}");
            }

            return replacementText;
        }

        private string FormatNumberTokens(string basePattern, string formatPattern, List<Work> chapters, decimal splitOffset)
        {
            var pattern = string.Empty;

            for (var i = 0; i < chapters.Count; i++)
            {
                var patternToReplace = i == 0 ? basePattern : formatPattern;
                var segment = ChapterRegex.Replace(patternToReplace, match => ReplaceChapterToken(match.Groups["chapter"].Value, chapters[i], splitOffset));

                pattern += i == 0 ? ReplaceVolumeRangeToken(segment, basePattern, formatPattern, chapters) : ReplaceVolumeTokens(segment, chapters[i].VolumeNumber ?? 0);
            }

            return pattern;
        }

        private string ReplaceVolumeRangeToken(string segment, string basePattern, string formatPattern, List<Work> chapters)
        {
            var firstVolume = chapters.First().VolumeNumber;
            var lastVolume = chapters.Last().VolumeNumber;
            var volumeMatch = VolumeRegex.Match(basePattern);

            if (!firstVolume.HasValue || !lastVolume.HasValue || firstVolume == lastVolume || !volumeMatch.Success || VolumeRegex.IsMatch(formatPattern))
            {
                return ReplaceVolumeTokens(segment, firstVolume ?? 0);
            }

            var prefix = basePattern.Substring(0, volumeMatch.Index);
            var token = volumeMatch.Groups["volume"].Value;

            return VolumeRegex.Replace(segment, match => ReplaceNumberToken(token, firstVolume.Value) + "-" + prefix + ReplaceNumberToken(token, lastVolume.Value), 1);
        }

        private string FormatAbsoluteNumberTokens(string basePattern, string formatPattern, List<Work> chapters, decimal splitOffset)
        {
            var pattern = string.Empty;

            for (var i = 0; i < chapters.Count; i++)
            {
                var patternToReplace = i == 0 ? basePattern : formatPattern;

                pattern += AbsoluteChapterRegex.Replace(patternToReplace, match => ReplaceNumberToken(match.Groups["absolute"].Value, chapters[i].AbsoluteNumber.Value + splitOffset));
            }

            return ReplaceVolumeTokens(pattern, chapters.First().VolumeNumber ?? 0);
        }

        private string FormatRangeNumberTokens(string volumeChapterPattern, string formatPattern, List<Work> chapters, decimal splitOffset)
        {
            var eps = new List<Work> { chapters.First() };

            if (chapters.Count > 1)
            {
                eps.Add(chapters.Last());
            }

            return FormatNumberTokens(volumeChapterPattern, formatPattern, eps, splitOffset);
        }

        private string ReplaceVolumeTokens(string pattern, int volumeNumber)
        {
            return VolumeRegex.Replace(pattern, match => ReplaceNumberToken(match.Groups["volume"].Value, volumeNumber));
        }

        private static string FormatWorkNumber(decimal value, string format)
        {
            if (value < 0)
            {
                return "-" + FormatWorkNumber(-value, format);
            }

            var whole = decimal.Truncate(value);
            var fraction = value - whole;
            var text = ((int)whole).ToString(format.IsNullOrWhiteSpace() ? "0" : format);

            if (fraction != 0)
            {
                text += fraction.ToString("0.##########", CultureInfo.InvariantCulture).TrimStart('0');
            }

            return text;
        }

        private static string FormatChapterNumber(Work chapter, string format, decimal splitOffset)
        {
            if (chapter.NumberLabel.IsNotNullOrWhiteSpace())
            {
                if (chapter.LabelNumber is { } labelNumber)
                {
                    return FormatWorkNumber(labelNumber + splitOffset, format);
                }

                return splitOffset == 0 ? chapter.NumberLabel : chapter.NumberLabel + splitOffset.ToString("0.##########", CultureInfo.InvariantCulture).TrimStart('0');
            }

            return FormatWorkNumber((chapter.Number ?? 0) + splitOffset, format);
        }

        private string ReplaceChapterToken(string token, Work chapter, decimal splitOffset)
        {
            var split = token.Trim('{', '}').Split(':');

            return FormatChapterNumber(chapter, split.Length == 1 ? "0" : split[1], splitOffset);
        }

        private string ReplaceNumberToken(string token, decimal value)
        {
            var split = token.Trim('{', '}').Split(':');

            return FormatWorkNumber(value, split.Length == 1 ? "0" : split[1]);
        }

        private string ReplaceNumberToken(string token, int value)
        {
            var split = token.Trim('{', '}').Split(':');
            if (split.Length == 1)
            {
                return value.ToString("0");
            }

            return value.ToString(split[1]);
        }

        private ChapterFormat[] GetChapterFormat(string pattern)
        {
            return _chapterFormatCache.Get(pattern, () => VolumeChapterPatternRegex.Matches(pattern).OfType<Match>()
                .Select(match => new ChapterFormat
                {
                    ChapterSeparator = match.Groups["chapterSeparator"].Value,
                    Separator = match.Groups["separator"].Value,
                    ChapterPattern = match.Groups["chapter"].Value,
                    VolumeChapterPattern = match.Groups["volumeChapter"].Value,
                }).ToArray());
        }

        private AbsoluteChapterFormat[] GetAbsoluteFormat(string pattern)
        {
            return _absoluteChapterFormatCache.Get(pattern, () => AbsoluteChapterPatternRegex.Matches(pattern).OfType<Match>()
                .Select(match => new AbsoluteChapterFormat
                {
                    Separator = match.Groups["separator"].Value.IsNotNullOrWhiteSpace() ? match.Groups["separator"].Value : "-",
                    AbsoluteChapterPattern = match.Groups["absolute"].Value
                }).ToArray());
        }

        private bool GetPatternHasChapterIdentifier(string pattern)
        {
            return _patternHasChapterIdentifierCache.Get(pattern, () =>
            {
                if (VolumeChapterPatternRegex.IsMatch(pattern))
                {
                    return true;
                }

                if (AbsoluteChapterPatternRegex.IsMatch(pattern))
                {
                    return true;
                }

                if (ReleaseDateRegex.IsMatch(pattern))
                {
                    return true;
                }

                return false;
            });
        }

        private List<string> GetChapterTitles(List<Work> chapters)
        {
            string TrimmedTitle(Work chapter) => (chapter.Title ?? string.Empty).TrimEnd(ChapterTitleTrimCharacters);

            if (chapters.Count == 1)
            {
                return new List<string>
                       {
                           TrimmedTitle(chapters.First())
                       };
            }

            var titles = chapters.Select(TrimmedTitle)
                                 .Select(CleanupChapterTitle)
                                 .Distinct()
                                 .ToList();

            if (titles.All(t => t.IsNullOrWhiteSpace()))
            {
                titles = chapters.Select(TrimmedTitle)
                                 .Distinct()
                                 .ToList();
            }

            return titles;
        }

        private string GetChapterTitle(List<string> titles, string separator, int maxLength, string formatter)
        {
            var maxFormatterLength = GetMaxLengthFromFormatter(formatter);

            if (maxFormatterLength > 0)
            {
                maxLength = Math.Min(maxLength, maxFormatterLength);
            }

            separator = $" {separator.Trim()} ";

            var joined = string.Join(separator, titles);

            if (joined.GetByteCount() <= maxLength)
            {
                return joined;
            }

            var firstTitle = titles.First();
            var firstTitleLength = firstTitle.GetByteCount();

            if (titles.Count >= 2)
            {
                var lastTitle = titles.Last();
                var lastTitleLength = lastTitle.GetByteCount();
                if (firstTitleLength + lastTitleLength + 3 <= maxLength)
                {
                    return $"{firstTitle.TrimEnd(' ', '.')}{{ellipsis}}{lastTitle}";
                }
            }

            if (titles.Count > 1 && firstTitleLength + 3 <= maxLength)
            {
                return $"{firstTitle.TrimEnd(' ', '.')}{{ellipsis}}";
            }

            if (titles.Count == 1 && firstTitleLength <= maxLength)
            {
                return firstTitle;
            }

            return $"{firstTitle.Truncate(maxLength - 3).TrimEnd(' ', '.')}{{ellipsis}}";
        }

        private string CleanupChapterTitle(string title)
        {
            // this will remove (1),(2) from the end of multi part chapters.
            return MultiPartCleanupRegex.Replace(title, string.Empty).Trim();
        }

        private string GetQualityProper(Series series, QualityModel quality)
        {
            if (quality.Revision.Version > 1)
            {
                if (series.Ordering == Order.Sequential)
                {
                    return "v" + quality.Revision.Version;
                }

                return "Proper";
            }

            return string.Empty;
        }

        private string GetQualityReal(Series series, QualityModel quality)
        {
            if (quality.Revision.Real > 0)
            {
                return "REAL";
            }

            return string.Empty;
        }

        private string GetOriginalTitle(WorkFile workFile, bool useCurrentFilenameAsFallback)
        {
            if (workFile.SceneName.IsNullOrWhiteSpace())
            {
                return CleanFileName(GetOriginalFileName(workFile, useCurrentFilenameAsFallback));
            }

            return CleanFileName(workFile.SceneName);
        }

        private string GetOriginalFileName(WorkFile workFile, bool useCurrentFilenameAsFallback)
        {
            if (!useCurrentFilenameAsFallback)
            {
                return string.Empty;
            }

            var path = workFile.RelativePath.IsNullOrWhiteSpace()
                ? workFile.Path
                : workFile.RelativePath;

            if (path.IsNullOrWhiteSpace())
            {
                return string.Empty;
            }

            var fileName = Path.GetFileName(path);
            var extension = Path.GetExtension(path);

            if (extension.IsNotNullOrWhiteSpace() && MediaFileExtensions.Extensions.Contains(extension))
            {
                return fileName[..^extension.Length];
            }

            return fileName;
        }

        private int GetLengthWithoutChapterTitle(string pattern, NamingConfig namingConfig)
        {
            var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);
            tokenHandlers["{Chapter Title}"] = m => string.Empty;
            tokenHandlers["{Chapter CleanTitle}"] = m => string.Empty;
            tokenHandlers["{ellipsis}"] = m => "...";

            var result = ReplaceTokens(pattern, tokenHandlers, namingConfig);

            return result.GetByteCount();
        }

        private string ReplaceReservedDeviceNames(string input)
        {
            // Replace reserved windows device names with an alternative
            return ReservedDeviceNamesRegex.Replace(input, match => match.Value.Replace(".", "_"));
        }

        private static string CleanFileName(string name, NamingConfig namingConfig)
        {
            var result = name;

            if (namingConfig.ReplaceIllegalCharacters)
            {
                // Smart replaces a colon followed by a space with space dash space for a better appearance
                if (namingConfig.ColonReplacementFormat == ColonReplacementFormat.Smart)
                {
                    result = result.Replace(": ", " - ");
                    result = result.Replace(":", "-");
                }
                else
                {
                    var replacement = string.Empty;

                    switch (namingConfig.ColonReplacementFormat)
                    {
                        case ColonReplacementFormat.Dash:
                            replacement = "-";
                            break;
                        case ColonReplacementFormat.SpaceDash:
                            replacement = " -";
                            break;
                        case ColonReplacementFormat.SpaceDashSpace:
                            replacement = " - ";
                            break;
                        case ColonReplacementFormat.Custom:
                            replacement = namingConfig.CustomColonReplacementFormat;
                            break;
                    }

                    result = result.Replace(":", replacement);
                }
            }
            else
            {
                result = result.Replace(":", string.Empty);
            }

            for (var i = 0; i < BadCharacters.Length; i++)
            {
                result = result.Replace(BadCharacters[i], namingConfig.ReplaceIllegalCharacters ? GoodCharacters[i] : string.Empty);
            }

            return result.TrimStart(' ', '.').TrimEnd(' ');
        }

        private string Truncate(string input, string formatter)
        {
            if (input.IsNullOrWhiteSpace())
            {
                return string.Empty;
            }

            var maxLength = GetMaxLengthFromFormatter(formatter);

            if (maxLength == 0 || input.Length <= Math.Abs(maxLength))
            {
                return input;
            }

            if (maxLength < 0)
            {
                return $"{{ellipsis}}{input.Reverse().Truncate(Math.Abs(maxLength) - 3).TrimEnd(' ', '.').Reverse()}";
            }

            return $"{input.Truncate(maxLength - 3).TrimEnd(' ', '.')}{{ellipsis}}";
        }

        private int GetMaxLengthFromFormatter(string formatter)
        {
            int.TryParse(formatter, out var maxCustomLength);

            return maxCustomLength;
        }
    }

    internal sealed class TokenMatch
    {
        public Match RegexMatch { get; set; }
        public string Prefix { get; set; }
        public string Separator { get; set; }
        public string Suffix { get; set; }
        public string Token { get; set; }
        public string CustomFormat { get; set; }

        public string DefaultValue(string defaultValue)
        {
            if (string.IsNullOrEmpty(Prefix) && string.IsNullOrEmpty(Suffix))
            {
                return defaultValue;
            }
            else
            {
                return string.Empty;
            }
        }
    }

    public enum MultiChapterStyle
    {
        Extend = 0,
        Duplicate = 1,
        Repeat = 2,
        Scene = 3,
        Range = 4,
        PrefixedRange = 5
    }

    public enum ColonReplacementFormat
    {
        Delete = 0,
        Dash = 1,
        SpaceDash = 2,
        SpaceDashSpace = 3,
        Smart = 4,
        Custom = 5
    }
}
