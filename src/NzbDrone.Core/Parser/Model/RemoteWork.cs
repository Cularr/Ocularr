using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Parser.Model
{
    public class RemoteWork
    {
        public ReleaseInfo Release { get; set; }
        public ParsedWorkInfo ParsedWorkInfo { get; set; }
        public Series Series { get; set; }
        public List<Series> AmbiguousSeries { get; set; } = new List<Series>();
        public List<Work> Works { get; set; }
        public SeriesWorks SeriesWorks { get; set; }
        public SeriesWorks SharedSeriesWorks { get; set; }
        public bool ChapterRequested { get; set; }
        public bool DownloadAllowed { get; set; }
        public TorrentSeedConfiguration SeedConfiguration { get; set; }
        public List<CustomFormat> CustomFormats { get; set; }
        public int CustomFormatScore { get; set; }
        public SeriesMatchType SeriesMatchType { get; set; }
        public List<Language> Languages { get; set; }
        public ReleaseSourceType ReleaseSource { get; set; }
        public List<decimal> MappedChapterNumbers => ParsedWorkInfo.GetMappedNumbers(ParsedWorkInfo.AbsoluteChapterNumbers.Concat(ParsedWorkInfo.ChapterNumbers ?? []).Distinct(), Works);
        public ParsedWorkInfo ChapterPartInfo => ParsedWorkInfo?.IsTakenByWork(Works) == true ? null : ParsedWorkInfo;

        public RemoteWork()
        {
            Works = new List<Work>();
            CustomFormats = new List<CustomFormat>();
            Languages = new List<Language>();
        }

        public bool IsRecentWork()
        {
            return Works.Any(e => e.ReleaseDateUtc >= DateTime.UtcNow.Date.AddDays(-14));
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
