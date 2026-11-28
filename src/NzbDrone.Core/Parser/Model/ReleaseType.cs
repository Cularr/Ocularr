using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Parser.Model
{
    public enum ReleaseType
    {
        Unknown = 0,

        [FieldOption(label: "SingleChapter")]
        SingleChapter = 1,

        [FieldOption(label: "MultiChapter")]
        MultiChapter = 2,

        [FieldOption(label: "VolumePack")]
        VolumePack = 3,

        [FieldOption(label: "MultiVolumePack")]
        MultiVolumePack = 4
    }
}
