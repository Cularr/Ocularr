using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Notifications
{
    public enum MetadataLinkType
    {
        [FieldOption(Label = "MangaBaka")]
        MangaBaka = 0,

        [FieldOption(Label = "AniList")]
        AniList = 1,

        [FieldOption(Label = "MyAnimeList")]
        MyAnimeList = 2,

        [FieldOption(Label = "MangaUpdates")]
        MangaUpdates = 3
    }
}
