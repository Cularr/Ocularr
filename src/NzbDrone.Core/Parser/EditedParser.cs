using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Parser;

public static class EditedParser
{
    internal static readonly ReleaseMarker Marker = new(@"(?<=[(\[])(?-i:ED)(?:-[^)\]]*)?(?=[)\]])", p => p.Edited);

    public static bool IsEdited(string title)
    {
        return Marker.IsMatch(title);
    }

    public static bool HasEditedMarker(LocalWork localWork)
    {
        return Marker.HasMarker(localWork);
    }
}
