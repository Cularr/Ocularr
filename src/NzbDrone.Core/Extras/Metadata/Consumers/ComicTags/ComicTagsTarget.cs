using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Extras.Metadata.Consumers.ComicTags
{
    public enum ComicTagsTarget
    {
        [FieldOption(label: "ComicTagsTargetGeneric")]
        Generic = 0,

        [FieldOption(label: "ComicTagsTargetKavita")]
        Kavita = 1,

        [FieldOption(label: "ComicTagsTargetKomga")]
        Komga = 2
    }
}
