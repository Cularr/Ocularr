using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles
{
    public sealed record WorkFileTransfer(Series Target, RenamedWorkFile Renamed);
}
