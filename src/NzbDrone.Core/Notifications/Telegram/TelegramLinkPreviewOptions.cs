using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NzbDrone.Common.Extensions;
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
        IsDisabled = (MetadataLinkPreviewType)settings.LinkPreview == MetadataLinkPreviewType.None;
        Url = links.FirstOrDefault(l => l.Name.IsNotNullOrWhiteSpace()).Url.AbsoluteUri;
    }
}
