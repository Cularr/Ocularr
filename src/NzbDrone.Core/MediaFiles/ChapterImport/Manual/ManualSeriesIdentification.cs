using System.Collections.Generic;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Manual
{
    public readonly record struct ManualSeriesIdentification(LocalSeriesGroup Match, IReadOnlyDictionary<string, LocalWorkEvidence> Evidence);
}
