using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Notifications.Telegram
{
    // Maintain the same values as MetadataLinkType

    public enum MetadataLinkPreviewType
    {
        [FieldOption(Label = "None")]
        None = -1,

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
