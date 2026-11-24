using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Extras.Metadata.Consumers.ComicTags
{
    public class ComicTagsMetadata : MetadataBase<ComicTagsMetadataSettings>
    {
        public override string Name => "Comic Tags";

        public override MetadataFile FindMetadataFile(Series series, string path)
        {
            return null;
        }

        public override MetadataFileResult SeriesMetadata(Series series, SeriesMetadataReason reason)
        {
            return null;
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
