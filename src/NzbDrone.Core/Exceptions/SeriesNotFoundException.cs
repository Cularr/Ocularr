using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.Exceptions
{
    public class SeriesNotFoundException : NzbDroneException
    {
        public int BakaSeriesId { get; set; }

        public SeriesNotFoundException(int bakaSeriesId)
            : base(string.Format("Series with bakaid {0} was not found, it may have been removed from TheBAKA.", bakaSeriesId))
        {
            BakaSeriesId = bakaSeriesId;
        }

        public SeriesNotFoundException(int bakaSeriesId, string message, params object[] args)
            : base(message, args)
        {
            BakaSeriesId = bakaSeriesId;
        }

        public SeriesNotFoundException(int bakaSeriesId, string message)
            : base(message)
        {
            BakaSeriesId = bakaSeriesId;
        }
    }
}
