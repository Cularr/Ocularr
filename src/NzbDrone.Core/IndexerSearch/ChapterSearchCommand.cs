using System.Collections.Generic;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.IndexerSearch
{
    public class ChapterSearchCommand : Command
    {
        public List<int> ChapterIds { get; set; }

        public override bool SendUpdatesToClient => true;

        public ChapterSearchCommand()
        {
        }

        public ChapterSearchCommand(List<int> chapterIds)
        {
            ChapterIds = chapterIds;
        }
    }
}
