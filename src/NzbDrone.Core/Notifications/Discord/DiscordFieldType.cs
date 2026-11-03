namespace NzbDrone.Core.Notifications.Discord
{
    public enum DiscordGrabFieldType
    {
        Overview,
        Rating,
        Genres,
        Quality,
        Group,
        Size,
        Links,
        Release,
        Cover,
        Fanart,
        Indexer,
        CustomFormats,
        CustomFormatScore
    }

    public enum DiscordImportFieldType
    {
        Overview,
        Rating,
        Genres,
        Quality,
        Format,
        Group,
        Size,
        Languages,
        Pages,
        Links,
        Release,
        Cover,
        Fanart,
        CustomFormats,
        CustomFormatScore
    }

    public enum DiscordManualInteractionFieldType
    {
        Overview,
        Rating,
        Genres,
        Quality,
        Group,
        Size,
        Links,
        DownloadTitle,
        Cover,
        Fanart
    }
}
