using System.Collections.Generic;

namespace NzbDrone.Core.MetadataSource.Gutter.Resource
{
    public class AlternativeTitleResource
    {
        public string Title { get; set; }
        public int TitleType { get; set; }
        public string Comment { get; set; }
        public int? VolumeNumber { get; set; }
        public int? SceneVolumeNumber { get; set; }
    }

    public class CreatorResource
    {
        public string Name { get; set; }
        public List<string> Roles { get; set; }
    }

    public class ExternalLinkResource
    {
        public string Name { get; set; }
        public string ExternalId { get; set; }
        public string Url { get; set; }
        public int RelationshipType { get; set; }
    }

    public class VolumeResource
    {
        public VolumeResource()
        {
            Images = new List<ImageResource>();
        }

        public int VolumeNumber { get; set; }
        public string Name { get; set; }
        public List<ImageResource> Images { get; set; }
    }

    public class SeriesResource
    {
        public SeriesResource()
        {
            AlternativeTitles = [];
            Creators = [];
            Images = [];
            ExternalLinks = [];
            Volumes = [];
            Chapters = [];
            Tags = [];
        }

        public int SeriesId { get; set; }
        public string Title { get; set; }
        public string Overview { get; set; }
        public string Slug { get; set; }
        public string OriginalLanguage { get; set; }
        public string Type { get; set; }
        public string FirstReleased { get; set; }
        public string LastReleased { get; set; }
        public string Status { get; set; }
        public string ContentRating { get; set; }
        public int? PagesPerChapter { get; set; }

        public RatingResource Rating { get; set; }

        public List<string> Tags { get; set; }
        public List<AlternativeTitleResource> AlternativeTitles { get; set; }
        public List<CreatorResource> Creators { get; set; }
        public List<ImageResource> Images { get; set; }
        public List<ExternalLinkResource> ExternalLinks { get; set; }
        public List<VolumeResource> Volumes { get; set; }
        public List<ChapterResource> Chapters { get; set; }
    }

    public class SearchResults
    {
        public List<SeriesResource> Records { get; set; }
    }

    public class SearchResponse
    {
        public string Status { get; set; }
        public SearchResults Results { get; set; }
    }
}
