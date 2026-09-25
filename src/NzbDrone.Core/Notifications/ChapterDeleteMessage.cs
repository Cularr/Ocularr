using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications
{
    public class ChapterDeleteMessage
    {
        public string Message { get; set; }
        public Series Series { get; set; }
        public ChapterFile ChapterFile { get; set; }

        public DeleteMediaFileReason Reason { get; set; }

        public override string ToString()
        {
            return Message;
        }
    }
}
