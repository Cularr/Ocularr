using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.IndexerSearch
{
    public class CutoffUnmetChapterSearchCommand : Command
    {
        public int? SeriesId { get; set; }
        public bool Monitored { get; set; }
        public List<int> SeriesIds { get; set; } = [];
        public List<int> QualityProfileIds { get; set; } = [];
        public List<SeriesType> SeriesType { get; set; } = [];
        public List<Order> Ordering { get; set; } = [];
        public List<WorkKind> Kind { get; set; } = [];
        public HashSet<int> SeriesTags { get; set; } = [];
        public List<int> Quality { get; set; } = [];

        public override bool SendUpdatesToClient
        {
            get
            {
                return true;
            }
        }

        public CutoffUnmetChapterSearchCommand()
        {
            Monitored = true;
        }

        public CutoffUnmetChapterSearchCommand(int seriesId)
        {
            SeriesId = seriesId;
            Monitored = true;
        }
    }
}
