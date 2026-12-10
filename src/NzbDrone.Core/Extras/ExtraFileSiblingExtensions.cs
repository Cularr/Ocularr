using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Extras
{
    public static class ExtraFileSiblingExtensions
    {
        public static WorkFile FindSibling(this List<WorkFile> seriesFiles, Series series, string extraFile)
        {
            var stem = Path.ChangeExtension(extraFile, null);
            var siblings = seriesFiles.Where(f => Path.ChangeExtension(Path.Combine(series.Path, f.RelativePath), null).PathEquals(stem)).ToList();

            return siblings.Count == 1 ? siblings[0] : null;
        }
    }
}
