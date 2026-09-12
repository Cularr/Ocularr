using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public sealed record PdfTokenization(long Tokens, List<string> Invocations);
}
