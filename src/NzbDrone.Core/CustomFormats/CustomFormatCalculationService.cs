using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Comic;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.CustomFormats
{
    public interface ICustomFormatCalculationService
    {
        List<CustomFormat> ParseCustomFormat(RemoteWork remoteWork, long size);
        List<CustomFormat> ParseCustomFormat(RemoteWork remoteWork, long size, Series series);
        List<CustomFormat> ParseCustomFormat(WorkFile workFile, Series series);
        List<CustomFormat> ParseCustomFormat(WorkFile workFile);
        List<CustomFormat> ParseCustomFormat(Blocklist blocklist, Series series);
        List<CustomFormat> ParseCustomFormat(WorkHistory history, Series series);
        List<CustomFormat> ParseCustomFormat(LocalWork localWork, string fileName);
    }

    public class CustomFormatCalculationService : ICustomFormatCalculationService
    {
        private readonly ICustomFormatService _formatService;
        private readonly IEditionReleaseGroupService _editionReleaseGroupService;
        private readonly IWorkEditionService _workEditionService;
        private readonly Logger _logger;

        public CustomFormatCalculationService(ICustomFormatService formatService, IEditionReleaseGroupService editionReleaseGroupService, IWorkEditionService workEditionService, Logger logger)
        {
            _formatService = formatService;
            _editionReleaseGroupService = editionReleaseGroupService;
            _workEditionService = workEditionService;
            _logger = logger;
        }

        public List<CustomFormat> ParseCustomFormat(RemoteWork remoteWork, long size)
        {
            return ParseCustomFormat(remoteWork, size, remoteWork.Series);
        }

        public List<CustomFormat> ParseCustomFormat(RemoteWork remoteWork, long size, Series series)
        {
            var input = new CustomFormatInput
            {
                ChapterInfo = remoteWork.ParsedWorkInfo,
                Series = series,
                Size = size,
                Languages = remoteWork.Languages,
                IndexerFlags = remoteWork.Release?.IndexerFlags ?? 0,
                ReleaseType = remoteWork.ParsedWorkInfo.ReleaseType,
                EditionLanguage = GetEditionLanguage(series, () => remoteWork.Works?.Select(w => w.Id)),
                EditionReleaseGroup = GetEditionReleaseGroup(series, () => remoteWork.Works?.Select(w => w.Id))
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(WorkFile workFile, Series series)
        {
            return ParseCustomFormat(workFile, series, _formatService.All());
        }

        public List<CustomFormat> ParseCustomFormat(WorkFile workFile)
        {
            return ParseCustomFormat(workFile, workFile.Series.Value, _formatService.All());
        }

        public List<CustomFormat> ParseCustomFormat(Blocklist blocklist, Series series)
        {
            var parsed = Parser.Parser.ParseTitle(blocklist.SourceTitle);

            var chapterInfo = new ParsedWorkInfo
            {
                SeriesTitle = series.Title,
                ReleaseTitle = parsed?.ReleaseTitle ?? blocklist.SourceTitle,
                Quality = blocklist.Quality,
                Languages = blocklist.Languages,
                ReleaseGroup = parsed?.ReleaseGroup,
                ColoredEdition = Parser.Parser.IsColoredEdition(blocklist.SourceTitle),
                TranslationType = Parser.TranslationParser.ParseTranslationType(blocklist.SourceTitle),
                Upscaled = Parser.UpscaleParser.IsUpscaled(blocklist.SourceTitle),
                Webtoon = Parser.WebtoonParser.IsWebtoon(blocklist.SourceTitle),
                CoverToCover = Parser.CoverToCoverParser.IsCoverToCover(blocklist.SourceTitle),
                Edited = Parser.EditedParser.IsEdited(blocklist.SourceTitle)
            };

            var input = new CustomFormatInput
            {
                ChapterInfo = chapterInfo,
                Series = series,
                Size = blocklist.Size ?? 0,
                Languages = blocklist.Languages,
                IndexerFlags = blocklist.IndexerFlags,
                ReleaseType = blocklist.ReleaseType,
                EditionLanguage = GetEditionLanguage(series, () => blocklist.WorkIds),
                EditionReleaseGroup = GetEditionReleaseGroup(series, () => blocklist.WorkIds)
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(WorkHistory history, Series series)
        {
            var parsed = Parser.Parser.ParseTitle(history.SourceTitle);

            long.TryParse(history.Data.GetValueOrDefault("size"), out var size);
            Enum.TryParse(history.Data.GetValueOrDefault("indexerFlags"), true, out IndexerFlags indexerFlags);
            Enum.TryParse(history.Data.GetValueOrDefault("releaseType"), out ReleaseType releaseType);

            var chapterInfo = new ParsedWorkInfo
            {
                SeriesTitle = series.Title,
                ReleaseTitle = parsed?.ReleaseTitle ?? history.SourceTitle,
                Quality = history.Quality,
                Languages = history.Languages,
                ReleaseGroup = parsed?.ReleaseGroup,
                ColoredEdition = Parser.Parser.IsColoredEdition(history.SourceTitle),
                TranslationType = Parser.TranslationParser.ParseTranslationType(history.SourceTitle),
                Upscaled = Parser.UpscaleParser.IsUpscaled(history.SourceTitle),
                Webtoon = Parser.WebtoonParser.IsWebtoon(history.SourceTitle),
                CoverToCover = Parser.CoverToCoverParser.IsCoverToCover(history.SourceTitle),
                Edited = Parser.EditedParser.IsEdited(history.SourceTitle)
            };

            var input = new CustomFormatInput
            {
                ChapterInfo = chapterInfo,
                Series = series,
                Size = size,
                Languages = history.Languages,
                IndexerFlags = indexerFlags,
                ReleaseType = releaseType,
                EditionLanguage = GetEditionLanguage(series, () => [history.WorkId]),
                EditionReleaseGroup = GetEditionReleaseGroup(series, () => [history.WorkId])
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(LocalWork localWork, string fileName)
        {
            var releaseTitle = localWork.SceneName.IsNotNullOrWhiteSpace() ? localWork.SceneName : Path.GetFileName(localWork.Path);

            var chapterInfo = new ParsedWorkInfo
            {
                SeriesTitle = localWork.Series.Title,
                ReleaseTitle = releaseTitle,
                Quality = localWork.Quality,
                Languages = localWork.Languages,
                ReleaseGroup = localWork.ReleaseGroup,
                ColoredEdition = Parser.Parser.IsColoredEdition(releaseTitle),
                TranslationType = Parser.TranslationParser.ParseTranslationType(releaseTitle),
                Upscaled = Parser.UpscaleParser.IsUpscaled(releaseTitle) || Parser.UpscaleParser.HasUpscaleMarker(localWork),
                Webtoon = Parser.WebtoonParser.IsWebtoon(releaseTitle) || Parser.WebtoonParser.HasWebtoonMarker(localWork),
                CoverToCover = Parser.CoverToCoverParser.IsCoverToCover(releaseTitle) || Parser.CoverToCoverParser.HasCoverToCoverMarker(localWork),
                Edited = Parser.EditedParser.IsEdited(releaseTitle) || Parser.EditedParser.HasEditedMarker(localWork)
            };

            var input = new CustomFormatInput
            {
                ChapterInfo = chapterInfo,
                Series = localWork.Series,
                Size = localWork.Size,
                Languages = localWork.Languages,
                IndexerFlags = localWork.IndexerFlags,
                ReleaseType = localWork.ReleaseType,
                Filename = fileName,
                ColorProfile = localWork.MediaInfo?.ColorProfile ?? ComicColorProfile.Unknown,
                TranslationType = localWork.MediaInfo?.TranslationType ?? TranslationType.Unknown,
                IsUpscaled = localWork.MediaInfo?.IsUpscaled ?? false,
                IsWebtoon = GetMeasuredWebtoon(localWork.MediaInfo),
                IsCoverToCover = localWork.MediaInfo?.IsCoverToCover ?? false,
                EditionLanguage = GetEditionLanguage(localWork.Series, () => localWork.Works?.Select(w => w.Id)),
                EditionReleaseGroup = GetEditionReleaseGroup(localWork.Series, () => localWork.Works?.Select(w => w.Id))
            };

            return ParseCustomFormat(input);
        }

        private List<CustomFormat> ParseCustomFormat(CustomFormatInput input)
        {
            return ParseCustomFormat(input, _formatService.All());
        }

        private List<CustomFormat> ParseCustomFormat(CustomFormatInput input, List<CustomFormat> allCustomFormats)
        {
            var matches = new List<CustomFormat>();

            foreach (var customFormat in allCustomFormats)
            {
                var specificationMatches = customFormat.Specifications
                    .GroupBy(t => t.GetType())
                    .Select(g => new SpecificationMatchesGroup
                    {
                        Matches = g.ToDictionary(t => t, t => t.IsSatisfiedBy(input))
                    })
                    .ToList();

                if (specificationMatches.All(x => x.DidMatch))
                {
                    matches.Add(customFormat);
                }
            }

            return matches.OrderBy(x => x.Name).ToList();
        }

        private List<CustomFormat> ParseCustomFormat(WorkFile workFile, Series series, List<CustomFormat> allCustomFormats)
        {
            var releaseTitle = string.Empty;

            if (workFile.SceneName.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using scene name for release title: {0}", workFile.SceneName);
                releaseTitle = workFile.SceneName;
            }
            else if (workFile.OriginalFilePath.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using original file path for release title: {0}", Path.GetFileName(workFile.OriginalFilePath));
                releaseTitle = Path.GetFileName(workFile.OriginalFilePath);
            }
            else if (workFile.RelativePath.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using relative path for release title: {0}", Path.GetFileName(workFile.RelativePath));
                releaseTitle = Path.GetFileName(workFile.RelativePath);
            }

            var chapterInfo = new ParsedWorkInfo
            {
                SeriesTitle = series.Title,
                ReleaseTitle = releaseTitle,
                Quality = workFile.Quality,
                Languages = workFile.Languages,
                ReleaseGroup = workFile.ReleaseGroup,
                ColoredEdition = Parser.Parser.IsColoredEdition(releaseTitle),
                TranslationType = Parser.TranslationParser.ParseTranslationType(releaseTitle),
                Upscaled = Parser.UpscaleParser.IsUpscaled(releaseTitle) || Parser.UpscaleParser.IsUpscaled(workFile.OriginalFilePath),
                Webtoon = Parser.WebtoonParser.IsWebtoon(releaseTitle) || Parser.WebtoonParser.IsWebtoon(workFile.OriginalFilePath),
                CoverToCover = Parser.CoverToCoverParser.IsCoverToCover(releaseTitle) || Parser.CoverToCoverParser.IsCoverToCover(workFile.OriginalFilePath),
                Edited = Parser.EditedParser.IsEdited(releaseTitle) || Parser.EditedParser.IsEdited(workFile.OriginalFilePath)
            };

            var input = new CustomFormatInput
            {
                ChapterInfo = chapterInfo,
                Series = series,
                Size = workFile.Size,
                Languages = workFile.Languages,
                IndexerFlags = workFile.IndexerFlags,
                ReleaseType = workFile.ReleaseType,
                Filename = Path.GetFileName(workFile.RelativePath),
                ColorProfile = workFile.MediaInfo?.ColorProfile ?? ComicColorProfile.Unknown,
                TranslationType = workFile.MediaInfo?.TranslationType ?? TranslationType.Unknown,
                IsUpscaled = workFile.MediaInfo?.IsUpscaled ?? false,
                IsWebtoon = GetMeasuredWebtoon(workFile.MediaInfo),
                IsCoverToCover = workFile.MediaInfo?.IsCoverToCover ?? false,
                EditionLanguage = GetEditionLanguage(series, () => workFile.Works?.Value?.Select(w => w.Id)),
                EditionReleaseGroup = GetEditionReleaseGroup(series, () => workFile.Works?.Value?.Select(w => w.Id))
            };

            return ParseCustomFormat(input, allCustomFormats);
        }

        private Lazy<Language> GetEditionLanguage(Series series, Func<IEnumerable<int>> workIds)
        {
            return new Lazy<Language>(() => series == null ? null : _workEditionService.GetEditionLanguage(series, workIds() ?? []));
        }

        private Func<EditionReleaseGroupMode, string> GetEditionReleaseGroup(Series series, Func<IEnumerable<int>> workIds)
        {
            return mode => series == null ? null : _editionReleaseGroupService.GetReleaseGroup(series, workIds() ?? [], mode);
        }

        private static bool? GetMeasuredWebtoon(ComicMediaInfoModel mediaInfo)
        {
            return mediaInfo is { ImageWidth: > 0, ImageHeight: > 0 } ? mediaInfo.IsWebtoon : null;
        }
    }
}
