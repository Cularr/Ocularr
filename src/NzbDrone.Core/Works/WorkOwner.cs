using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Works
{
    public static class WorkOwner
    {
        public static IOrderedEnumerable<Series> OrderByOwner(this IEnumerable<Series> series)
        {
            return series.OrderBy(s => s.SeriesType == SeriesType.Magazine)
                         .ThenBy(s => s.Added)
                         .ThenBy(s => s.Id);
        }

        public static Work PickOwner(IEnumerable<Work> rowsOfOneWork, IReadOnlyDictionary<int, Series> seriesById)
        {
            var rows = rowsOfOneWork.ToList();
            var owner = rows.Where(w => seriesById.ContainsKey(w.SeriesId))
                            .Select(w => seriesById[w.SeriesId])
                            .OrderByOwner()
                            .FirstOrDefault();

            return owner == null ? rows.FirstOrDefault() : rows.First(w => w.SeriesId == owner.Id);
        }

        public static string FirstLinkSql()
        {
            return "SELECT \"OwnerLink\".\"Id\" FROM \"WorkLinks\" AS \"OwnerLink\" " +
                   "LEFT JOIN \"Series\" AS \"OwnerSeries\" ON \"OwnerSeries\".\"Id\" = \"OwnerLink\".\"SeriesId\" " +
                   "WHERE \"OwnerLink\".\"WorkId\" = \"Works\".\"Id\" " +
                   "ORDER BY CASE WHEN \"OwnerSeries\".\"Id\" IS NULL THEN 1 ELSE 0 END, " +
                   $"CASE WHEN \"OwnerSeries\".\"SeriesType\" = {(int)SeriesType.Magazine} THEN 1 ELSE 0 END, " +
                   "\"OwnerSeries\".\"Added\", \"OwnerLink\".\"SeriesId\" " +
                   "LIMIT 1";
        }
    }
}
