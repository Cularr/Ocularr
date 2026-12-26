using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public static class SharedWorkFileHandOver
    {
        public static Dictionary<int, HandOverTarget> PlanHandOver(this ISharedWorkFileTransfer transfer, Series series, IEnumerable<WorkFile> files, ICollection<int> excludedSeriesIds = null)
        {
            var plan = new Dictionary<int, HandOverTarget>();

            foreach (var file in files)
            {
                var workIds = file.WorkIds();
                var holders = transfer.FindHolders(series, workIds, excludedSeriesIds);

                if (holders.Any() && !transfer.HoldsFile(holders.CheckedHolders(), workIds, file))
                {
                    plan[file.Id] = new HandOverTarget(workIds, holders.First());
                }
            }

            return plan;
        }

        public static bool TryHandOver(this ISharedWorkFileTransfer transfer, Series series, WorkFile workFile, Dictionary<int, HandOverTarget> handOver, List<WorkFileTransfer> moved, out HandOverTarget target)
        {
            if (!handOver.TryGetValue(workFile.Id, out target) ||
                transfer.Move(series, target.Holder, workFile, target.WorkIds, new List<WorkFileWork>()) is not { } renamed)
            {
                return false;
            }

            moved.Add(new WorkFileTransfer(target.Holder, renamed));

            return true;
        }

        public static List<Series> CheckedHolders(this List<Series> holders)
        {
            var checkedHolders = holders.Where(s => s.SeriesType != SeriesType.Magazine).ToList();

            return checkedHolders.Empty() ? holders : checkedHolders;
        }
    }
}
