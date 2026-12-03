using System;
using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public static class SeriesGroupSplitter
    {
        private const int MaxSplits = 3;
        private const char Separator = '~';

        public static List<LocalSeriesGroup> Split(LocalSeriesGroup group, Action<LocalSeriesGroup> identify)
        {
            var groups = new List<LocalSeriesGroup>();
            var current = group;

            for (var i = 0; i < MaxSplits; i++)
            {
                var conflicts = current.Files.Where(f => SeriesMatchReasons.CoverYearConflict(current, f.Path) != null).ToList();

                if (conflicts.Count == 0 || conflicts.Count == current.Files.Count)
                {
                    break;
                }

                var restFiles = current.Files.Except(conflicts).ToList();
                var rest = new LocalSeriesGroup(PartKey(group.Key, restFiles, groups), restFiles) { FolderLinks = current.FolderLinks };
                identify(rest);
                groups.Add(rest);

                current = new LocalSeriesGroup(PartKey(group.Key, conflicts, groups), conflicts) { FolderLinks = group.FolderLinks };
                identify(current);
            }

            groups.Add(current);

            return groups;
        }

        private static string PartKey(string key, List<LocalWorkEvidence> files, List<LocalSeriesGroup> groups)
        {
            var partKey = $"{BaseKey(key)}{Separator}{files.Min(f => f.Year)}";

            return groups.Any(g => g.Key == partKey) ? $"{partKey}{Separator}{groups.Count}" : partKey;
        }

        public static string BaseKey(string key)
        {
            var index = key.IndexOf(Separator);

            return index < 0 ? key : key[..index];
        }
    }
}
