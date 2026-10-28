using System;
using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.History
{
    public class ChapterHistory : ModelBase
    {
        public const string DOWNLOAD_CLIENT = "downloadClient";
        public const string SERIES_MATCH_TYPE = "seriesMatchType";
        public const string RELEASE_SOURCE = "releaseSource";
        public const string RELEASE_GROUP = "releaseGroup";
        public const string SIZE = "size";
        public const string INDEXER = "indexer";

        public ChapterHistory()
        {
            Data = new Dictionary<string, string>();
        }

        public int WorkId { get; set; }
        public int SeriesId { get; set; }
        public string SourceTitle { get; set; }
        public QualityModel Quality { get; set; }
        public DateTime Date { get; set; }
        public Work Work { get; set; }
        public Series Series { get; set; }
        public ChapterHistoryEventType EventType { get; set; }
        public Dictionary<string, string> Data { get; set; }
        public List<Language> Languages { get; set; }
        public string DownloadId { get; set; }
    }

    public enum ChapterHistoryEventType
    {
        Unknown = 0,
        Grabbed = 1,
        SeriesFolderImported = 2,
        DownloadFolderImported = 3,
        DownloadFailed = 4,
        WorkFileDeleted = 5,
        WorkFileRenamed = 6,
        DownloadIgnored = 7,
        WorkFileRetagged = 8
    }
}
