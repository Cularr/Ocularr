using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.CustomFormats
{
    public enum EditionReleaseGroupMode
    {
        [FieldOption(label: "MostUsed")]
        MostUsed = 0,

        [FieldOption(label: "LastUsed")]
        LastUsed = 1
    }
}
