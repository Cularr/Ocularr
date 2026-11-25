using System.Collections.Generic;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.Comic.Commands
{
    public class ApplySeriesLanguageCommand : Command
    {
        public List<int> SeriesIds { get; set; }

        public ApplySeriesLanguageCommand()
        {
            SeriesIds = new List<int>();
        }

        public ApplySeriesLanguageCommand(List<int> seriesIds)
        {
            SeriesIds = seriesIds;
        }

        public override bool SendUpdatesToClient => true;

        public override bool RequiresDiskAccess => true;
    }
}
