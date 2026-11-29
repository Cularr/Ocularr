using System.Text.RegularExpressions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Parser;

public static class WebtoonParser
{
    private static readonly Regex LongStripNotationRegex = new(@"\{Digital(?:-Compilation)?\}", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    internal static readonly ReleaseMarker Marker = new("webtoon", p => p.Webtoon, LongStripNotationRegex);

    public static bool HasWebtoonMarker(LocalWork localWork)
    {
        return Marker.HasMarker(localWork);
    }

    public static bool IsInWebtoonFolder(string path)
    {
        return Marker.IsInFolder(path);
    }

    public static bool IsWebtoon(string title)
    {
        return Marker.IsMatch(title);
    }

    public static string RemoveWebtoonMarkers(string title)
    {
        return Marker.Remove(title);
    }
}
