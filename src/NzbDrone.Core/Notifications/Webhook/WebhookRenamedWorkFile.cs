using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookRenamedWorkFile : WebhookWorkFile
    {
        public WebhookRenamedWorkFile(RenamedWorkFile renamedChapter)
            : base(renamedChapter.WorkFile)
        {
            PreviousRelativePath = renamedChapter.PreviousRelativePath;
            PreviousPath = renamedChapter.PreviousPath;
        }

        public string PreviousRelativePath { get; set; }
        public string PreviousPath { get; set; }
    }
}
