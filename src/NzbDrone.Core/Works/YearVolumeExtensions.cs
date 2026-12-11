namespace NzbDrone.Core.Works
{
    public static class YearVolumeExtensions
    {
        public static bool IsYearVolumeOf(this Work volume, Work issue)
        {
            return volume?.Kind == WorkKind.Volume && issue?.Kind == WorkKind.Magazine;
        }
    }
}
