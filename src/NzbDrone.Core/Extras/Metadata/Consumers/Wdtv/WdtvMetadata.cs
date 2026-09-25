using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Extras.Metadata.Consumers.Wdtv
{
    public class WdtvMetadata : MetadataBase<WdtvMetadataSettings>
    {
        private readonly IMapCoversToLocal _mediaCoverService;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public WdtvMetadata(IMapCoversToLocal mediaCoverService,
                            IDiskProvider diskProvider,
                            Logger logger)
        {
            _mediaCoverService = mediaCoverService;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        private static readonly Regex VolumeImagesRegex = new Regex(@"^(volume (?<volume>\d+))|(?<specials>specials)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public override string Name => "WDTV";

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

            // Series and volume images are both named folder.jpg, only volume ones sit in volume folders
            if (Path.GetFileName(filename).Equals("folder.jpg", StringComparison.InvariantCultureIgnoreCase))
            {
                var parentdir = Directory.GetParent(path);
                var volumeMatch = VolumeImagesRegex.Match(parentdir.Name);
                if (volumeMatch.Success)
                {
                    metadata.Type = MetadataType.VolumeImage;

                    if (volumeMatch.Groups["specials"].Success)
                    {
                        metadata.VolumeNumber = 0;
                    }
                    else
                    {
                        metadata.VolumeNumber = Convert.ToInt32(volumeMatch.Groups["volume"].Value);
                    }

                    return metadata;
                }

                metadata.Type = MetadataType.SeriesImage;
                return metadata;
            }

            var parseResult = Parser.Parser.ParseTitle(filename);

            if (parseResult != null &&
                !parseResult.FullVolume)
            {
                switch (Path.GetExtension(filename).ToLowerInvariant())
                {
                    case ".xml":
                        metadata.Type = MetadataType.ChapterMetadata;
                        return metadata;
                    case ".metathumb":
                        metadata.Type = MetadataType.ChapterImage;
                        return metadata;
                }
            }

            return null;
        }

        public override MetadataFileResult SeriesMetadata(Series series, SeriesMetadataReason reason)
        {
            // Series metadata is not supported
            return null;
        }

        public override MetadataFileResult ChapterMetadata(Series series, ChapterFile chapterFile)
        {
            if (!Settings.ChapterMetadata)
            {
                return null;
            }

            _logger.Debug("Generating Chapter Metadata for: {0}", Path.Combine(series.Path, chapterFile.RelativePath));

            var xmlResult = string.Empty;
            foreach (var chapter in chapterFile.Chapters.Value)
            {
                var sb = new StringBuilder();
                var xws = new XmlWriterSettings();
                xws.OmitXmlDeclaration = true;
                xws.Indent = false;

                using (var xw = XmlWriter.Create(sb, xws))
                {
                    var doc = new XDocument();

                    var details = new XElement("details");
                    details.Add(new XElement("id", series.Id));
                    details.Add(new XElement("title", string.Format("{0} - {1}x{2:00} - {3}", series.Title, chapter.VolumeNumber, chapter.ChapterNumber, chapter.Title)));
                    details.Add(new XElement("series_name", series.Title));
                    details.Add(new XElement("chapter_name", chapter.Title));
                    details.Add(new XElement("volume_number", chapter.VolumeNumber.ToString("00")));
                    details.Add(new XElement("chapter_number", chapter.ChapterNumber.ToString("00")));
                    details.Add(new XElement("firstreleased", chapter.ReleaseDate));
                    details.Add(new XElement("genre", string.Join(" / ", series.Genres)));
                    details.Add(new XElement("actor", string.Join(" / ", series.Creators.ConvertAll(c => c.Name)))); // Note: Keeping MetadataServices for now, even if not usefull.
                    details.Add(new XElement("overview", chapter.Overview));

                    // Todo: get guest stars, writer and director
                    // details.Add(new XElement("credits", bakaChapter.Writer.FirstOrDefault()));
                    // details.Add(new XElement("director", bakaChapter.Directors.FirstOrDefault()));

                    doc.Add(details);
                    doc.Save(xw);

                    xmlResult += doc.ToString();
                    xmlResult += Environment.NewLine;
                }
            }

            var filename = GetChapterMetadataFilename(chapterFile.RelativePath);

            return new MetadataFileResult(filename, xmlResult.Trim(Environment.NewLine.ToCharArray()));
        }

        public override List<ImageFileResult> SeriesImages(Series series)
        {
            if (!Settings.SeriesImages)
            {
                return new List<ImageFileResult>();
            }

            // Because we only support one image, attempt to get the Poster type, then if that fails grab the first
            var image = series.Images.SingleOrDefault(c => c.CoverType == MediaCoverTypes.Poster) ?? series.Images.FirstOrDefault();
            if (image == null)
            {
                _logger.Trace("Failed to find suitable Series image for series {0}.", series.Title);
                return new List<ImageFileResult>();
            }

            var source = _mediaCoverService.GetCoverPath(series.Id, image.CoverType);
            var destination = "folder" + Path.GetExtension(source);

            return new List<ImageFileResult>
                   {
                       new ImageFileResult(destination, source)
                   };
        }

        public override List<ImageFileResult> VolumeImages(Series series, Volume volume)
        {
            if (!Settings.VolumeImages)
            {
                return new List<ImageFileResult>();
            }

            var volumeFolders = GetVolumeFolders(series);

            // Work out the path to this volume - if we don't have a matching path then skip this volume.
            if (!volumeFolders.TryGetValue(volume.VolumeNumber, out var volumeFolder))
            {
                _logger.Trace("Failed to find volume folder for series {0}, volume {1}.", series.Title, volume.VolumeNumber);
                return new List<ImageFileResult>();
            }

            // WDTV only supports one volume image, so first of all try for poster otherwise just use whatever is first in the collection
            var image = volume.Images.SingleOrDefault(c => c.CoverType == MediaCoverTypes.Poster) ?? volume.Images.FirstOrDefault();
            if (image == null)
            {
                _logger.Trace("Failed to find suitable volume image for series {0}, volume {1}.", series.Title, volume.VolumeNumber);
                return new List<ImageFileResult>();
            }

            var path = Path.Combine(volumeFolder, "folder.jpg");

            return new List<ImageFileResult> { new ImageFileResult(path, image.RemoteUrl) };
        }

        public override List<ImageFileResult> ChapterImages(Series series, ChapterFile chapterFile)
        {
            if (!Settings.ChapterImages)
            {
                return new List<ImageFileResult>();
            }

            var screenshot = chapterFile.Chapters.Value.First().Images.SingleOrDefault(i => i.CoverType == MediaCoverTypes.Screenshot);

            if (screenshot == null)
            {
                _logger.Trace("Chapter screenshot not available");
                return new List<ImageFileResult>();
            }

            return new List<ImageFileResult> { new ImageFileResult(GetChapterImageFilename(chapterFile.RelativePath), screenshot.RemoteUrl) };
        }

        private string GetChapterMetadataFilename(string chapterFilePath)
        {
            return Path.ChangeExtension(chapterFilePath, "xml");
        }

        private string GetChapterImageFilename(string chapterFilePath)
        {
            return Path.ChangeExtension(chapterFilePath, "metathumb");
        }

        private Dictionary<int, string> GetVolumeFolders(Series series)
        {
            var volumeFolderMap = new Dictionary<int, string>();

            foreach (var folder in _diskProvider.GetDirectories(series.Path))
            {
                var directoryinfo = new DirectoryInfo(folder);
                var volumeMatch = VolumeImagesRegex.Match(directoryinfo.Name);

                if (volumeMatch.Success)
                {
                    var volumeNumber = volumeMatch.Groups["volume"].Value;

                    if (volumeNumber.Contains("specials"))
                    {
                        volumeFolderMap[0] = folder;
                    }
                    else
                    {
                        if (int.TryParse(volumeNumber, out var matchedVolume))
                        {
                            volumeFolderMap[matchedVolume] = folder;
                        }
                        else
                        {
                            _logger.Debug("Failed to parse volume number from {0} for series {1}.", folder, series.Title);
                        }
                    }
                }
                else
                {
                    _logger.Debug("Rejecting folder {0} for series {1}.", Path.GetDirectoryName(folder), series.Title);
                }
            }

            return volumeFolderMap;
        }
    }
}
