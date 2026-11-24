using NzbDrone.Core.MediaFiles.MetronInfo;

namespace NzbDrone.Core.MediaFiles
{
    public class ComicMetadata
    {
        public ComicInfoModel ComicInfo { get; set; }
        public MetronInfoModel MetronInfo { get; set; }
        public bool IsEncrypted { get; set; }
        public bool HasMetadata => ComicInfo != null || MetronInfo != null;
        public bool HasMetronInfo => MetronInfo != null;
        public bool HasComicInfo => ComicInfo != null;
    }
}
