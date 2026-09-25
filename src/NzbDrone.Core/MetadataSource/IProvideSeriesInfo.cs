using System;
using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MetadataSource
{
    public interface IProvideSeriesInfo
    {
        Tuple<Series, List<Chapter>> GetSeriesInfo(int bakaSeriesId);
    }
}
