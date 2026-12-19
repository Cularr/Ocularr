using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Profiles.Editions;

namespace NzbDrone.Core.Works
{
    public static class EditionProfileSelector
    {
        public static List<WorkCollection> Select(List<WorkCollection> candidates, Dictionary<int, int> sizes, Series series, EditionProfile profile)
        {
            var groups = new List<List<WorkCollection>> { candidates.OrderByDescending(c => sizes.GetValueOrDefault(c.Id)).ThenBy(c => c.Id).ToList() };
            var further = new List<WorkCollection>();

            foreach (var item in OrderItems(profile.Items))
            {
                if (item.Type == EditionProfileItemType.MostVolumes)
                {
                    groups = groups.Select(g => g.Where(c => sizes.GetValueOrDefault(c.Id) == sizes.GetValueOrDefault(g.First().Id)).ToList()).ToList();
                    continue;
                }

                if (item.Monitor == EditionProfileMonitor.All)
                {
                    further.AddRange(groups.SelectMany(g => item.Values.Empty() ? g : Split(g, item, series).SelectMany(m => m)));
                }

                groups = groups.SelectMany(g => Narrow(g, item, series)).ToList();
            }

            return groups.Select(g => g.FirstOrDefault()).Concat(further).Where(c => c != null).DistinctBy(c => c.Id).ToList();
        }

        private static List<EditionProfileItem> OrderItems(List<EditionProfileItem> items)
        {
            var allowed = items.Where(i => i.Allowed).ToList();
            var first = allowed.FindIndex(i => i.Type == EditionProfileItemType.MostVolumes);
            var last = allowed.FindLastIndex(MonitorsSeveral);

            if (first < 0 || last < first)
            {
                return allowed;
            }

            return allowed.Take(first)
                .Concat(allowed.GetRange(first, last - first + 1).OrderByDescending(MonitorsSeveral))
                .Concat(allowed.Skip(last + 1))
                .ToList();
        }

        private static bool MonitorsSeveral(EditionProfileItem item)
        {
            return item.Type != EditionProfileItemType.MostVolumes && item.Monitor != EditionProfileMonitor.FirstAvailable;
        }

        private static List<List<WorkCollection>> Narrow(List<WorkCollection> group, EditionProfileItem item, Series series)
        {
            var matches = Split(group, item, series);

            if (matches.Empty())
            {
                return new List<List<WorkCollection>> { group };
            }

            return item.Monitor == EditionProfileMonitor.OneForEach ? matches : matches.Take(1).ToList();
        }

        private static List<List<WorkCollection>> Split(List<WorkCollection> group, EditionProfileItem item, Series series)
        {
            return item.Values
                .Select(value => group.Where(c => Matches(c, item, value, series)).ToList())
                .Where(matches => matches.Any())
                .ToList();
        }

        private static bool Matches(WorkCollection collection, EditionProfileItem item, string value, Series series)
        {
            if (value == EditionProfileItem.Others)
            {
                return item.Values.None(v => v != EditionProfileItem.Others && Matches(collection, item, v, series));
            }

            return item.Type switch
            {
                EditionProfileItemType.Ordering => DefaultCollectionSelector.OrderingFor(collection.Kind) == GetOrdering(value, series),
                EditionProfileItemType.Language => collection.GetLanguage() != Language.Unknown && collection.GetLanguage() == GetLanguage(value, series),
                EditionProfileItemType.Edition => collection.EditionName?.Contains(value, StringComparison.OrdinalIgnoreCase) == true,
                EditionProfileItemType.Format => value.Equals(collection.Medium.ToString(), StringComparison.OrdinalIgnoreCase),
                _ => false
            };
        }

        private static Order GetOrdering(string value, Series series)
        {
            return value == EditionProfileItem.SeriesType ? series.SeriesType.GetOrdering() : Enum.Parse<Order>(value, true);
        }

        private static Language GetLanguage(string value, Series series)
        {
            return value switch
            {
                EditionProfileItem.OriginalLanguage => series.OriginalLanguage,
                EditionProfileItem.MetadataLanguage => series.Language,
                _ => Language.FindById(int.Parse(value))
            };
        }
    }
}
