using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Parser
{
    internal class MappedTitle
    {
        private readonly int _originalLength;
        private List<int> _origins;

        public MappedTitle(string title)
        {
            Value = title;
            _originalLength = title.Length;
            _origins = Enumerable.Range(0, title.Length).ToList();
        }

        public string Value { get; private set; }

        public void Replace(Regex regex, MatchEvaluator evaluator)
        {
            var value = new StringBuilder();
            var origins = new List<int>();
            var position = 0;

            foreach (Match match in regex.Matches(Value))
            {
                Append(value, origins, position, match.Index);
                AppendReplacement(value, origins, match.Index, match.Length, evaluator(match));
                position = match.EndIndex();
            }

            Append(value, origins, position, Value.Length);

            Value = value.ToString();
            _origins = origins;
        }

        public void RemovePrefix(string value)
        {
            _origins = _origins.GetRange(Value.Length - value.Length, value.Length);
            Value = value;
        }

        public void RemoveSuffix(string value)
        {
            _origins = _origins.GetRange(0, value.Length);
            Value = value;
        }

        public int GetOriginalStartIndex(int startIndex)
        {
            return startIndex < _origins.Count ? _origins[startIndex] : _originalLength;
        }

        public int GetOriginalEndIndex(int endIndex)
        {
            if (endIndex <= 0 || _origins.Count == 0)
            {
                return 0;
            }

            return _origins[Math.Min(endIndex, _origins.Count) - 1] + 1;
        }

        private void Append(StringBuilder value, List<int> origins, int start, int end)
        {
            value.Append(Value, start, end - start);
            origins.AddRange(_origins.GetRange(start, end - start));
        }

        private void AppendReplacement(StringBuilder value, List<int> origins, int index, int length, string replacement)
        {
            value.Append(replacement);

            for (var i = 0; i < replacement.Length; i++)
            {
                var offset = length == 0 ? 0 : Math.Min(length - 1, i * length / replacement.Length);

                origins.Add(index + offset < _origins.Count ? _origins[index + offset] : _originalLength);
            }
        }
    }
}
