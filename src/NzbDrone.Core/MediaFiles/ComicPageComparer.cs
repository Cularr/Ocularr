using System;
using System.Collections.Generic;

namespace NzbDrone.Core.MediaFiles
{
    public sealed class ComicPageComparer : IComparer<string>
    {
        public static readonly ComicPageComparer Instance = new();

        private static readonly char[] Separators = { '/', '\\' };

        public int Compare(string x, string y)
        {
            if (ReferenceEquals(x, y))
            {
                return 0;
            }

            if (x == null)
            {
                return -1;
            }

            if (y == null)
            {
                return 1;
            }

            var a = x.Split(Separators);
            var b = y.Split(Separators);

            for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
            {
                var order = Segment(a[i], b[i]);

                if (order != 0)
                {
                    return order;
                }
            }

            return a.Length != b.Length ? a.Length.CompareTo(b.Length) : Math.Sign(string.CompareOrdinal(x, y));
        }

        private static int Segment(string a, string b)
        {
            var i = 0;
            var j = 0;

            while (i < a.Length && j < b.Length)
            {
                var digitA = char.IsAsciiDigit(a[i]);
                var digitB = char.IsAsciiDigit(b[j]);

                if (digitA != digitB)
                {
                    return digitA ? -1 : 1;
                }

                var endA = Run(a, i, digitA);
                var endB = Run(b, j, digitB);
                var order = digitA ? Numbers(a.AsSpan(i, endA - i), b.AsSpan(j, endB - j)) : Text(a.AsSpan(i, endA - i), b.AsSpan(j, endB - j));

                if (order != 0)
                {
                    return order;
                }

                i = endA;
                j = endB;
            }

            return i < a.Length ? 1 : j < b.Length ? -1 : 0;
        }

        private static int Run(string text, int start, bool digits)
        {
            var end = start;

            while (end < text.Length && char.IsAsciiDigit(text[end]) == digits)
            {
                end++;
            }

            return end;
        }

        private static int Numbers(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
        {
            var x = a.TrimStart('0');
            var y = b.TrimStart('0');

            if (x.Length != y.Length)
            {
                return x.Length.CompareTo(y.Length);
            }

            var order = Math.Sign(x.SequenceCompareTo(y));

            return order != 0 ? order : a.Length.CompareTo(b.Length);
        }

        private static int Text(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
        {
            for (var k = 0; k < Math.Min(a.Length, b.Length); k++)
            {
                var order = Fold(a[k]).CompareTo(Fold(b[k]));

                if (order != 0)
                {
                    return Math.Sign(order);
                }
            }

            return a.Length.CompareTo(b.Length);
        }

        private static char Fold(char c) => c is >= 'A' and <= 'Z' ? (char)(c + 32) : c;
    }
}
