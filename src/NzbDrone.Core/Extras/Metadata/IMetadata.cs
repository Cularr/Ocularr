using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Extras.Metadata
{
    public interface IMetadata : IProvider
    {
        string GetFilenameAfterMove(Series series, ChapterFile chapterFile, MetadataFile metadataFile);
        MetadataFile FindMetadataFile(Series series, string path);
        MetadataFileResult SeriesMetadata(Series series, SeriesMetadataReason reason);
        MetadataFileResult ChapterMetadata(Series series, ChapterFile chapterFile);
        List<ImageFileResult> SeriesImages(Series series);
        List<ImageFileResult> VolumeImages(Series series, Volume volume);
        List<ImageFileResult> ChapterImages(Series series, ChapterFile chapterFile);
    }

    public enum SeriesMetadataReason
    {
        Scan,
        ChapterFolderCreated,
        ChaptersImported
    }
}
