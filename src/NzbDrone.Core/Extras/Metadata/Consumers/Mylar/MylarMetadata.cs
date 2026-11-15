using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using NLog;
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
        private readonly Logger _logger;

        public MylarMetadata(IMapCoversToLocal mediaCoverService, IWorkService workService, Logger logger)
        {
            _mediaCoverService = mediaCoverService;
            _workService = workService;
            _logger = logger;
        }

        public override string Name => "Komga (Mylar series.json)";

        public override MetadataFile FindMetadataFile(Series series, string path)
        {
            var relativePath = series.Path.GetRelativePath(path);

            if (Path.GetDirectoryName(relativePath).IsNotNullOrWhiteSpace())
            {
                return null;
            }

            var metadata = new MetadataFile
            {
                SeriesId = series.Id,
                Consumer = GetType().Name,
                RelativePath = relativePath
            };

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
                    Publisher = series.Publishers?.FirstOrDefault() ?? string.Empty,
                    Name = series.Title,
                    Year = series.Year,
                    DescriptionText = series.Overview.IsNullOrWhiteSpace() ? string.Empty : Regex.Replace(series.Overview, @"\s+", " ").Trim(),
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
            return new List<ImageFileResult>();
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
