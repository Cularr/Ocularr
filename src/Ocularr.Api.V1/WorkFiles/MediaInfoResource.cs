using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.WorkFiles
{
    public class MediaInfoResource : RestResource
    {
        public string? ContainerFormat { get; set; }
        public int PageCount { get; set; }

        public string? ImageFormat { get; set; }
        public int ImageWidth { get; set; }
        public int ImageHeight { get; set; }
        public string? Resolution { get; set; }
        public string? ColorProfile { get; set; }
        public string? Translation { get; set; }

        public string? QualitySource { get; set; }
        public string? Title { get; set; }
        public string? LanguageISO { get; set; }
        public string? Publisher { get; set; }
        public string? ContentRating { get; set; }
        public string? StoryArc { get; set; }
        public string? ScanInformation { get; set; }
        public bool IsRightToLeft { get; set; }
        public bool IsWebtoon { get; set; }
        public bool IsUpscaled { get; set; }
        public bool IsCoverToCover { get; set; }
        public string? ReadingDirection { get; set; }

        public string? Writers { get; set; }
        public string? Pencillers { get; set; }
        public string? Inkers { get; set; }
        public string? Colorists { get; set; }
        public string? Letterers { get; set; }
        public string? CoverArtists { get; set; }
        public string? Translators { get; set; }
    }

    public static class MediaInfoResourceMapper
    {
        public static MediaInfoResource? ToResource(this ComicMediaInfoModel? model, string sceneName)
        {
            if (model == null)
            {
                return null;
            }

            return new MediaInfoResource
            {
                // Container and basic info
                ContainerFormat = ComicInfoFormatter.FormatContainerFormat(model),
                PageCount = model.PageCount,

                // Image properties
                ImageFormat = ComicInfoFormatter.FormatImageFormat(model),
                ImageWidth = model.ImageWidth,
                ImageHeight = model.ImageHeight,
                Resolution = ComicInfoFormatter.FormatResolution(model),
                ColorProfile = ComicInfoFormatter.FormatColorProfile(model),
                Translation = ComicInfoFormatter.FormatTranslation(model),

                // Quality and metadata
                QualitySource = model.QualitySource.ToString(),
                Title = model.Title,
                LanguageISO = model.LanguageISO,
                Publisher = model.Publisher,
                ContentRating = model.ContentRating,
                StoryArc = model.StoryArc,
                ScanInformation = model.ScanInformation,
                IsRightToLeft = model.IsRightToLeft,
                IsWebtoon = model.IsWebtoon,
                IsUpscaled = model.IsUpscaled,
                IsCoverToCover = model.IsCoverToCover,
                ReadingDirection = ComicInfoFormatter.FormatReadingDirection(model),

                // Creators
                Writers = model.Writers,
                Pencillers = model.Pencillers,
                Inkers = model.Inkers,
                Colorists = model.Colorists,
                Letterers = model.Letterers,
                CoverArtists = model.CoverArtists,
                Translators = model.Translators
            };
        }
    }
}
