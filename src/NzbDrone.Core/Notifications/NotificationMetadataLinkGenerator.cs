using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Notifications;

public static class NotificationMetadataLinkGenerator
{
    public static List<NotificationMetadataLink> GenerateLinks(Series series, IEnumerable<int> metadataLinks)
    {
        var links = new List<NotificationMetadataLink>();

        if (series == null)
        {
            return links;
        }

        foreach (var link in metadataLinks)
        {
            var linkType = (MetadataLinkType)link;

            var imdbLink = series.GetExternalLink("IMDb");
            if (linkType == MetadataLinkType.Imdb && imdbLink?.Url != null)
            {
                links.Add(new NotificationMetadataLink(MetadataLinkType.Imdb, "IMDb", imdbLink.Url.ToString()));
            }

            if (linkType == MetadataLinkType.Tvdb && series.TvdbId > 0)
            {
                links.Add(new NotificationMetadataLink(MetadataLinkType.Tvdb, "TVDb", $"http://www.thetvdb.com/?tab=series&id={series.TvdbId}"));
            }

            if (linkType == MetadataLinkType.Trakt && series.TvdbId > 0)
            {
                links.Add(new NotificationMetadataLink(MetadataLinkType.Trakt, "Trakt", $"http://trakt.tv/search/tvdb/{series.TvdbId}?id_type=show"));
            }

            var tvMazeLink = series.GetExternalLink("TVMaze");
            if (linkType == MetadataLinkType.Tvmaze && tvMazeLink?.Url != null)
            {
                links.Add(new NotificationMetadataLink(MetadataLinkType.Tvmaze, "TVMaze", tvMazeLink.Url.ToString()));
            }
        }

        return links;
    }
}
