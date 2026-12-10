using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Parser
{
    public static class IsoLanguageExtensions
    {
        public static List<Language> ParseLanguageIso(this string languageIso)
        {
            if (languageIso.IsNullOrWhiteSpace())
            {
                return new List<Language>();
            }

            return languageIso.Split(',', ';')
                .Select(l => l.Trim())
                .Where(l => l.IsNotNullOrWhiteSpace())
                .Select(l => IsoLanguages.Find(l)?.Language ?? IsoLanguages.Find(l.Split('-')[0])?.Language)
                .Where(l => l != null)
                .ToList();
        }
    }
}
