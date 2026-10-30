using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.Parser
{
    public static class VolumeNumbersFormatter
    {
        public static string Format(IEnumerable<int> volumeNumbers, string numberFormat = "0")
        {
            var volumes = volumeNumbers.Distinct().Order().ToList();

            if (volumes.Count == 1)
            {
                return $"Volume {volumes[0].ToString(numberFormat)}";
            }

            if (volumes.Last() - volumes.First() + 1 == volumes.Count)
            {
                return $"Volumes {volumes.First().ToString(numberFormat)}-{volumes.Last().ToString(numberFormat)}";
            }

            return $"Volumes {string.Join(", ", volumes.Select(s => s.ToString(numberFormat)))}";
        }
    }
}
