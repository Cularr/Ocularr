using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public sealed record DownloadSeriesResolution(Series Series, LocalSeriesGroup Match, List<Series> AmbiguousSeries, IReadOnlyDictionary<string, LocalWorkEvidence> Evidence);
}
