using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Comic
{
    public class Series : ModelBase
    {
        public Series()
        {
            Images = new List<MediaCover.MediaCover>();
            Genres = new List<string>();
            Creators = new List<Creator>();
            Tags = new HashSet<int>();
            Publishers = new List<SeriesPublisher>();
            OriginalLanguage = Language.English;
            Translations = new List<SeriesTranslation>();
            ExternalLinks = new List<ExternalLink>();
            AlternativeTitles = new List<AlternativeTitle>();
        }

        public Guid ForeignSeriesId { get; set; }

        public string Title { get; set; }
        public string CleanTitle { get; set; }
        public string SortTitle { get; set; }

        public SeriesStatusType Status { get; set; }
        public string Overview { get; set; }

        public ReleaseSchedule ReleaseSchedule { get; set; }

        public NewItemMonitorTypes MonitorNewItems { get; set; }
        public int QualityProfileId { get; set; }
        public int EditionProfileId { get; set; }
        public bool VolumeFolder { get; set; }
        public bool EditionFolder { get; set; }
        public DateTime? LastInfoSync { get; set; }

        // Average number of pages per chapter
        public int PagesPerChapter { get; set; }

        public SeriesType SeriesType { get; set; }

        public List<MediaCover.MediaCover> Images { get; set; }
        public Order Ordering { get; set; }

        public List<SeriesPublisher> Publishers { get; set; }
        public string ChapterTerm { get; set; }

        // Important for crossmapping and alternate titles
        public string TitleSlug { get; set; }
        public string Path { get; set; }
        public string PendingPath { get; set; }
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
        public LazyLoaded<WorkCollection> SelectedCollection { get; set; }
        public Language Language { get; set; }
        public Language OriginalLanguage { get; set; }
        public string OriginalTitle { get; set; }
        public string CleanOriginalTitle { get; set; }
        public List<SeriesTranslation> Translations { get; set; }
        public string MainTitle { get; set; }
        public string MainOverview { get; set; }
        public List<ExternalLink> ExternalLinks { get; set; }
        public List<AlternativeTitle> AlternativeTitles { get; set; }
        public string OriginalCountry { get; set; }
        public int? SelectedCollectionId { get; set; }
        public HashSet<int> Tags { get; set; }
        public AddSeriesOptions AddOptions { get; set; }

        public void Localize(IEnumerable<SeriesTranslation> translations)
        {
            var localised = translations?.FirstOrDefault(t => t.Language == Language);

            Title = localised?.Title ?? MainTitle;
            CleanTitle = Title.CleanSeriesTitle();
            SortTitle = SeriesTitleNormalizer.Normalize(Title, ForeignSeriesId);
            Overview = localised?.Overview.IsNotNullOrWhiteSpace() == true ? localised.Overview : MainOverview;
        }

        public override string ToString()
        {
            return string.Format("[{0}][{1}]", ForeignSeriesId, Title.NullSafe());
        }

        public List<string> GetPublisherNames()
        {
            return Publishers?.Select(p => p.Name).Distinct().ToList() ?? new List<string>();
        }

        public string GetPublisher(PublisherType type)
        {
            return Publishers?.FirstOrDefault(p => p.Type == type)?.Name;
        }

        public string GetMainPublisher()
        {
            return GetPublisher(PublisherType.Original) ?? Publishers?.FirstOrDefault()?.Name;
        }

        public void ApplyChanges(Series otherSeries)
        {
            ForeignSeriesId = otherSeries.ForeignSeriesId;

            Path = otherSeries.Path;
            QualityProfileId = otherSeries.QualityProfileId;
            EditionProfileId = otherSeries.EditionProfileId;

            VolumeFolder = otherSeries.VolumeFolder;
            EditionFolder = otherSeries.EditionFolder;
            MonitorNewItems = otherSeries.MonitorNewItems;

            SelectedCollectionId = otherSeries.SelectedCollectionId;
            RootFolderPath = otherSeries.RootFolderPath;
            Tags = otherSeries.Tags;
            AddOptions = otherSeries.AddOptions;

            Language = otherSeries.Language;
        }
    }
}
