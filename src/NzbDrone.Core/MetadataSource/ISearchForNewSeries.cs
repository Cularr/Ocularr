using System;
using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.MetadataSource
{
    public interface ISearchForNewSeries
    {
        List<Series> SearchForNewSeries(string title, Language language);
        List<Series> SearchForNewSeries(string title, Language language, IReadOnlyCollection<string> contentRatings);
        List<Series> SearchForNewSeriesByExternalId(string source, string id, Language language);
        List<Series> SearchForNewSeriesByExternalLink(Uri uri, Language language);
        List<Series> SearchForNewSeriesByWorkId(string source, string id, Language language);
        List<Series> SearchForNewSeriesByWorkLink(Uri uri, Language language);
    }
}
