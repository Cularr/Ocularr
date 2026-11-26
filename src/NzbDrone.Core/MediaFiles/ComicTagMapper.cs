using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.MetronInfo;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicTagMapper
    {
        ComicTag FromComicInfo(ComicInfoModel comicInfo);
        ComicTag FromMetronInfo(MetronInfoModel metronInfo);
        ComicInfoModel ToComicInfo(ComicTag tag, ComicInfoModel existing, string linkSeparator);
        MetronInfoModel ToMetronInfo(ComicTag tag, Series series);
        void ReadMetronInfoFields(ComicTag tag, MetronInfoModel metronInfo);
    }

    public class ComicTagMapper : IComicTagMapper
    {
        public const string SpaceSeparator = " ";
        public const string CommaSeparator = ",";

        private readonly IMetronInfoMapper _metronInfoMapper;
        private readonly IMarkdownTextConverter _markdownTextConverter;

        public ComicTagMapper(IMetronInfoMapper metronInfoMapper, IMarkdownTextConverter markdownTextConverter)
        {
            _metronInfoMapper = metronInfoMapper;
            _markdownTextConverter = markdownTextConverter;
        }

        public ComicTag FromMetronInfo(MetronInfoModel metronInfo)
        {
            if (metronInfo == null)
            {
                return null;
            }

            var tag = FromComicInfo(_metronInfoMapper.ConvertToComicInfo(metronInfo));

            if (tag == null)
            {
                return null;
            }

            tag.Links = metronInfo.Urls?.Select(u => u.Url).Where(u => u.IsNotNullOrWhiteSpace()).ToList() ?? new();
            ReadMetronInfoFields(tag, metronInfo);

            return tag;
        }

        public void ReadMetronInfoFields(ComicTag tag, MetronInfoModel metronInfo)
        {
            tag.CollectionTitle = metronInfo.CollectionTitle;
            tag.Stories = metronInfo.Stories?.Select(s => s.Title).Where(t => t.IsNotNullOrWhiteSpace()).ToList() ?? new();
            tag.AlternativeNames = metronInfo.Series?.AlternativeNames?.Select(n => new ComicTagName(n.Name, n.Language)).ToList() ?? new();
        }

        public MetronInfoModel ToMetronInfo(ComicTag tag, Series series)
        {
            var metronInfo = _metronInfoMapper.ConvertFromComicInfo(ToComicInfo(tag, null, SpaceSeparator), series);

            if (metronInfo == null)
            {
                return null;
            }

            metronInfo.Urls = tag.Links.Select((l, i) => new MetronInfoUrl { Url = l, IsPrimary = i == 0 }).ToList();
            metronInfo.Stories = tag.Stories.Select(s => new MetronInfoStory { Title = s }).ToList();
            metronInfo.CollectionTitle = tag.CollectionTitle;

            if (metronInfo.Series != null)
            {
                metronInfo.Series.AlternativeNames = tag.AlternativeNames.Select(n => new MetronInfoAlternativeName { Name = n.Name, Language = n.Language }).ToList();
                metronInfo.Series.Summary = _markdownTextConverter.ToPlainText(metronInfo.Series.Summary);
            }

            return metronInfo;
        }

        public ComicTag FromComicInfo(ComicInfoModel comicInfo)
        {
            if (comicInfo == null)
            {
                return null;
            }

            return new ComicTag
            {
                Series = comicInfo.Series,
                Number = comicInfo.Number,
                Volume = comicInfo.Volume,
                Title = comicInfo.Title,
                Summary = comicInfo.Summary,
                Year = comicInfo.Year,
                Month = comicInfo.Month,
                Day = comicInfo.Day,
                Writer = comicInfo.Writer,
                Penciller = comicInfo.Penciller,
                Inker = comicInfo.Inker,
                Colorist = comicInfo.Colorist,
                Letterer = comicInfo.Letterer,
                CoverArtist = comicInfo.CoverArtist,
                Editor = comicInfo.Editor,
                Translator = comicInfo.Translator,
                Publisher = comicInfo.Publisher,
                Genre = comicInfo.Genre,
                PageCount = comicInfo.PageCount,
                LanguageISO = comicInfo.LanguageISO,
                Format = comicInfo.Format,
                BlackAndWhite = comicInfo.BlackAndWhite,
                Manga = comicInfo.Manga,
                ScanInformation = comicInfo.ScanInformation,
                AgeRating = comicInfo.AgeRating,
                StoryArc = comicInfo.StoryArc,
                StoryArcNumber = comicInfo.StoryArcNumber,
                GTIN = comicInfo.GTIN,
                Links = ReadLinks(comicInfo.Web),
                Notes = comicInfo.Notes,
                Characters = comicInfo.Characters,
                Teams = comicInfo.Teams,
                Locations = comicInfo.Locations,
                AlternateSeries = comicInfo.AlternateSeries,
                LocalizedSeries = comicInfo.LocalizedSeries,
                AlternateNumber = comicInfo.AlternateNumber,
                AlternateCount = comicInfo.AlternateCount,
                Count = comicInfo.Count,
                Imprint = comicInfo.Imprint,
                SeriesGroup = comicInfo.SeriesGroup,
                Tags = comicInfo.Tags,
                MainCharacterOrTeam = comicInfo.MainCharacterOrTeam,
                CommunityRating = comicInfo.CommunityRating,
                Review = comicInfo.Review
            };
        }

        public ComicInfoModel ToComicInfo(ComicTag tag, ComicInfoModel existing, string linkSeparator)
        {
            if (tag == null)
            {
                return null;
            }

            return new ComicInfoModel
            {
                Series = tag.Series,
                Number = tag.Number,
                Volume = tag.Volume,
                Title = tag.Title,
                Summary = tag.Summary,
                Year = tag.Year,
                Month = tag.Month,
                Day = tag.Day,
                Writer = tag.Writer,
                Penciller = tag.Penciller,
                Inker = tag.Inker,
                Colorist = tag.Colorist,
                Letterer = tag.Letterer,
                CoverArtist = tag.CoverArtist,
                Editor = tag.Editor,
                Translator = tag.Translator,
                Publisher = tag.Publisher,
                Genre = tag.Genre,
                PageCount = tag.PageCount,
                Pages = existing?.Pages,
                LanguageISO = tag.LanguageISO,
                Format = tag.Format,
                BlackAndWhite = tag.BlackAndWhite,
                Manga = tag.Manga,
                ScanInformation = tag.ScanInformation,
                AgeRating = tag.AgeRating,
                StoryArc = tag.StoryArc,
                StoryArcNumber = tag.StoryArcNumber,
                GTIN = tag.GTIN,
                Web = tag.Links?.Count > 0 ? string.Join(linkSeparator, tag.Links) : null,
                Notes = tag.Notes,
                Characters = tag.Characters,
                Teams = tag.Teams,
                Locations = tag.Locations,
                AlternateSeries = tag.AlternateSeries,
                LocalizedSeries = tag.LocalizedSeries,
                AlternateNumber = tag.AlternateNumber,
                AlternateCount = tag.AlternateCount,
                Count = tag.Count,
                Imprint = tag.Imprint,
                SeriesGroup = tag.SeriesGroup,
                Tags = tag.Tags,
                MainCharacterOrTeam = tag.MainCharacterOrTeam,
                CommunityRating = tag.CommunityRating,
                Review = tag.Review,
                OtherElements = existing?.OtherElements
            };
        }

        private static List<string> ReadLinks(string web)
        {
            var links = new List<ExternalLink>();

            ComicMetadataLinks.ReadUrls(web, links, false);

            return links.Select(l => l.Url).ToList();
        }
    }
}
