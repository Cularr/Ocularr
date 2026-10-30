using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Parser.Model
{
    public enum ReleaseType
    {
        Unknown = 0,

        [FieldOption(label: "Single Chapter")]
        SingleChapter = 1,

        [FieldOption(label: "Multi-Chapter")]
        MultiChapter = 2,

        [FieldOption(label: "Volume Pack")]
        VolumePack = 3,

        [FieldOption(label: "Multi-Volume Pack")]
        MultiVolumePack = 4
    }
}
