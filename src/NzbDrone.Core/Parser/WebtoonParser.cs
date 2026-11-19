using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Parser;

public static class WebtoonParser
{
    internal static readonly ReleaseMarker Marker = new("webtoon", p => p.Webtoon);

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
