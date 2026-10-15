using System.Collections.Generic;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Download
{
    public class DownloadCompletedEvent : IEvent
    {
        public TrackedDownload TrackedDownload { get; private set; }
        public Series Series { get; private set; }
        public List<Work> Works { get; private set; }
        public List<WorkFile> WorkFiles { get; private set; }
        public GrabbedReleaseInfo Release { get; private set; }

        public DownloadCompletedEvent(TrackedDownload trackedDownload, Series series, List<Work> works, List<WorkFile> workFiles, GrabbedReleaseInfo release)
        {
            TrackedDownload = trackedDownload;
            Series = series;
            Works = works;
            WorkFiles = workFiles;
            Release = release;
        }
    }
}
