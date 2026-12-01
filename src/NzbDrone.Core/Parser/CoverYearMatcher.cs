using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Parser
{
    public static class CoverYearMatcher
    {
        public static bool Applies(ParsedWorkInfo parsedWorkInfo, Series series)
        {
            return parsedWorkInfo?.CoverYear != null && series?.SeriesType == SeriesType.Comic;
        }

        public static bool FitsSeries(int coverYear, Series series) => series.Year == coverYear;

        public static IEnumerable<int> ReleaseYears(IEnumerable<Work> works)
        {
            return works
                .Where(w => w.ReleaseDate?.Length >= 4 && int.TryParse(w.ReleaseDate[..4], NumberStyles.None, CultureInfo.InvariantCulture, out _))
                .Select(w => int.Parse(w.ReleaseDate[..4], CultureInfo.InvariantCulture));
        }

        public static bool FitsReleaseYear(int coverYear, int releaseYear) => Math.Abs(coverYear - releaseYear) <= 1;
    }
}
