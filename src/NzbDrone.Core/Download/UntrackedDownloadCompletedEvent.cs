using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Download
{
    public class UntrackedDownloadCompletedEvent : IEvent
    {
        public Series Series { get; private set; }
        public List<Chapter> Chapters { get; private set; }
        public List<ChapterFile> ChapterFiles { get; private set; }
        public ParsedWorkInfo ParsedWorkInfo { get; private set; }
        public string SourcePath { get; private set; }

        public UntrackedDownloadCompletedEvent(Series series, List<Chapter> chapters, List<ChapterFile> chapterFiles, ParsedWorkInfo parsedWorkInfo, string sourcePath)
        {
            Series = series;
            Chapters = chapters;
            ChapterFiles = chapterFiles;
            ParsedWorkInfo = parsedWorkInfo;
            SourcePath = sourcePath;
        }
    }
}
