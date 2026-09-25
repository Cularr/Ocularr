using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookRenamedChapterFile : WebhookChapterFile
    {
        public WebhookRenamedChapterFile(RenamedChapterFile renamedChapter)
            : base(renamedChapter.ChapterFile)
        {
            PreviousRelativePath = renamedChapter.PreviousRelativePath;
            PreviousPath = renamedChapter.PreviousPath;
        }

        public string PreviousRelativePath { get; set; }
        public string PreviousPath { get; set; }
    }
}
