using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Parser.Model
{
    public class RemoteChapter
    {
        public ReleaseInfo Release { get; set; }
        public ParsedChapterInfo ParsedChapterInfo { get; set; }
        public SceneMapping SceneMapping { get; set; }
        public int? MappedVolumeNumber { get; set; }
        public Series Series { get; set; }
        public List<Chapter> Chapters { get; set; }
        public bool ChapterRequested { get; set; }
        public bool DownloadAllowed { get; set; }
        public TorrentSeedConfiguration SeedConfiguration { get; set; }
        public List<CustomFormat> CustomFormats { get; set; }
        public int CustomFormatScore { get; set; }
        public SeriesMatchType SeriesMatchType { get; set; }
        public List<Language> Languages { get; set; }
        public ReleaseSourceType ReleaseSource { get; set; }

        public RemoteChapter()
        {
            Chapters = new List<Chapter>();
            CustomFormats = new List<CustomFormat>();
            Languages = new List<Language>();
        }

        public bool IsRecentChapter()
        {
            return Chapters.Any(e => e.ReleaseDateUtc >= DateTime.UtcNow.Date.AddDays(-14));
        }

        public override string ToString()
        {
            return Release.Title;
        }
    }

    public enum ReleaseSourceType
    {
        Unknown = 0,
        Rss = 1,
        Search = 2,
        UserInvokedSearch = 3,
        InteractiveSearch = 4,
        ReleasePush = 5
    }
}
