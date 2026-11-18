using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles
{
    public sealed record HandOverTarget(List<int> WorkIds, Series Holder);
}
