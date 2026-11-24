using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Extras.Metadata.Consumers.ComicTags
{
    public class ComicTagsMetadata : MetadataBase<ComicTagsMetadataSettings>
    {
        private const string KavitaSpecialFormat = "Special";

        public override string Name => "Comic Tags";

        public override ComicTag ChapterTags(Series series, WorkFile workFile, ComicTag tag)
        {
            var works = workFile.Works?.Value ?? new List<Work>();

            if (Settings.Target == (int)ComicTagsTarget.Komga && tag.Number.IsNullOrWhiteSpace() && workFile.IsVolumeFile())
            {
                var volume = works.OrderBy(w => w.Number).First();

                tag.Number = volume.NumberLabel ?? volume.Number?.ToString("0.##", CultureInfo.InvariantCulture);
            }

            if (Settings.Target == (int)ComicTagsTarget.Kavita && works.Any() && works.All(w => w.VolumeNumber == 0))
            {
                tag.Format = KavitaSpecialFormat;
            }

            return tag;
        }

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
