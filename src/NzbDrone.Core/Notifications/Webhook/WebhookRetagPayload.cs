namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookRetagPayload : WebhookPayload
    {
        public WebhookSeries Series { get; set; }
        public WebhookWorkFile WorkFile { get; set; }
    }
}
