using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Organizer
{
    internal static class CreatorTokenExtensions
    {
        public static void AddCreatorTokens(this Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Series series)
        {
            var creators = series.Creators ?? [];

            tokenHandlers["{Creator Story}"] = m => GetCreatorsByRole(creators, CreatorRole.Story);
            tokenHandlers["{Creator Art}"] = m => GetCreatorsByRole(creators, CreatorRole.Art);
            tokenHandlers["{Creator StoryAndArt}"] = m => GetCreatorsByRole(creators, CreatorRole.StoryAndArt);
            tokenHandlers["{Creator Translator}"] = m => GetCreatorsByRole(creators, CreatorRole.Translator);
            tokenHandlers["{Creator Editor}"] = m => GetCreatorsByRole(creators, CreatorRole.Editor);
            tokenHandlers["{Creator Lettering}"] = m => GetCreatorsByRole(creators, CreatorRole.Lettering);
            tokenHandlers["{Creator Colorist}"] = m => GetCreatorsByRole(creators, CreatorRole.Colorist);
            tokenHandlers["{Creator CoverArtist}"] = m => GetCreatorsByRole(creators, CreatorRole.CoverArtist);
            tokenHandlers["{Creator OriginalCreator}"] = m => GetCreatorsByRole(creators, CreatorRole.OriginalCreator);
            tokenHandlers["{Creator Assistant}"] = m => GetCreatorsByRole(creators, CreatorRole.Assistant);
            tokenHandlers["{Creator All}"] = m => string.Join(", ", creators.Select(c => c.Name));

            tokenHandlers["{Creator Original Story}"] = m => GetOriginalCreatorsByRole(creators, CreatorRole.Story);
            tokenHandlers["{Creator Original Art}"] = m => GetOriginalCreatorsByRole(creators, CreatorRole.Art);
            tokenHandlers["{Creator Original StoryAndArt}"] = m => GetOriginalCreatorsByRole(creators, CreatorRole.StoryAndArt);
            tokenHandlers["{Creator Original All}"] = m => string.Join(", ", creators.Select(c => c.OriginalName ?? c.Name));
        }

        private static string GetCreatorsByRole(List<Creator> creators, CreatorRole role) =>
            string.Join(", ", creators.Where(c => c.Roles.Contains(role)).Select(c => c.Name));

        private static string GetOriginalCreatorsByRole(List<Creator> creators, CreatorRole role) =>
            string.Join(", ", creators.Where(c => c.Roles.Contains(role)).Select(c => c.OriginalName ?? c.Name));
    }
}
