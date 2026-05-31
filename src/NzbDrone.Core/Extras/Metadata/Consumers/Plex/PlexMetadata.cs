using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Plex
{
    public class PlexMetadata : MetadataBase<PlexMetadataSettings>
    {
        private readonly IWorkService _workService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IExternalLinkService _externalLinkService;

        public PlexMetadata(IWorkService workService, IMediaFileService mediaFileService, IExternalLinkService externalLinkService)
        {
            _workService = workService;
            _mediaFileService = mediaFileService;
            _externalLinkService = externalLinkService;
        }

        public override string Name => "Plex";

        public override MetadataFile FindMetadataFile(Series series, string path)
        {
            var filename = Path.GetFileName(path);

            if (filename == null)
            {
                return null;
            }

            var relativePath = series.Path.GetRelativePath(path);

            if (relativePath == ".plexmatch")
            {
                return new MetadataFile
                {
                    SeriesId = series.Id,
                    Consumer = GetType().Name,
                    RelativePath = series.Path.GetRelativePath(path),
                    Type = MetadataType.SeriesMetadata
                };
            }

            return null;
        }

        public override MetadataFileResult SeriesMetadata(Series series, SeriesMetadataReason reason)
        {
            if (!Settings.SeriesPlexMatchFile)
            {
                return null;
            }

            var content = new StringBuilder();

            content.AppendLine($"Title: {series.Title}");
            content.AppendLine($"Year: {series.Year}");
            content.AppendLine($"BakaId: {series.BakaId}");
            content.AppendLine($"ImdbId: {_externalLinkService.FindBySeriesIdAndName(series.Id, "IMDb")?.ExternalId}");

            if (Settings.ChapterMappings)
            {
                var workFiles = _mediaFileService.GetFilesBySeries(series.Id);

                foreach (var workFile in workFiles)
                {
                    var chaptersInFile = workFile.Works.Value;
                    var chapterFormat = $"S{workFile.VolumeNumber:00}{string.Join("-", chaptersInFile.Select(e => $"E{e.Number:00.##}"))}";

                    if (workFile.VolumeNumber == 0)
                    {
                        chapterFormat = $"SP{chaptersInFile.First().Number:00.##}";
                    }

                    content.AppendLine($"Chapter: {chapterFormat}: {workFile.RelativePath}");
                }
            }

            return new MetadataFileResult(".plexmatch", content.ToString());
        }

        public override MetadataFileResult ChapterMetadata(Series series, WorkFile workFile)
        {
            return null;
        }

        public override List<ImageFileResult> SeriesImages(Series series)
        {
            return new List<ImageFileResult>();
        }

        public override List<ImageFileResult> VolumeImages(Series series, Work volume)
        {
            return new List<ImageFileResult>();
        }

        public override List<ImageFileResult> ChapterImages(Series series, WorkFile workFile)
        {
            return new List<ImageFileResult>();
        }
    }
}
