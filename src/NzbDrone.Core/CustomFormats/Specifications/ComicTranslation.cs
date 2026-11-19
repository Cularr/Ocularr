using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.CustomFormats
{
    public enum ComicTranslation
    {
        [FieldOption(label: "FanTranslation")]
        Fan = 1,

        [FieldOption(label: "MachineTranslation")]
        Machine = 2
    }
}
