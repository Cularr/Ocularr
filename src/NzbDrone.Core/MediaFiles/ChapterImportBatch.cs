using System.Collections.Generic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles
{
    public sealed record ChapterImportBatch(ParsedWorkInfo FolderInfo, List<string> Files);
}
