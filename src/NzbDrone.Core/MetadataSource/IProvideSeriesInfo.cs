namespace NzbDrone.Core.MetadataSource
{
    public interface IProvideSeriesInfo
    {
        SeriesInfo GetSeriesInfo(int bakaSeriesId);
    }
}
