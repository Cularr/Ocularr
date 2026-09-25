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
            Actors = new List<Actor>();
            Volumes = new List<Volume>();
            Tags = new HashSet<int>();
            OriginalLanguage = Language.English;
            MalIds = new HashSet<int>();
            AniListIds = new HashSet<int>();
        }

        // TODO: Rename to MangaBakaId
        public int TvdbId { get; set; } // To MbId (MangaBakaID)

        // TODO: Remove
        public int TvRageId { get; set; } // Del
        public int TvMazeId { get; set; } // Del
        public string ImdbId { get; set; } // Del
        public int TmdbId { get; set; } // Del

        // TODO: Remove
        public HashSet<int> MalIds { get; set; } // Del
        public HashSet<int> AniListIds { get; set; } // Del

        // TODO: Uncomment and implement. Here will external Ids be mapped.
        // public List<ExternalLink> Links { get; set; }
        /*
            public class ExternalLink : IEmbeddedDocument
            {
                public string Name { get; set; } // Name of the Site
                public Uri Url { get; set; } // Url to lead to
                public string Id { get; set; } // The external id
            }
        */

        public string Title { get; set; }
        public string CleanTitle { get; set; }
        public string SortTitle { get; set; }

        // TODO: Uncomment and implement
        // public List<AlternativeTitle> AlternativeTitles { get; set; }
        /*
            public class AlternativeTitle : IEmbeddedDocument
            {
                public Language Language { get; set; }
                public string Title { get; set; }
                public TitleType Type { get; set; } // Enum Romanized, Native or Alternative
            }
        */

        public SeriesStatusType Status { get; set; }
        public string Overview { get; set; }

        // TODO: Replace with ReleaseSchedule frequency enum: "Daily", "Weekly", "Monthly", "Yearly", "Irregular"
        public string ReleaseTime { get; set; } // Does not apply to manga/comic as they are more weekly scheduled or similar, not time based.

        public bool Monitored { get; set; }
        public NewItemMonitorTypes MonitorNewItems { get; set; }
        public int QualityProfileId { get; set; }
        public bool VolumeFolder { get; set; }
        public DateTime? LastInfoSync { get; set; }

        // TODO: Repurpose to average PageCount per Chapter.
        public int Runtime { get; set; } // Current Episode length in minutes.

        public List<MediaCover.MediaCover> Images { get; set; }
        public SeriesTypes SeriesType { get; set; }
        /*
            public enum SeriesType
            {
                Unknown = 0,
                Manga = 1,
                Comic = 2,
                Manhwa = 3,
                Manhua = 4,
                Webcomic = 5,
                GraphicNovel = 6,
                Other = 99
            }
        */

        // TODO: Repurpose for Publisher e.g. from HBO to Viz Media
        public string Network { get; set; }

        // Important for crossmapping
        public bool UseSceneNumbering { get; set; } // TODO: Rename? to what? UseScanNumbering? Let it stay for now.
        public string TitleSlug { get; set; }
        public string Path { get; set; }
        public int Year { get; set; }
        public Ratings Ratings { get; set; }
        public List<string> Genres { get; set; }

        // TODO: Remap to Creator
        public List<Actor> Actors { get; set; }
        /*
            public enum CreatorRole
            {
                Story = 0,
                Art = 1,
                Translator = 2,
                Editor = 3,
                Lettering = 4,
                Colorist = 5,
                CoverArtist = 6,
                OriginalCreator = 7,
                Assistant = 8
            }
            public class Creator : IEmbeddedDocument
            {
                public string Name { get; set; }
                public string OriginalName { get; set; }
                public List<CreatorRole> Role { get; set; } = new List<CreatorRole>();
            }
        */

        // TODO: Repurpose to ContentRating from API (safe, suggestive, erotic, pornographic)
        public string Certification { get; set; }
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
        public HashSet<int> Tags { get; set; }
        public AddSeriesOptions AddOptions { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}][{1}]", TvdbId, Title.NullSafe());
        }

        public void ApplyChanges(Series otherSeries)
        {
            TvdbId = otherSeries.TvdbId;

            Volumes = otherSeries.Volumes;
            Path = otherSeries.Path;
            QualityProfileId = otherSeries.QualityProfileId;

            VolumeFolder = otherSeries.VolumeFolder;
            Monitored = otherSeries.Monitored;
            MonitorNewItems = otherSeries.MonitorNewItems;

            SeriesType = otherSeries.SeriesType;
            RootFolderPath = otherSeries.RootFolderPath;
            Tags = otherSeries.Tags;
            AddOptions = otherSeries.AddOptions;
        }
    }
}
