using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public class Distance
    {
        private static readonly Dictionary<string, double> Weights = new()
        {
            { "series_id", 5.0 },
            { "title", 3.0 },
            { "creators", 2.0 },
            { "publisher", 1.0 },
            { "year", 1.0 },
            { "language", 0.5 },
            { "works", 2.0 },
            { "unmatched_works", 0.9 },
            { "work_number", 3.0 },
            { "page_count", 2.0 },
            { "work_title", 1.0 },
            { "work_date", 1.0 }
        };

        public Dictionary<string, List<double>> Penalties { get; } = new();

        public double MaxDistance()
        {
            return Penalties.Sum(x => x.Value.Count * Weights[x.Key]);
        }

        public double RawDistance()
        {
            return Penalties.Sum(x => x.Value.Sum() * Weights[x.Key]);
        }

        public double NormalizedDistance()
        {
            var max = MaxDistance();

            return max > 0 ? RawDistance() / max : 0;
        }

        public double NormalizedDistanceExcluding(params string[] keys)
        {
            var dist = new Distance();

            foreach (var penalty in Penalties.Where(p => !keys.Contains(p.Key)))
            {
                dist.Penalties[penalty.Key] = penalty.Value;
            }

            return dist.NormalizedDistance();
        }

        public double? MaxPenalty(string key)
        {
            return Penalties.TryGetValue(key, out var values) ? values.Max() : null;
        }

        public double WeightedPenalty(string key)
        {
            return Penalties.TryGetValue(key, out var values) ? values.Sum() * Weights[key] : 0;
        }

        public void Add(string key, double dist)
        {
            if (!Penalties.TryGetValue(key, out var values))
            {
                values = new List<double>();
                Penalties[key] = values;
            }

            values.Add(dist);
        }

        public void AddRatio(string key, double value, double target)
        {
            Add(key, target > 0 ? Math.Max(Math.Min(value, target), 0.0) / target : 0.0);
        }

        public void AddString(string key, string value, string target)
        {
            Add(key, StringDistance(value, target));
        }

        public void AddBool(string key, bool expr)
        {
            Add(key, expr ? 1.0 : 0.0);
        }

        public static string Clean(string input)
        {
            return new string((input ?? string.Empty).ToLowerInvariant().RemoveDiacritics().Where(char.IsLetterOrDigit).ToArray());
        }

        public static double StringDistance(string value, string target)
        {
            var cleanValue = Clean(value);
            var cleanTarget = Clean(target);

            if (cleanValue.Length == 0 || cleanTarget.Length == 0)
            {
                return cleanValue.Length == cleanTarget.Length ? 0.0 : 1.0;
            }

            return 1.0 - cleanValue.LevenshteinCoefficient(cleanTarget);
        }
    }
}
