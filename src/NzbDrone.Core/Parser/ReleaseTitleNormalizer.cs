using System;
using System.Linq;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Parser;

public static class ReleaseTitleNormalizer
{
    private const char IdeographicSpace = '\u3000';
    private const int FullWidthOffset = 0xFEE0;

    public static string NormalizeDigits(string title)
    {
        return Map(title, c => c == IdeographicSpace || c is >= '\uFF10' and <= '\uFF19');
    }

    public static string NormalizeWidth(string title)
    {
        return Map(title, c => c == IdeographicSpace || c is >= '\uFF01' and <= '\uFF5E');
    }

    private static string Map(string title, Func<char, bool> isFullWidth)
    {
        if (title.IsNullOrWhiteSpace() || !title.Any(isFullWidth))
        {
            return title;
        }

        return string.Create(title.Length, title, (span, source) =>
        {
            for (var i = 0; i < source.Length; i++)
            {
                var c = source[i];
                span[i] = !isFullWidth(c) ? c : c == IdeographicSpace ? ' ' : (char)(c - FullWidthOffset);
            }
        });
    }
}
