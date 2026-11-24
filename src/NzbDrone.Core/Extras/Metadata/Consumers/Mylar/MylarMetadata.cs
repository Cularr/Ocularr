using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Mylar
{
    public class MylarMetadata : MetadataBase<MylarMetadataSettings>
    {
        private const string SeriesJson = "series.json";
        private const string Poster = "poster";

        private readonly IMapCoversToLocal _mediaCoverService;
        private readonly IWorkService _workService;
        private readonly IMarkdownTextConverter _markdownTextConverter;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public MylarMetadata(IMapCoversToLocal mediaCoverService, IWorkService workService, IMarkdownTextConverter markdownTextConverter, IDiskProvider diskProvider, Logger logger)
        {
            _diskProvider = diskProvider;
            _markdownTextConverter = markdownTextConverter;
            _mediaCoverService = mediaCoverService;
            _workService = workService;
            _logger = logger;
        }

        private static readonly HashSet<string> ImageExtensions = new() { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        public override string Name => "Komga (Mylar series.json)";

        public override MetadataFile FindMetadataFile(Series series, string path)
        {
            var relativePath = series.Path.GetRelativePath(path);
            var metadata = new MetadataFile
            {
                SeriesId = series.Id,
                Consumer = GetType().Name,
                RelativePath = relativePath
            };

            if (IsVolumeCover(path))
            {
                metadata.Type = MetadataType.ChapterImage;
                return metadata;
            }

            if (Path.GetDirectoryName(relativePath).IsNotNullOrWhiteSpace())
            {
                return null;
            }

            if (relativePath.Equals(SeriesJson, StringComparison.OrdinalIgnoreCase))
            {
                metadata.Type = MetadataType.SeriesMetadata;
                return metadata;
            }

            if (Path.GetFileNameWithoutExtension(relativePath).Equals(Poster, StringComparison.OrdinalIgnoreCase))
            {
                metadata.Type = MetadataType.SeriesImage;
                return metadata;
            }

            return null;
        }

        public override MetadataFileResult SeriesMetadata(Series series, SeriesMetadataReason reason)
        {
            if (!Settings.SeriesMetadata)
            {
                return null;
            }

            _logger.Debug("Generating {0} for: {1}", SeriesJson, series.Title);

            var posterUrl = series.Images?.FirstOrDefault(i => i.CoverType == MediaCoverTypes.Poster)?.RemoteUrl ?? string.Empty;

            var resource = new MylarSeriesResource
            {
                Version = "1.0.2",
                Metadata = new MylarSeriesMetadataResource
                {
                    Type = "comicSeries",
                    Publisher = series.GetMainPublisher() ?? string.Empty,
                    Name = series.Title,
                    Year = series.Year,
                    DescriptionText = Regex.Replace(_markdownTextConverter.ToPlainText(series.Overview) ?? string.Empty, @"\s+", " ").Trim(),
                    DescriptionFormatted = series.Overview,
                    BookType = "Print",
                    AgeRating = SeriesContentRating.ToMylarAgeRating(series.ContentRating),
                    ComicImage = posterUrl,
                    LegacyComicImage = posterUrl,
                    TotalIssues = GetTotalIssues(series),
                    PublicationRun = GetPublicationRun(series),
                    Status = series.Status is SeriesStatusType.Completed or SeriesStatusType.Cancelled ? "Ended" : "Continuing"
                }
            };

            return new MetadataFileResult(SeriesJson, JsonConvert.SerializeObject(resource, Formatting.Indented));
        }

        public override MetadataFileResult ChapterMetadata(Series series, WorkFile workFile)
        {
            return null;
        }

        public override List<ImageFileResult> SeriesImages(Series series)
        {
            if (!Settings.SeriesImages || series.Images?.Any(i => i.CoverType == MediaCoverTypes.Poster) != true)
            {
                return new List<ImageFileResult>();
            }

            var source = _mediaCoverService.GetCoverPath(series.Id, MediaCoverTypes.Poster);

            return new List<ImageFileResult> { new(Poster + Path.GetExtension(source), source) };
        }

        public override List<ImageFileResult> VolumeImages(Series series, Work volume)
        {
            return new List<ImageFileResult>();
        }

        public override List<ImageFileResult> ChapterImages(Series series, WorkFile workFile)
        {
            var works = workFile.Works?.Value;

            if (!Settings.VolumeCovers || !workFile.IsVolumeFile())
            {
                return new List<ImageFileResult>();
            }

            var url = works.OrderBy(w => w.VolumeNumber).First().Images?.FirstOrDefault(i => i.CoverType == MediaCoverTypes.Poster)?.RemoteUrl;

            if (url.IsNullOrWhiteSpace() || _diskProvider.FolderExists(Path.Combine(series.Path, workFile.RelativePath)))
            {
                return new List<ImageFileResult>();
            }

            return new List<ImageFileResult> { new(Path.ChangeExtension(workFile.RelativePath, GetImageExtension(url)), url) };
        }

        private static string GetImageExtension(string url)
        {
            var extension = Uri.TryCreate(url, UriKind.Absolute, out var uri) ? Path.GetExtension(uri.AbsolutePath).ToLowerInvariant() : null;

            return ImageExtensions.Contains(extension) ? extension : ".jpg";
        }

        private bool IsVolumeCover(string path)
        {
            if (!ImageExtensions.Contains(Path.GetExtension(path).ToLowerInvariant()))
            {
                return false;
            }

            var bookPath = Path.ChangeExtension(path, null);

            return _diskProvider.GetFiles(Path.GetDirectoryName(path), false)
                                .Any(f => MediaFileExtensions.Extensions.Contains(Path.GetExtension(f)) && Path.ChangeExtension(f, null).PathEquals(bookPath));
        }

        private int GetTotalIssues(Series series)
        {
            var mainWorks = _workService.GetSeriesWorks(series.Id).Works
                                        .Where(w => w.InEdition && w.CountType == WorkCountType.Main)
                                        .ToList();

            var volumes = mainWorks.Count(w => w.Kind == WorkKind.Volume);

            return volumes > 0 ? volumes : mainWorks.Count(w => w.Kind is WorkKind.Chapter or WorkKind.Magazine);
        }

        private static string GetPublicationRun(Series series)
        {
            var end = series.Status is SeriesStatusType.Completed or SeriesStatusType.Cancelled && series.LastReleased.HasValue
                ? series.LastReleased.Value.Year.ToString()
                : "Present";

            return series.Year > 0 ? $"{series.Year} - {end}" : end;
        }
    }
}
