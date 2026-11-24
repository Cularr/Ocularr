using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Extras.Metadata
{
    public interface IMetadata : IProvider
    {
        string GetFilenameAfterMove(Series series, WorkFile workFile, MetadataFile metadataFile);
        MetadataFile FindMetadataFile(Series series, string path);
        MetadataFileResult SeriesMetadata(Series series, SeriesMetadataReason reason);
        MetadataFileResult ChapterMetadata(Series series, WorkFile workFile);
        List<ImageFileResult> SeriesImages(Series series);
        List<ImageFileResult> VolumeImages(Series series, Work volume);
        List<ImageFileResult> ChapterImages(Series series, WorkFile workFile);
        ComicTag ChapterTags(Series series, WorkFile workFile, ComicTag tag);
    }

    public enum SeriesMetadataReason
    {
        Scan,
        ChapterFolderCreated,
        ChaptersImported
    }
}
