using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public class ComicDocument<T>
    {
        public ComicDocument(IEnumerable<T> images, bool hasBodyText)
        {
            Images = images.Distinct().ToList();
            HasBodyText = hasBodyText;
        }

        public IReadOnlyList<T> Images { get; }
        public bool HasBodyText { get; }
        public bool IsConvertedPage => HasBodyText && Images.Count > 1;
    }
}
