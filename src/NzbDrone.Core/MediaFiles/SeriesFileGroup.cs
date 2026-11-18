using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles
{
    public sealed record SeriesFileGroup(Series Series, List<WorkFile> Files);
}
