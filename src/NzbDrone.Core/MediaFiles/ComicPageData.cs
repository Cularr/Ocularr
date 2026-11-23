using System.IO;

namespace NzbDrone.Core.MediaFiles
{
    public sealed record ComicPageData(int Index, MemoryStream Data);
}
