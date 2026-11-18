using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Works
{
    public static class WorkLinkExtensions
    {
        public static List<int> WorkIds(this WorkFile workFile)
        {
            return (workFile.Works?.Value ?? new List<Work>()).Select(w => w.Id).Distinct().ToList();
        }
    }
}
