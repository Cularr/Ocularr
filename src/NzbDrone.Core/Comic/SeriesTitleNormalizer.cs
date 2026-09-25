using System.Collections.Generic;

namespace NzbDrone.Core.Comic
{
    public static class SeriesTitleNormalizer
    {
        private static readonly Dictionary<int, string> PreComputedTitles = new()
        {
            { 281588, "a to z" },
        };

        public static string Normalize(string title, int bakaId)
        {
            if (PreComputedTitles.TryGetValue(bakaId, out var value))
            {
                return value;
            }

            return Parser.Parser.NormalizeTitle(title).ToLower();
        }
    }
}
