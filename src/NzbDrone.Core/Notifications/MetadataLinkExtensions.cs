using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Notifications
{
    public static class MetadataLinkExtensions
    {
        public static List<ExternalLink> SelectMetadataLinks(this IEnumerable<ExternalLink> links, IEnumerable<int> types)
        {
            var names = types.Select(t => ((MetadataLinkType)t).ToString()).ToList();

            return links.Where(l => l.Url.IsNotNullOrWhiteSpace() && names.Contains(l.Name, StringComparer.OrdinalIgnoreCase))
                        .OrderBy(l => names.FindIndex(n => n.EqualsIgnoreCase(l.Name)))
                        .ToList();
        }

        public static ExternalLink FindMetadataLink(this IEnumerable<ExternalLink> links, int type)
        {
            return links.FirstOrDefault(l => l.Name.EqualsIgnoreCase(((MetadataLinkType)type).ToString()));
        }
    }
}
