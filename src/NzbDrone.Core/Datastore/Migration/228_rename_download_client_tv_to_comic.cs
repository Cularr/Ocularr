using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    [Migration(228)]
    public class rename_download_client_tv_to_comic : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            // Rename TV-named property keys in the stored JSON Settings blobs for all download clients.
            // The C# property names (which become JSON keys) have been renamed from Tv* to Comic*.
            Execute.Sql(
                "UPDATE \"DownloadClients\" " +
                "SET \"Settings\" = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(" +
                "    \"Settings\"," +
                "    '\"TvCategory\":', '\"ComicCategory\":')," +
                "    '\"TvImportedCategory\":', '\"ComicImportedCategory\":')," +
                "    '\"TvDirectory\":', '\"ComicDirectory\":')," +
                "    '\"RecentTvPriority\":', '\"RecentComicPriority\":')," +
                "    '\"OlderTvPriority\":', '\"OlderComicPriority\":')" +
                " WHERE \"Implementation\" IN (" +
                "    'Deluge', 'Nzbget', 'QBittorrent', 'Sabnzbd', 'RTorrent'," +
                "    'Transmission', 'UTorrent', 'NzbVortex', 'TorrentDownloadStation'," +
                "    'UsenetDownloadStation', 'TriblerDownloadClient'" +
                ")");

            // Also update stored default category string values for clients that had "tv-sonarr" or "tv".
            // Only update rows where the old default is still in use (not user-customised to something else).
            Execute.Sql(
                "UPDATE \"DownloadClients\" " +
                "SET \"Settings\" = REPLACE(\"Settings\", '\"ComicCategory\":\"tv-sonarr\"', '\"ComicCategory\":\"comics-ocularr\"')" +
                " WHERE \"Implementation\" IN ('Deluge', 'QBittorrent', 'RTorrent', 'Transmission', 'UTorrent')" +
                " AND \"Settings\" LIKE '%\"ComicCategory\":\"tv-sonarr\"%'");

            Execute.Sql(
                "UPDATE \"DownloadClients\" " +
                "SET \"Settings\" = REPLACE(\"Settings\", '\"ComicCategory\":\"tv\"', '\"ComicCategory\":\"comics\"')" +
                " WHERE \"Implementation\" IN ('Nzbget', 'Sabnzbd')" +
                " AND \"Settings\" LIKE '%\"ComicCategory\":\"tv\"%'");

            Execute.Sql(
                "UPDATE \"DownloadClients\" " +
                "SET \"Settings\" = REPLACE(\"Settings\", '\"ComicCategory\":\"TV Shows\"', '\"ComicCategory\":\"Comics\"')" +
                " WHERE \"Implementation\" = 'NzbVortex'" +
                " AND \"Settings\" LIKE '%\"ComicCategory\":\"TV Shows\"%'");

            // Rename AnimeCategories → MangaCategories in stored Newznab/Torznab indexer settings.
            Execute.Sql(
                "UPDATE \"Indexers\" " +
                "SET \"Settings\" = REPLACE(\"Settings\", '\"AnimeCategories\":', '\"MangaCategories\":')" +
                " WHERE \"Implementation\" IN ('Newznab', 'Torznab')");

            // Rename AnimeStandardFormatSearch → SequentialFormatSearch in stored indexer settings.
            // The C# property was renamed; existing stored JSON keys must be updated to match.
            Execute.Sql(
                "UPDATE \"Indexers\" " +
                "SET \"Settings\" = REPLACE(\"Settings\", '\"AnimeStandardFormatSearch\":', '\"SequentialFormatSearch\":')" +
                " WHERE \"Implementation\" IN ('Newznab', 'Torznab', 'Fanzub', 'Nyaa')");
        }
    }
}
