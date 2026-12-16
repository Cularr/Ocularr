using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public class ComicDocumentPages<T>
    {
        public ComicDocumentPages(int pageCount, List<T> samples)
        {
            PageCount = pageCount;
            Samples = samples;
        }

        public int PageCount { get; }
        public List<T> Samples { get; }
    }
}
