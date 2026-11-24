using System;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicTagReader
    {
        void Apply(ComicMediaInfoModel model, ComicMetadata metadata);
        void ApplyBlackAndWhite(ComicMediaInfoModel model, ComicInfoModel info);
    }

    public class ComicTagReader : IComicTagReader
    {
        public void Apply(ComicMediaInfoModel model, ComicMetadata metadata)
        {
            if (metadata.HasMetronInfo)
            {
                PopulateFromMetronInfo(model, metadata.MetronInfo);
            }
            else if (metadata.HasComicInfo)
            {
                PopulateFromComicInfo(model, metadata.ComicInfo);
            }

            model.ScanInformation ??= metadata.ComicInfo?.ScanInformation;
            model.Translators ??= metadata.ComicInfo?.Translator;
            model.ReleaseGroup = ComicMarkers.ParseReleaseGroup(model.ScanInformation) ?? ComicMarkers.ParseReleaseGroup(metadata.MetronInfo?.Notes);
            model.TranslationType = ReadTranslationType(metadata, model.ScanInformation);
            model.IsUpscaled = UpscaleParser.IsUpscaled(model.ScanInformation) || UpscaleParser.IsUpscaled(metadata.MetronInfo?.Notes);
            model.IsCoverToCover = IsCoverToCover(metadata, model.ScanInformation);
        }

        public void ApplyBlackAndWhite(ComicMediaInfoModel model, ComicInfoModel info)
        {
            if (model.ColorProfile == ComicColorProfile.Unknown && info?.BlackAndWhite?.Equals("Yes", StringComparison.OrdinalIgnoreCase) == true)
            {
                model.ColorProfile = ComicColorProfile.Grayscale;
            }
        }

        private static TranslationType ReadTranslationType(ComicMetadata metadata, string scanInformation)
        {
            var translationType = TranslationParser.ParseTranslationType(scanInformation);

            return translationType != TranslationType.Unknown ? translationType : TranslationParser.ParseTranslationType(metadata.MetronInfo?.Notes);
        }

        private static bool IsCoverToCover(ComicMetadata metadata, string scanInformation)
        {
            return metadata.ComicInfo?.Pages?.Any(p => p.Type == ComicPageType.Advertisement) == true ||
                   CoverToCoverParser.IsCoverToCover(scanInformation) ||
                   CoverToCoverParser.IsCoverToCover(metadata.MetronInfo?.Notes);
        }

        private void PopulateFromComicInfo(ComicMediaInfoModel model, ComicInfoModel info)
        {
            model.Title = info.Title;
            model.LanguageISO = info.LanguageISO;
            model.Publisher = info.Publisher;
            model.ContentRating = info.AgeRating;
            model.StoryArc = info.StoryArc;
            model.ScanInformation = info.ScanInformation;
            model.Writers = info.Writer;
            model.Pencillers = info.Penciller;
            model.Inkers = info.Inker;
            model.Colorists = info.Colorist;
            model.Letterers = info.Letterer;
            model.CoverArtists = info.CoverArtist;
            model.Translators = info.Translator;
            model.IsRightToLeft = info.Manga?.Equals("YesAndRightToLeft", StringComparison.OrdinalIgnoreCase) == true;

            model.Series = info.Series;
            model.Volume = info.Volume;
            model.Number = info.Number;

            model.QualitySource = DetermineQualitySource(info.Format, info.ScanInformation);
        }

        private void PopulateFromMetronInfo(ComicMediaInfoModel model, MetronInfoModel info)
        {
            model.LanguageISO = info.Series?.Language;
            model.Publisher = info.Publisher?.Name;

            if (info.Series != null)
            {
                model.Series = info.Series.Name;

                if (info.Series.Format.IsNotNullOrWhiteSpace())
                {
                    model.QualitySource = DetermineQualitySourceFromMetronFormat(info.Series.Format);
                }
            }

            model.Volume = info.MangaVolumeNumber ?? info.Series?.Volume;
            model.Number = info.Number;

            if (info.Stories?.Count > 0)
            {
                model.Title = info.Stories[0].Title;
            }

            if (info.Arcs?.Count > 0)
            {
                model.StoryArc = string.Join(", ", info.Arcs.Select(a => a.Name));
            }

            model.ContentRating = FormatMetronAgeRating(info.AgeRating);

            if (info.Credits?.Count > 0)
            {
                var credits = new ComicInfoModel();
                MetronInfoMapper.MapMetronCreditsToComicInfo(info, credits);

                model.Writers = credits.Writer;
                model.Pencillers = credits.Penciller;
                model.Inkers = credits.Inker;
                model.Colorists = credits.Colorist;
                model.Letterers = credits.Letterer;
                model.CoverArtists = credits.CoverArtist;
                model.Translators = credits.Translator;
            }

            if (info.MangaVolume.IsNotNullOrWhiteSpace())
            {
                model.IsRightToLeft = true;
            }
        }

        private static QualitySource DetermineQualitySourceFromMetronFormat(string format) => format switch
        {
            MetronSeriesFormat.DigitalChapter => QualitySource.Digital,
            MetronSeriesFormat.GraphicNovel => QualitySource.Retail,
            MetronSeriesFormat.Hardcover => QualitySource.Retail,
            MetronSeriesFormat.Omnibus => QualitySource.Retail,
            MetronSeriesFormat.TradePaperback => QualitySource.Retail,
            _ => QualitySource.Unknown
        };

        private static string FormatMetronAgeRating(MetronAgeRating rating) => rating switch
        {
            MetronAgeRating.Everyone => "Everyone",
            MetronAgeRating.Teen => "Teen",
            MetronAgeRating.TeenPlus => "Teen Plus",
            MetronAgeRating.Mature => "Mature 17+",
            MetronAgeRating.Explicit => "Explicit",
            MetronAgeRating.Adult => "Adults Only 18+",
            _ => null
        };

        private static QualitySource DetermineQualitySource(string format, string scanInfo)
        {
            if (format.IsNotNullOrWhiteSpace())
            {
                var f = format.ToLowerInvariant();

                if (f.Contains("digital"))
                {
                    return QualitySource.Digital;
                }

                if (f.Contains("webrip") || f.Contains("web"))
                {
                    return QualitySource.WebRip;
                }

                if (f.Contains("retail"))
                {
                    return QualitySource.Retail;
                }

                if (f.Contains("master"))
                {
                    return QualitySource.Master;
                }

                if (f.Contains("hybrid"))
                {
                    return QualitySource.Hybrid;
                }
            }

            return ComicMarkers.RemoveFrom(scanInfo).Any(char.IsLetterOrDigit) ? QualitySource.Scan : QualitySource.Unknown;
        }
    }
}
