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
        public ParsedChapterInfo ParsedChapterInfo { get; private set; }
        public string SourcePath { get; private set; }

        public UntrackedDownloadCompletedEvent(Series series, List<Chapter> chapters, List<ChapterFile> chapterFiles, ParsedChapterInfo parsedChapterInfo, string sourcePath)
        {
            Series = series;
            Chapters = chapters;
            ChapterFiles = chapterFiles;
            ParsedChapterInfo = parsedChapterInfo;
            SourcePath = sourcePath;
        }
    }
}
