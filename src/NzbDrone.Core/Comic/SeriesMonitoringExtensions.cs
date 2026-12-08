namespace NzbDrone.Core.Comic
{
    public static class SeriesMonitoringExtensions
    {
        public static bool MonitorsOnAdd(this AddSeriesOptions options)
        {
            return options?.Monitor != MonitorTypes.None;
        }

        public static bool IsSelectedEditionMonitored(this Series series)
        {
            return series.SelectedCollectionId.HasValue && series.SelectedCollection?.Value?.Monitored == true;
        }
    }
}
