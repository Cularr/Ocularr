using System.Collections.Generic;
using Newtonsoft.Json;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Notifications.Telegram;

public class TelegramLinkPreviewOptions
{
    [JsonProperty("is_disabled")]
    public bool IsDisabled { get; set; }

    [JsonProperty("url")]
    public string Url { get; set; }

    public TelegramLinkPreviewOptions(List<ExternalLink> links, TelegramSettings settings)
    {
        var link = settings.LinkPreview == (int)MetadataLinkPreviewType.None ? null : links.FindMetadataLink(settings.LinkPreview);

        IsDisabled = link == null;
        Url = link?.Url;
    }
}
