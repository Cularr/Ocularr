namespace NzbDrone.Core.Comic
{
    public enum SeriesStatusType
    {
        Deleted   = -1,
        Unknown   = 0,
        Ongoing   = 1,
        Completed = 2,
        Cancelled = 3,
        Hiatus    = 4,
        Upcoming  = 5
    }
}
