using System;
using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SequentialVolumeSearchCriteria : SearchCriteriaBase
    {
        public int VolumeNumber { get; set; }
        public List<string> VolumeSceneTitles { get; set; } = [];

        public List<string> AllVolumeSceneTitles => VolumeSceneTitles.Concat(CleanVolumeSceneTitles).Distinct(StringComparer.InvariantCultureIgnoreCase).ToList();
        public List<string> CleanVolumeSceneTitles => VolumeSceneTitles.Select(GetCleanSceneTitle).Distinct(StringComparer.InvariantCultureIgnoreCase).ToList();

        public override string ToString()
        {
            return $"[{Series.Title} : V{VolumeNumber:00}]";
        }
    }
}
