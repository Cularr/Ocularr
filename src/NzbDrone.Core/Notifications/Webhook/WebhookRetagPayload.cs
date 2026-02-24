namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookRetagPayload : WebhookPayload
    {
        public WebhookSeries Series { get; set; }
        public WebhookChapterFile ChapterFile { get; set; }
    }
}
