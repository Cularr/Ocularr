namespace NzbDrone.Core.Comic
{
    public enum SeriesStatusType
    {
        Deleted = -1,
        Continuing = 0,
        Ended = 1,
        Upcoming = 2
    }

    // cancelled (ended) // splited later
    // completed (ended) // splitted later
    // hiatus (paused) would need to be added later
    // releasing (Continuing)
    // unknown (unknown) would need to be added later
    // upcoming (Upcoming)
}
