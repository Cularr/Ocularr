using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    public class WorkFileMoveResult
    {
        public WorkFileMoveResult()
        {
            OldFiles = new List<DeletedWorkFile>();
        }

        public WorkFile WorkFile { get; set; }
        public List<DeletedWorkFile> OldFiles { get; set; }
    }
}
