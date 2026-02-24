using System;
using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class ChapterFileRetaggedEvent : IEvent
    {
        public Series Series { get; private set; }
        public ChapterFile ChapterFile { get; private set; }
        public Dictionary<string, Tuple<string, string>> Diff { get; private set; }
        public bool Scrubbed { get; private set; }

        public ChapterFileRetaggedEvent(Series series, ChapterFile chapterFile, Dictionary<string, Tuple<string, string>> diff, bool scrubbed)
        {
            Series = series;
            ChapterFile = chapterFile;
            Diff = diff;
            Scrubbed = scrubbed;
        }
    }
}
