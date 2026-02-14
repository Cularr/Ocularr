using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using NLog;
using NzbDrone.Common;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tags;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Xbmc
{
    public class XbmcMetadata : MetadataBase<XbmcMetadataSettings>
    {
        private readonly Logger _logger;
        private readonly IMapCoversToLocal _mediaCoverService;
        private readonly ITagRepository _tagRepo;
        private readonly IDetectXbmcNfo _detectNfo;
        private readonly IDiskProvider _diskProvider;
        private readonly IExternalLinkService _externalLinkService;

        public XbmcMetadata(IDetectXbmcNfo detectNfo,
                            IDiskProvider diskProvider,
                            IMapCoversToLocal mediaCoverService,
                            ITagRepository tagRepo,
                            IExternalLinkService externalLinkService,
                            Logger logger)
        {
            _logger = logger;
            _mediaCoverService = mediaCoverService;
            _tagRepo = tagRepo;
            _diskProvider = diskProvider;
            _detectNfo = detectNfo;
            _externalLinkService = externalLinkService;
        }

        private static readonly Regex SeriesImagesRegex = new Regex(@"^(?<type>poster|banner|fanart)\.(?:png|jpg)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex VolumeImagesRegex = new Regex(@"^volume(?<volume>\d{2,}|-all|-specials)-(?<type>poster|banner|fanart)\.(?:png|jpg)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ChapterImageRegex = new Regex(@"-thumb\.(?:png|jpg)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public override string Name => "Kodi (XBMC) / Emby";

        public override string GetFilenameAfterMove(Series series, ChapterFile chapterFile, MetadataFile metadataFile)
        {
            var chapterFilePath = Path.Combine(series.Path, chapterFile.RelativePath);

            if (metadataFile.Type == MetadataType.ChapterImage)
            {
                return GetChapterImageFilename(chapterFilePath);
            }

            if (metadataFile.Type == MetadataType.ChapterMetadata)
            {
                return GetChapterMetadataFilename(chapterFilePath);
            }

            _logger.Debug("Unknown chapter file metadata: {0}", metadataFile.RelativePath);
            return Path.Combine(series.Path, metadataFile.RelativePath);
        }

        public override MetadataFile FindMetadataFile(Series series, string path)
        {
            var filename = Path.GetFileName(path);

            if (filename == null)
            {
                return null;
            }

            var metadata = new MetadataFile
            {
                SeriesId = series.Id,
                Consumer = GetType().Name,
                RelativePath = series.Path.GetRelativePath(path)
            };

            if (SeriesImagesRegex.IsMatch(filename))
            {
                metadata.Type = MetadataType.SeriesImage;
                return metadata;
            }

            var volumeMatch = VolumeImagesRegex.Match(filename);

            if (volumeMatch.Success)
            {
                metadata.Type = MetadataType.VolumeImage;

                var volumeNumberMatch = volumeMatch.Groups["volume"].Value;

                if (volumeNumberMatch.Contains("specials"))
                {
                    metadata.VolumeNumber = 0;
                }
                else if (int.TryParse(volumeNumberMatch, out var volumeNumber))
                {
                    metadata.VolumeNumber = volumeNumber;
                }
                else
                {
                    return null;
                }

                return metadata;
            }

            if (ChapterImageRegex.IsMatch(filename))
            {
                metadata.Type = MetadataType.ChapterImage;
                return metadata;
            }

            if (filename.Equals("tvshow.nfo", StringComparison.OrdinalIgnoreCase))
            {
                metadata.Type = MetadataType.SeriesMetadata;
                return metadata;
            }

            var parseResult = Parser.Parser.ParseTitle(filename);

            if (parseResult != null &&
                !parseResult.FullVolume &&
                Path.GetExtension(filename).Equals(".nfo", StringComparison.OrdinalIgnoreCase) &&
                _detectNfo.IsXbmcNfoFile(path))
            {
                metadata.Type = MetadataType.ChapterMetadata;
                return metadata;
            }

            return null;
        }

        public override MetadataFileResult SeriesMetadata(Series series, SeriesMetadataReason reason)
        {
            if (reason == SeriesMetadataReason.ChaptersImported)
            {
                return null;
            }

            var xmlResult = string.Empty;

            if (Settings.SeriesMetadata)
            {
                _logger.Debug("Generating Series Metadata for: {0}", series.Title);

                var tvShow = new XElement("tvshow");

                tvShow.Add(new XElement("title", series.Title));

                if (series.Ratings != null && series.Ratings.Votes > 0)
                {
                    tvShow.Add(new XElement("rating", series.Ratings.Value));
                }

                tvShow.Add(new XElement("plot", series.Overview));
                tvShow.Add(new XElement("mpaa", series.ContentRating));
                tvShow.Add(new XElement("id", series.BakaId));

                var uniqueId = new XElement("uniqueid", series.BakaId);
                uniqueId.SetAttributeValue("type", "baka");
                uniqueId.SetAttributeValue("default", true);
                tvShow.Add(uniqueId);

                var imdbIdValue = _externalLinkService.FindBySeriesIdAndName(series.Id, "IMDb")?.ExternalId;
                if (imdbIdValue.IsNotNullOrWhiteSpace())
                {
                    var imdbId = new XElement("uniqueid", imdbIdValue);
                    imdbId.SetAttributeValue("type", "imdb");
                    tvShow.Add(imdbId);
                }

                var tmdbIdValue = _externalLinkService.FindBySeriesIdAndName(series.Id, "TMDB")?.ExternalId;
                if (tmdbIdValue.IsNotNullOrWhiteSpace())
                {
                    var tmdbId = new XElement("uniqueid", tmdbIdValue);
                    tmdbId.SetAttributeValue("type", "tmdb");
                    tvShow.Add(tmdbId);
                }

                var tvMazeIdValue = _externalLinkService.FindBySeriesIdAndName(series.Id, "TVMaze")?.ExternalId;
                if (tvMazeIdValue.IsNotNullOrWhiteSpace())
                {
                    var tvMazeId = new XElement("uniqueid", tvMazeIdValue);
                    tvMazeId.SetAttributeValue("type", "tvmaze");
                    tvShow.Add(tvMazeId);
                }

                foreach (var genre in series.Genres)
                {
                    tvShow.Add(new XElement("genre", genre));
                }

                if (series.Tags.Any())
                {
                    var tags = _tagRepo.GetTags(series.Tags);

                    foreach (var tag in tags)
                    {
                        tvShow.Add(new XElement("tag", tag.Label));
                    }
                }

                tvShow.Add(new XElement("status", series.Status));

                if (series.FirstReleased.HasValue)
                {
                    tvShow.Add(new XElement("premiered", series.FirstReleased.Value.ToString("yyyy-MM-dd")));
                }

                // Add support for Jellyfin's "enddate" tag
                if (series.Status == SeriesStatusType.Completed && series.LastReleased.HasValue)
                {
                    tvShow.Add(new XElement("enddate", series.LastReleased.Value.ToString("yyyy-MM-dd")));
                }

                tvShow.Add(new XElement("publisher", series.Publishers.FirstOrDefault()));

                // Note: Keeping MetadataServices for now, even if not usefull.
                foreach (var creator in series.Creators)
                {
                    var xmlActor = new XElement("actor",
                        new XElement("name", creator.Name),
                        new XElement("role", string.Join(", ", creator.Roles)));

                    if (creator.Images.Any())
                    {
                        xmlActor.Add(new XElement("thumb", creator.Images.First().RemoteUrl));
                    }

                    tvShow.Add(xmlActor);
                }

                if (Settings.SeriesMetadataChapterGuide)
                {
                    var chapterGuide = new KodiChapterGuide(series, _externalLinkService);
                    var serializerSettings = STJson.GetSerializerSettings();
                    serializerSettings.WriteIndented = false;

                    tvShow.Add(new XElement("chapterguide", JsonSerializer.Serialize(chapterGuide, serializerSettings)));
                }

                var doc = new XDocument(tvShow)
                {
                    Declaration = new XDeclaration("1.0", "UTF-8", "yes"),
                };

                var sb = new StringBuilder();
                using var sw = new Utf8StringWriter();
                using var xw = XmlWriter.Create(sw, new XmlWriterSettings
                {
                    Encoding = Encoding.UTF8,
                    Indent = true
                });

                doc.Save(xw);
                xw.Flush();

                xmlResult += sw.ToString();
            }

            if (Settings.SeriesMetadataUrl)
            {
                if (Settings.SeriesMetadata)
                {
                    xmlResult += Environment.NewLine;
                }

                xmlResult += "https://www.thebaka.com/?tab=series&id=" + series.BakaId;
            }

            return xmlResult.IsNullOrWhiteSpace() ? null : new MetadataFileResult("tvshow.nfo", xmlResult);
        }

        public override MetadataFileResult ChapterMetadata(Series series, ChapterFile chapterFile)
        {
            if (!Settings.ChapterMetadata)
            {
                return null;
            }

            _logger.Debug("Generating Chapter Metadata for: {0}", Path.Combine(series.Path, chapterFile.RelativePath));

            var watched = GetExistingWatchedStatus(series, chapterFile.RelativePath);

            var xws = new XmlWriterSettings
            {
                Encoding = Encoding.UTF8,
                Indent = true,
                ConformanceLevel =  ConformanceLevel.Fragment
            };

            using var sw = new Utf8StringWriter();
            using var xw = XmlWriter.Create(sw, xws);

            xw.WriteProcessingInstruction("xml", "version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"");

            foreach (var chapter in chapterFile.Chapters.Value)
            {
                var image = chapter.Images.SingleOrDefault(i => i.CoverType == MediaCoverTypes.Screenshot);

                var details = new XElement("chapterdetails");
                details.Add(new XElement("title", chapter.Title));
                details.Add(new XElement("volume", chapter.VolumeNumber));
                details.Add(new XElement("chapter", chapter.ChapterNumber));
                details.Add(new XElement("released", chapter.ReleaseDate));
                details.Add(new XElement("plot", chapter.Overview));

                if (chapter.VolumeNumber == 0 && chapter.ReleasedAfterVolumeNumber.HasValue)
                {
                    details.Add(new XElement("displayaftervolume", chapter.ReleasedAfterVolumeNumber));
                }
                else if (chapter.VolumeNumber == 0 && chapter.ReleasedBeforeVolumeNumber.HasValue)
                {
                    details.Add(new XElement("displayvolume", chapter.ReleasedBeforeVolumeNumber));
                    details.Add(new XElement("displaychapter", chapter.ReleasedBeforeChapterNumber ?? -1));
                }

                var bakaId = new XElement("uniqueid", chapter.BakaId);
                bakaId.SetAttributeValue("type", "baka");
                bakaId.SetAttributeValue("default", true);
                details.Add(bakaId);

                var sonarrId = new XElement("uniqueid", chapter.Id);
                sonarrId.SetAttributeValue("type", "sonarr");
                details.Add(sonarrId);

                if (image == null)
                {
                    details.Add(new XElement("thumb"));
                }
                else if (Settings.ChapterImageThumb)
                {
                    details.Add(new XElement("thumb", image.RemoteUrl));
                }

                details.Add(new XElement("watched", watched));

                if (chapter.Ratings != null && chapter.Ratings.Votes > 0)
                {
                    details.Add(new XElement("rating", chapter.Ratings.Value));
                }

                if (chapterFile.MediaInfo != null)
                {
                    var fileInfo = new XElement("fileinfo");
                    var streamDetails = new XElement("streamdetails");

                    // Comic-specific metadata
                    var comicInfo = new XElement("comic");
                    comicInfo.Add(new XElement("container", ComicInfoFormatter.FormatContainerFormat(chapterFile.MediaInfo)));
                    comicInfo.Add(new XElement("imageformat", ComicInfoFormatter.FormatImageFormat(chapterFile.MediaInfo)));
                    comicInfo.Add(new XElement("pagecount", chapterFile.MediaInfo.PageCount));
                    comicInfo.Add(new XElement("width", chapterFile.MediaInfo.ImageWidth));
                    comicInfo.Add(new XElement("height", chapterFile.MediaInfo.ImageHeight));
                    comicInfo.Add(new XElement("colorprofile", ComicInfoFormatter.FormatColorProfile(chapterFile.MediaInfo)));
                    comicInfo.Add(new XElement("readingdirection", ComicInfoFormatter.FormatReadingDirection(chapterFile.MediaInfo)));

                    if (!string.IsNullOrWhiteSpace(chapterFile.MediaInfo.LanguageISO))
                    {
                        comicInfo.Add(new XElement("language", chapterFile.MediaInfo.LanguageISO));
                    }

                    if (!string.IsNullOrWhiteSpace(chapterFile.MediaInfo.Publisher))
                    {
                        comicInfo.Add(new XElement("publisher", chapterFile.MediaInfo.Publisher));
                    }

                    if (!string.IsNullOrWhiteSpace(chapterFile.MediaInfo.Writers))
                    {
                        comicInfo.Add(new XElement("writer", chapterFile.MediaInfo.Writers));
                    }

                    if (!string.IsNullOrWhiteSpace(chapterFile.MediaInfo.Colorists))
                    {
                        comicInfo.Add(new XElement("colorist", chapterFile.MediaInfo.Colorists));
                    }

                    if (!string.IsNullOrWhiteSpace(chapterFile.MediaInfo.Pencillers))
                    {
                        comicInfo.Add(new XElement("penciller", chapterFile.MediaInfo.Pencillers));
                    }

                    if (!string.IsNullOrWhiteSpace(chapterFile.MediaInfo.Inkers))
                    {
                        comicInfo.Add(new XElement("inker", chapterFile.MediaInfo.Inkers));
                    }

                    if (!string.IsNullOrWhiteSpace(chapterFile.MediaInfo.Letterers))
                    {
                        comicInfo.Add(new XElement("letterer", chapterFile.MediaInfo.Letterers));
                    }

                    if (!string.IsNullOrWhiteSpace(chapterFile.MediaInfo.CoverArtists))
                    {
                        comicInfo.Add(new XElement("coverartist", chapterFile.MediaInfo.CoverArtists));
                    }

                    if (!string.IsNullOrWhiteSpace(chapterFile.MediaInfo.Translators))
                    {
                        comicInfo.Add(new XElement("translator", chapterFile.MediaInfo.Translators));
                    }

                    if (!string.IsNullOrWhiteSpace(chapterFile.MediaInfo.ContentRating))
                    {
                        comicInfo.Add(new XElement("contentrating", chapterFile.MediaInfo.ContentRating));
                    }

                    if (!string.IsNullOrWhiteSpace(chapterFile.MediaInfo.StoryArc))
                    {
                        comicInfo.Add(new XElement("storyarc", chapterFile.MediaInfo.StoryArc));
                    }

                    streamDetails.Add(comicInfo);
                    fileInfo.Add(streamDetails);
                    details.Add(fileInfo);
                }

                // Todo: get guest stars, writer and director
                // details.Add(new XElement("credits", bakaChapter.Writer.FirstOrDefault()));
                // details.Add(new XElement("director", bakaChapter.Directors.FirstOrDefault()));

                details.WriteTo(xw);
            }

            xw.Flush();
            var xmlResult = sw.ToString();

            return new MetadataFileResult(GetChapterMetadataFilename(chapterFile.RelativePath), xmlResult.Trim(Environment.NewLine.ToCharArray()));
        }

        public override List<ImageFileResult> SeriesImages(Series series)
        {
            if (!Settings.SeriesImages)
            {
                return new List<ImageFileResult>();
            }

            return ProcessSeriesImages(series).ToList();
        }

        public override List<ImageFileResult> VolumeImages(Series series, Volume volume)
        {
            if (!Settings.VolumeImages)
            {
                return new List<ImageFileResult>();
            }

            return ProcessVolumeImages(series, volume).ToList();
        }

        public override List<ImageFileResult> ChapterImages(Series series, ChapterFile chapterFile)
        {
            if (!Settings.ChapterImages)
            {
                return new List<ImageFileResult>();
            }

            try
            {
                var firstChapter = chapterFile.Chapters.Value.FirstOrDefault();

                if (firstChapter == null)
                {
                    _logger.Debug("Chapter file has no associated chapters, potentially a duplicate file");
                    return new List<ImageFileResult>();
                }

                var screenshot = firstChapter.Images.SingleOrDefault(i => i.CoverType == MediaCoverTypes.Screenshot);

                if (screenshot == null)
                {
                    _logger.Debug("Chapter screenshot not available");
                    return new List<ImageFileResult>();
                }

                return new List<ImageFileResult>
                   {
                       new ImageFileResult(GetChapterImageFilename(chapterFile.RelativePath), screenshot.RemoteUrl)
                   };
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to process chapter image for file: {0}", Path.Combine(series.Path, chapterFile.RelativePath));

                return new List<ImageFileResult>();
            }
        }

        private IEnumerable<ImageFileResult> ProcessSeriesImages(Series series)
        {
            foreach (var image in series.Images)
            {
                var source = _mediaCoverService.GetCoverPath(series.Id, image.CoverType);
                var destination = image.CoverType.ToString().ToLowerInvariant() + Path.GetExtension(source);

                yield return new ImageFileResult(destination, source);
            }
        }

        private IEnumerable<ImageFileResult> ProcessVolumeImages(Series series, Volume volume)
        {
            foreach (var image in volume.Images)
            {
                var filename = string.Format("volume{0:00}-{1}.jpg", volume.VolumeNumber, image.CoverType.ToString().ToLower());

                if (volume.VolumeNumber == 0)
                {
                    filename = string.Format("volume-specials-{0}.jpg", image.CoverType.ToString().ToLower());
                }

                yield return new ImageFileResult(filename, image.RemoteUrl);
            }
        }

        private string GetChapterMetadataFilename(string chapterFilePath)
        {
            return Path.ChangeExtension(chapterFilePath, "nfo");
        }

        private string GetChapterImageFilename(string chapterFilePath)
        {
            return Path.ChangeExtension(chapterFilePath, "").Trim('.') + "-thumb.jpg";
        }

        private bool GetExistingWatchedStatus(Series series, string chapterFilePath)
        {
            var fullPath = Path.Combine(series.Path, GetChapterMetadataFilename(chapterFilePath));

            if (!_diskProvider.FileExists(fullPath))
            {
                return false;
            }

            var fileContent = _diskProvider.ReadAllText(fullPath);

            return Regex.IsMatch(fileContent, "<watched>true</watched>");
        }
    }
}
