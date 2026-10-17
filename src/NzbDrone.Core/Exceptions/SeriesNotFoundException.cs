using System;
using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.Exceptions
{
    public class SeriesNotFoundException : NzbDroneException
    {
        public Guid ForeignSeriesId { get; set; }

        public SeriesNotFoundException(Guid foreignSeriesId)
            : base(string.Format("Series with gutterid {0} was not found, it may have been removed from Gutter.", foreignSeriesId))
        {
            ForeignSeriesId = foreignSeriesId;
        }

        public SeriesNotFoundException(Guid foreignSeriesId, string message, params object[] args)
            : base(message, args)
        {
            ForeignSeriesId = foreignSeriesId;
        }

        public SeriesNotFoundException(Guid foreignSeriesId, string message)
            : base(message)
        {
            ForeignSeriesId = foreignSeriesId;
        }
    }
}
