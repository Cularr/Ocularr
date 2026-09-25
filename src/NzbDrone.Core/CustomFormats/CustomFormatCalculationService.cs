using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Comic;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.CustomFormats
{
    public interface ICustomFormatCalculationService
    {
        List<CustomFormat> ParseCustomFormat(RemoteChapter remoteChapter, long size);
        List<CustomFormat> ParseCustomFormat(ChapterFile chapterFile, Series series);
        List<CustomFormat> ParseCustomFormat(ChapterFile chapterFile);
        List<CustomFormat> ParseCustomFormat(Blocklist blocklist, Series series);
        List<CustomFormat> ParseCustomFormat(ChapterHistory history, Series series);
        List<CustomFormat> ParseCustomFormat(LocalChapter localChapter, string fileName);
    }

    public class CustomFormatCalculationService : ICustomFormatCalculationService
    {
        private readonly ICustomFormatService _formatService;
        private readonly Logger _logger;

        public CustomFormatCalculationService(ICustomFormatService formatService, Logger logger)
        {
            _formatService = formatService;
            _logger = logger;
        }

        public List<CustomFormat> ParseCustomFormat(RemoteChapter remoteChapter, long size)
        {
            var input = new CustomFormatInput
            {
                ChapterInfo = remoteChapter.ParsedChapterInfo,
                Series = remoteChapter.Series,
                Size = size,
                Languages = remoteChapter.Languages,
                IndexerFlags = remoteChapter.Release?.IndexerFlags ?? 0,
                ReleaseType = remoteChapter.ParsedChapterInfo.ReleaseType
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(ChapterFile chapterFile, Series series)
        {
            return ParseCustomFormat(chapterFile, series, _formatService.All());
        }

        public List<CustomFormat> ParseCustomFormat(ChapterFile chapterFile)
        {
            return ParseCustomFormat(chapterFile, chapterFile.Series.Value, _formatService.All());
        }

        public List<CustomFormat> ParseCustomFormat(Blocklist blocklist, Series series)
        {
            var parsed = Parser.Parser.ParseTitle(blocklist.SourceTitle);

            var chapterInfo = new ParsedChapterInfo
            {
                SeriesTitle = series.Title,
                ReleaseTitle = parsed?.ReleaseTitle ?? blocklist.SourceTitle,
                Quality = blocklist.Quality,
                Languages = blocklist.Languages,
                ReleaseGroup = parsed?.ReleaseGroup
            };

            var input = new CustomFormatInput
            {
                ChapterInfo = chapterInfo,
                Series = series,
                Size = blocklist.Size ?? 0,
                Languages = blocklist.Languages,
                IndexerFlags = blocklist.IndexerFlags,
                ReleaseType = blocklist.ReleaseType
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(ChapterHistory history, Series series)
        {
            var parsed = Parser.Parser.ParseTitle(history.SourceTitle);

            long.TryParse(history.Data.GetValueOrDefault("size"), out var size);
            Enum.TryParse(history.Data.GetValueOrDefault("indexerFlags"), true, out IndexerFlags indexerFlags);
            Enum.TryParse(history.Data.GetValueOrDefault("releaseType"), out ReleaseType releaseType);

            var chapterInfo = new ParsedChapterInfo
            {
                SeriesTitle = series.Title,
                ReleaseTitle = parsed?.ReleaseTitle ?? history.SourceTitle,
                Quality = history.Quality,
                Languages = history.Languages,
                ReleaseGroup = parsed?.ReleaseGroup,
            };

            var input = new CustomFormatInput
            {
                ChapterInfo = chapterInfo,
                Series = series,
                Size = size,
                Languages = history.Languages,
                IndexerFlags = indexerFlags,
                ReleaseType = releaseType
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(LocalChapter localChapter, string fileName)
        {
            var chapterInfo = new ParsedChapterInfo
            {
                SeriesTitle = localChapter.Series.Title,
                ReleaseTitle = localChapter.SceneName.IsNotNullOrWhiteSpace() ? localChapter.SceneName : Path.GetFileName(localChapter.Path),
                Quality = localChapter.Quality,
                Languages = localChapter.Languages,
                ReleaseGroup = localChapter.ReleaseGroup
            };

            var input = new CustomFormatInput
            {
                ChapterInfo = chapterInfo,
                Series = localChapter.Series,
                Size = localChapter.Size,
                Languages = localChapter.Languages,
                IndexerFlags = localChapter.IndexerFlags,
                ReleaseType = localChapter.ReleaseType,
                Filename = fileName
            };

            return ParseCustomFormat(input);
        }

        private List<CustomFormat> ParseCustomFormat(CustomFormatInput input)
        {
            return ParseCustomFormat(input, _formatService.All());
        }

        private static List<CustomFormat> ParseCustomFormat(CustomFormatInput input, List<CustomFormat> allCustomFormats)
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

        private List<CustomFormat> ParseCustomFormat(ChapterFile chapterFile, Series series, List<CustomFormat> allCustomFormats)
        {
            var releaseTitle = string.Empty;

            if (chapterFile.SceneName.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using scene name for release title: {0}", chapterFile.SceneName);
                releaseTitle = chapterFile.SceneName;
            }
            else if (chapterFile.OriginalFilePath.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using original file path for release title: {0}", Path.GetFileName(chapterFile.OriginalFilePath));
                releaseTitle = Path.GetFileName(chapterFile.OriginalFilePath);
            }
            else if (chapterFile.RelativePath.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using relative path for release title: {0}", Path.GetFileName(chapterFile.RelativePath));
                releaseTitle = Path.GetFileName(chapterFile.RelativePath);
            }

            var chapterInfo = new ParsedChapterInfo
            {
                SeriesTitle = series.Title,
                ReleaseTitle = releaseTitle,
                Quality = chapterFile.Quality,
                Languages = chapterFile.Languages,
                ReleaseGroup = chapterFile.ReleaseGroup,
            };

            var input = new CustomFormatInput
            {
                ChapterInfo = chapterInfo,
                Series = series,
                Size = chapterFile.Size,
                Languages = chapterFile.Languages,
                IndexerFlags = chapterFile.IndexerFlags,
                ReleaseType = chapterFile.ReleaseType,
                Filename = Path.GetFileName(chapterFile.RelativePath),
            };

            return ParseCustomFormat(input, allCustomFormats);
        }
    }
}
