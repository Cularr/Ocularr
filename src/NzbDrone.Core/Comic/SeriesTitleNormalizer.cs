using System;
using System.Collections.Generic;

namespace NzbDrone.Core.Comic
{
    public static class SeriesTitleNormalizer
    {
        private static readonly Dictionary<Guid, string> PreComputedTitles = new();

        public static string Normalize(string title, Guid foreignSeriesId)
        {
            if (PreComputedTitles.TryGetValue(foreignSeriesId, out var value))
            {
                return value;
            }

            return Parser.Parser.NormalizeTitle(title).ToLower();
        }
    }
}
