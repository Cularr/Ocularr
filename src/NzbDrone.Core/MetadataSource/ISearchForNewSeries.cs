using System;
using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MetadataSource
{
    public interface ISearchForNewSeries
    {
        List<Series> SearchForNewSeries(string title);
        List<Series> SearchForNewSeriesByExternalId(string source, string id);
        List<Series> SearchForNewSeriesByExternalLink(Uri uri);
    }
}
