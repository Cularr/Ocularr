using NzbDrone.Core.Languages;

namespace NzbDrone.Core.MetadataSource
{
    public interface IProvideSeriesInfo
    {
        SeriesInfo GetSeriesInfo(int bakaSeriesId, Language language);
    }
}
