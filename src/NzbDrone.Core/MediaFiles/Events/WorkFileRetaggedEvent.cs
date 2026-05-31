using System;
using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class WorkFileRetaggedEvent : IEvent
    {
        public Series Series { get; private set; }
        public WorkFile WorkFile { get; private set; }
        public Dictionary<string, Tuple<string, string>> Diff { get; private set; }
        public bool Scrubbed { get; private set; }

        public WorkFileRetaggedEvent(Series series, WorkFile workFile, Dictionary<string, Tuple<string, string>> diff, bool scrubbed)
        {
            Series = series;
            WorkFile = workFile;
            Diff = diff;
            Scrubbed = scrubbed;
        }
    }
}
