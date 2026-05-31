using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Download
{
    public class UntrackedDownloadCompletedEvent : IEvent
    {
        public Series Series { get; private set; }
        public List<Work> Works { get; private set; }
        public List<WorkFile> WorkFiles { get; private set; }
        public ParsedWorkInfo ParsedWorkInfo { get; private set; }
        public string SourcePath { get; private set; }

        public UntrackedDownloadCompletedEvent(Series series, List<Work> chapters, List<WorkFile> workFiles, ParsedWorkInfo parsedWorkInfo, string sourcePath)
        {
            Series = series;
            Works = chapters;
            WorkFiles = workFiles;
            ParsedWorkInfo = parsedWorkInfo;
            SourcePath = sourcePath;
        }
    }
}
