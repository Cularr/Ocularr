namespace NzbDrone.Core.Comic
{
    public static class SeriesTypeExtensions
    {
        public static Order GetOrdering(this SeriesType seriesType) => seriesType switch
        {
            SeriesType.Manhwa or SeriesType.Manhua or SeriesType.Comic or SeriesType.Doujinshi or SeriesType.OneShot => Order.Sequential,
            SeriesType.Magazine => Order.Chronological,
            _ => Order.Hierarchical
        };
    }
}
