using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Parser
{
    public static class EditionMarkerExtensions
    {
        public static bool IsCollectedEdition(this WorkCollection collection)
        {
            return collection.EditionName.IsNotNullOrWhiteSpace() && Parser.CollectedEditionRegex().IsMatch(collection.EditionName);
        }

        public static bool IsColoredEdition(this WorkCollection collection)
        {
            return collection.EditionName.IsNotNullOrWhiteSpace() && Parser.ColoredEditionRegex().IsMatch(collection.EditionName);
        }

        public static List<T> MatchEditionMarkers<T>(this List<T> items, Func<T, List<WorkCollection>> collectionsOf, ParsedWorkInfo parsedWorkInfo)
        {
            var collected = items.Where(i => collectionsOf(i).Any(c => c.IsCollectedEdition())).ToList();
            var preferred = parsedWorkInfo.CollectedEdition ? collected : items.Except(collected).ToList();
            var colored = preferred.Where(i => collectionsOf(i).Any(c => c.IsColoredEdition())).ToList();
            var regular = preferred.Except(colored).ToList();

            if (parsedWorkInfo.ColoredEdition && colored.Any())
            {
                var releaseLanguages = parsedWorkInfo.Languages.Where(l => l != Language.Unknown).ToList();

                if (releaseLanguages.Empty() && parsedWorkInfo.FallbackLanguage != null && parsedWorkInfo.FallbackLanguage != Language.Unknown)
                {
                    releaseLanguages.Add(parsedWorkInfo.FallbackLanguage);
                }

                bool InReleaseLanguage(T item) => collectionsOf(item).Any(c => releaseLanguages.Contains(c.GetLanguage()));

                if (releaseLanguages.Empty() || colored.Any(InReleaseLanguage) || !regular.Any(InReleaseLanguage))
                {
                    return colored;
                }
            }

            return regular;
        }
    }
}
