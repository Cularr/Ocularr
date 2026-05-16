using System;
using System.Collections.Generic;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Profiles.Qualities;

namespace NzbDrone.Core.Comic
{
    public class Series : ModelBase
    {
        public Series()
        {
            Images = new List<MediaCover.MediaCover>();
            Genres = new List<string>();
            Creators = new List<Creator>();
            Volumes = new List<Volume>();
            Tags = new HashSet<int>();
            Publishers = new List<string>();
            OriginalLanguage = Language.English;
        }

        // TODO: Rename to MangaBakaId
        public int BakaId { get; set; } // To MbId (MangaBakaID)

        public string Title { get; set; }
        public string CleanTitle { get; set; }
        public string SortTitle { get; set; }

        public SeriesStatusType Status { get; set; }
        public string Overview { get; set; }

        public ReleaseSchedule ReleaseSchedule { get; set; }

        public bool Monitored { get; set; }
        public NewItemMonitorTypes MonitorNewItems { get; set; }
        public int QualityProfileId { get; set; }
        public bool VolumeFolder { get; set; }
        public DateTime? LastInfoSync { get; set; }

        // Average number of pages per chapter
        public int PagesPerChapter { get; set; }

        public SeriesType SeriesType { get; set; }

        public List<MediaCover.MediaCover> Images { get; set; }
        public Order Ordering { get; set; }

        public List<string> Publishers { get; set; }

        // Important for crossmapping and alternate titles
        public bool UseSceneNumbering { get; set; }
        public string TitleSlug { get; set; }
        public string Path { get; set; }
        public int Year { get; set; }
        public Ratings Ratings { get; set; }
        public List<string> Genres { get; set; }

        public List<Creator> Creators { get; set; }

        // (safe, suggestive, erotic, pornographic)
        public string ContentRating { get; set; }
        public string RootFolderPath { get; set; }
        public DateTime Added { get; set; }

        // TODO: Rename to FirstPublicationDate
        public DateTime? FirstReleased { get; set; }

        // TODO: Rename to LatestPublicationDate
        public DateTime? LastReleased { get; set; }

        public LazyLoaded<QualityProfile> QualityProfile { get; set; }
        public Language OriginalLanguage { get; set; }
        public string OriginalCountry { get; set; }
        public List<Volume> Volumes { get; set; }
        public int? SelectedCollectionId { get; set; }
        public HashSet<int> Tags { get; set; }
        public AddSeriesOptions AddOptions { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}][{1}]", BakaId, Title.NullSafe());
        }

        public void ApplyChanges(Series otherSeries)
        {
            BakaId = otherSeries.BakaId;

            Volumes = otherSeries.Volumes;
            Path = otherSeries.Path;
            QualityProfileId = otherSeries.QualityProfileId;

            VolumeFolder = otherSeries.VolumeFolder;
            Monitored = otherSeries.Monitored;
            MonitorNewItems = otherSeries.MonitorNewItems;

            Ordering = otherSeries.Ordering;
            SelectedCollectionId = otherSeries.SelectedCollectionId;
            RootFolderPath = otherSeries.RootFolderPath;
            Tags = otherSeries.Tags;
            AddOptions = otherSeries.AddOptions;
        }
    }
}
