using System.Collections.Generic;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.IndexerSearch
{
    public class ChapterSearchCommand : Command
    {
        public List<int> WorkIds { get; set; }
        public int? SeriesId { get; set; }

        public override bool SendUpdatesToClient => true;

        public ChapterSearchCommand()
        {
        }

        public ChapterSearchCommand(List<int> workIds)
        {
            WorkIds = workIds;
        }
    }
}
