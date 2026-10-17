using System;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.MetadataSource
{
    public interface IProvideSeriesInfo
    {
        SeriesInfo GetSeriesInfo(Guid foreignSeriesId, Language language);
    }
}
