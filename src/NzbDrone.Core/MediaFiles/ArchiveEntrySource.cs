using System;
using System.IO;
using SharpCompress.Common;

namespace NzbDrone.Core.MediaFiles
{
    public sealed record ArchiveEntrySource(IEntry Entry, Func<Stream> Open);
}
