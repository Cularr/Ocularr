using System.Collections.Generic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookChapterDeletePayload : WebhookPayload
    {
        public WebhookSeries Series { get; set; }
        public List<WebhookChapter> Chapters { get; set; }
        public WebhookChapterFile ChapterFile { get; set; }
        public DeleteMediaFileReason DeleteReason { get; set; }
    }
}
