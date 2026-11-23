using System.IO;

namespace NzbDrone.Core.MediaFiles
{
    public sealed record ComicArchiveData(string Entry, MemoryStream Data);
}
