using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public static class ComicDocumentExtensions
    {
        public static ComicDocumentPages<T> ToPages<T>(this IEnumerable<ComicDocument<T>> documents)
        {
            var list = documents.Where(d => d.Images.Count > 0).ToList();
            var converted = list.Where(d => list.Count > 1 && d.IsConvertedPage).ToHashSet();
            var samples = list.Where(d => !converted.Contains(d)).SelectMany(d => d.Images).Distinct().ToList();

            if (samples.Count == 0)
            {
                samples = list.SelectMany(d => d.Images).Distinct().ToList();
            }

            return new ComicDocumentPages<T>(list.Sum(d => converted.Contains(d) ? 1 : d.Images.Count), samples);
        }
    }
}
