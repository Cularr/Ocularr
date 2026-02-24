using System;
using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications
{
    public class ChapterRetagMessage
    {
        public string Message { get; set; }
        public Series Series { get; set; }
        public ChapterFile ChapterFile { get; set; }
        public Dictionary<string, Tuple<string, string>> Diff { get; set; }
        public bool Scrubbed { get; set; }

        public override string ToString() => Message;
    }
}
