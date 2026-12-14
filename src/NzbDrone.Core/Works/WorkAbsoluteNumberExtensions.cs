using System;

namespace NzbDrone.Core.Works
{
    public static class WorkAbsoluteNumberExtensions
    {
        public static decimal? GetAbsoluteNumber(this Work work)
        {
            if (!work.AbsoluteNumber.HasValue)
            {
                return null;
            }

            return work.AbsoluteNumber.Value + (work.Kind == WorkKind.PartialChapter && work.Number.HasValue ? work.Number.Value - Math.Truncate(work.Number.Value) : 0);
        }
    }
}
