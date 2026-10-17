using System;

namespace NzbDrone.Core.ImportLists.Custom
{
    public class CustomSeries
    {
        public string Title { get; set; }
        public Guid ForeignSeriesId { get; set; }
    }
}
