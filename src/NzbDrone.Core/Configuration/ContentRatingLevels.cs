using System;
using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.Configuration
{
    public static class ContentRatingLevels
    {
        public static List<string> UpTo(ContentRatingLevel level)
        {
            if (level == ContentRatingLevel.Pornographic)
            {
                return null;
            }

            return Enum.GetValues<ContentRatingLevel>()
                       .Where(l => l <= level)
                       .Select(l => l.ToString().ToLowerInvariant())
                       .ToList();
        }
    }
}
