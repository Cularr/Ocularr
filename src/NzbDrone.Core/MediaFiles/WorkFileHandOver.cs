using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles
{
    public sealed record WorkFileHandOver(WorkFile File, List<int> WorkIds, Series Holder);
}
