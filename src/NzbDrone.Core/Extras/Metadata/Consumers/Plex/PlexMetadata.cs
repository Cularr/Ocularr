using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Plex
{
    public class PlexMetadata : MetadataBase<PlexMetadataSettings>
    {
        private readonly IChapterService _chapterService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IExternalLinkService _externalLinkService;

        public PlexMetadata(IChapterService chapterService, IMediaFileService mediaFileService, IExternalLinkService externalLinkService)
        {
            _chapterService = chapterService;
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
                var chapters = _chapterService.GetChapterBySeries(series.Id);
                var chapterFiles = _mediaFileService.GetFilesBySeries(series.Id);

                foreach (var chapterFile in chapterFiles)
                {
                    var chaptersInFile = chapters.Where(e => e.ChapterFileId == chapterFile.Id);
                    var chapterFormat = $"S{chapterFile.VolumeNumber:00}{string.Join("-", chaptersInFile.Select(e => $"E{e.ChapterNumber:00}"))}";

                    if (chapterFile.VolumeNumber == 0)
                    {
                        chapterFormat = $"SP{chaptersInFile.First().ChapterNumber:00}";
                    }

                    content.AppendLine($"Chapter: {chapterFormat}: {chapterFile.RelativePath}");
                }
            }

            return new MetadataFileResult(".plexmatch", content.ToString());
        }

        public override MetadataFileResult ChapterMetadata(Series series, ChapterFile chapterFile)
        {
            return null;
        }

        public override List<ImageFileResult> SeriesImages(Series series)
        {
            return new List<ImageFileResult>();
        }

        public override List<ImageFileResult> VolumeImages(Series series, Volume volume)
        {
            return new List<ImageFileResult>();
        }

        public override List<ImageFileResult> ChapterImages(Series series, ChapterFile chapterFile)
        {
            return new List<ImageFileResult>();
        }
    }
}
