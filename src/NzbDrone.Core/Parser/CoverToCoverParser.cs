using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Parser;

public static class CoverToCoverParser
{
    internal static readonly ReleaseMarker Marker = new("c2ce?|ctc", p => p.CoverToCover);

    public static bool IsCoverToCover(string title)
    {
        return Marker.IsMatch(title);
    }

    public static bool HasCoverToCoverMarker(LocalWork localWork)
    {
        return Marker.HasMarker(localWork);
    }

    public static bool IsInCoverToCoverFolder(string path)
    {
        return Marker.IsInFolder(path);
    }

    public static string RemoveCoverToCoverMarkers(string title)
    {
        return Marker.Remove(title);
    }
}
