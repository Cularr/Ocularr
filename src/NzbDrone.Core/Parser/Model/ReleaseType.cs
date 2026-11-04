using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Parser.Model
{
    public enum ReleaseType
    {
        Unknown = 0,

        [FieldOption(label: "SingleEpisode")]
        SingleChapter = 1,

        [FieldOption(label: "MultiEpisode")]
        MultiChapter = 2,

        [FieldOption(label: "SeasonPack")]
        VolumePack = 3,

        [FieldOption(label: "MultiSeasonPack")]
        MultiVolumePack = 4
    }
}
