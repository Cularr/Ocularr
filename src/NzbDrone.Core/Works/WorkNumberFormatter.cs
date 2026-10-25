using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Works
{
    public static class WorkNumberFormatter
    {
        public static string Format(Work work, bool includeVolume = true)
        {
            var number = work.NumberLabel.IsNotNullOrWhiteSpace() ? work.NumberLabel : work.Number?.ToString("0.##", CultureInfo.InvariantCulture);

            if (work.Kind == WorkKind.Volume)
            {
                return $"Vol {number ?? work.VolumeNumber?.ToString(CultureInfo.InvariantCulture)}".TrimEnd();
            }

            if (work.Kind != WorkKind.Chapter)
            {
                return number ?? string.Empty;
            }

            var chapter = $"Ch {number}".TrimEnd();

            return includeVolume && work.VolumeNumber > 0 ? $"Vol {work.VolumeNumber} {chapter}" : chapter;
        }

        public static string Format(IEnumerable<Work> works)
        {
            var labels = new List<string>();
            Work previous = null;

            foreach (var work in works)
            {
                labels.Add(Format(work, previous == null || previous.VolumeNumber != work.VolumeNumber || previous.Kind != WorkKind.Chapter));
                previous = work;
            }

            return string.Join(" + ", labels.Where(l => l.IsNotNullOrWhiteSpace()));
        }
    }
}
