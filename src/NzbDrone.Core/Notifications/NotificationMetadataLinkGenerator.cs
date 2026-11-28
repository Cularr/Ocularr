using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Notifications;

public interface INotificationMetadataLinkGenerator
{
    List<NotificationMetadataLink> GenerateLinks(Series series, IEnumerable<int> metadataLinks);
}

public class NotificationMetadataLinkGenerator : INotificationMetadataLinkGenerator
{
    private readonly ISeriesExternalLinkService _seriesExternalLinkService;

    public NotificationMetadataLinkGenerator(ISeriesExternalLinkService seriesExternalLinkService)
    {
        _seriesExternalLinkService = seriesExternalLinkService;
    }

    public List<NotificationMetadataLink> GenerateLinks(Series series, IEnumerable<int> metadataLinks)
    {
        var links = new List<NotificationMetadataLink>();

        if (series == null)
        {
            return links;
        }

        var externalLinks = _seriesExternalLinkService.GetBySeriesId(series.Id);

        foreach (var link in metadataLinks)
        {
            var linkType = (MetadataLinkType)link;
            var externalLink = externalLinks.FirstOrDefault(l => l.Name.EqualsIgnoreCase(linkType.ToString()) && l.Url.IsNotNullOrWhiteSpace());

            if (externalLink != null)
            {
                links.Add(new NotificationMetadataLink(linkType, linkType.ToString(), externalLink.Url));
            }
        }

        return links;
    }
}
