using System;
using System.Collections.Generic;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Indexers.Newznab
{
    public static class NewznabExternalIds
    {
        private static readonly AttributeLink[] Attributes =
        {
            new AttributeLink("malid", "MyAnimeList"),
            new AttributeLink("anilistid", "AniList"),
            new AttributeLink("mangaupdatesid", "MangaUpdates")
        };

        public static Dictionary<string, string> Parse(Func<string, string> getAttribute)
        {
            var externalIds = new Dictionary<string, string>();

            foreach (var (attribute, linkName) in Attributes)
            {
                var value = getAttribute(attribute);

                if (value.IsNotNullOrWhiteSpace())
                {
                    externalIds[linkName] = value;
                }
            }

            return externalIds;
        }

        private sealed record AttributeLink(string Attribute, string LinkName);
    }
}
