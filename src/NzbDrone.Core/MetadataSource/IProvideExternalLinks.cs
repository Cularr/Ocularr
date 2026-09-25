using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MetadataSource
{
    public interface IProvideExternalLinks
    {
        List<ExternalLink> GetExternalLinks(int bakaSeriesId);
    }
}
