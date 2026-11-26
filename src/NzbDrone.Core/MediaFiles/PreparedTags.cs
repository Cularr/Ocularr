using System;
using System.Collections.Generic;
using NzbDrone.Core.MediaFiles.MetronInfo;

namespace NzbDrone.Core.MediaFiles
{
    internal class PreparedTags
    {
        public ArchiveReadState ArchiveState { get; }
        public ComicTag Target { get; }
        public ComicMarkers Markers { get; }
        public bool Scrub { get; }
        public bool WriteComicInfo { get; }
        public bool WriteMetronInfo { get; }
        public Dictionary<string, Tuple<string, string>> Diff { get; }
        public Dictionary<string, Tuple<string, string>> Changes { get; }

        public PreparedTags(ArchiveReadState archiveState, ComicTag target, ComicMarkers markers, bool scrub, bool writeComicInfo, bool writeMetronInfo, Dictionary<string, Tuple<string, string>> diff, Dictionary<string, Tuple<string, string>> changes)
        {
            ArchiveState = archiveState;
            Target = target;
            Markers = markers;
            Scrub = scrub;
            WriteComicInfo = writeComicInfo;
            WriteMetronInfo = writeMetronInfo;
            Diff = diff;
            Changes = changes;
        }
    }

    internal class ArchiveReadState
    {
        public ComicInfoModel ComicInfo { get; set; }
        public MetronInfoModel MetronInfo { get; set; }
        public bool HasComicInfo => ComicInfo != null;
        public bool HasMetronInfo => MetronInfo != null;
    }
}
