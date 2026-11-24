using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Extras.Metadata.Consumers.ComicInfo
{
    public class ComicInfoMetadata : MetadataBase<ComicInfoMetadataSettings>
    {
        private readonly IComicTagBuilder _comicTagBuilder;
        private readonly IComicTagMapper _comicTagMapper;
        private readonly IComicInfoXmlWriter _comicInfoXmlWriter;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public ComicInfoMetadata(IComicTagBuilder comicTagBuilder,
                                 IComicTagMapper comicTagMapper,
                                 IComicInfoXmlWriter comicInfoXmlWriter,
                                 IDiskProvider diskProvider,
                                 Logger logger)
        {
            _comicTagBuilder = comicTagBuilder;
            _comicTagMapper = comicTagMapper;
            _comicInfoXmlWriter = comicInfoXmlWriter;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public override string Name => "ComicInfo.xml (sidecar)";

        public override MetadataFile FindMetadataFile(Series series, string path)
        {
            var filename = Path.GetFileName(path);

            if (filename == null ||
                !Path.GetExtension(filename).Equals(".xml", StringComparison.OrdinalIgnoreCase) ||
                ComicFolder.IsMetadata(filename))
            {
                return null;
            }

            var workFilePath = Path.ChangeExtension(path, null);

            if (!_diskProvider.GetFiles(Path.GetDirectoryName(path), false)
                              .Any(f => MediaFileExtensions.Extensions.Contains(Path.GetExtension(f)) && Path.ChangeExtension(f, null).PathEquals(workFilePath)))
            {
                return null;
            }

            return new MetadataFile
            {
                SeriesId = series.Id,
                Consumer = GetType().Name,
                RelativePath = series.Path.GetRelativePath(path),
                Type = MetadataType.ChapterMetadata
            };
        }

        public override MetadataFileResult SeriesMetadata(Series series, SeriesMetadataReason reason)
        {
            return null;
        }

        public override MetadataFileResult ChapterMetadata(Series series, WorkFile workFile)
        {
            if (!Settings.ChapterMetadata)
            {
                return null;
            }

            var workFilePath = Path.Combine(series.Path, workFile.RelativePath);

            if (_diskProvider.FolderExists(workFilePath))
            {
                _logger.Debug("Skipping ComicInfo.xml for folder: {0}", workFilePath);
                return null;
            }

            var tagSeries = _comicTagBuilder.GetTagSeries(workFile);

            if (tagSeries == null)
            {
                return null;
            }

            var model = _comicTagMapper.ToComicInfo(_comicTagBuilder.BuildTag(workFile, tagSeries), null, ComicTagMapper.SpaceSeparator);

            _logger.Debug("Generating ComicInfo.xml for: {0}", workFilePath);

            return new MetadataFileResult(Path.ChangeExtension(workFile.RelativePath, "xml"), _comicInfoXmlWriter.Write(model));
        }

        public override List<ImageFileResult> SeriesImages(Series series)
        {
            return new List<ImageFileResult>();
        }

        public override List<ImageFileResult> VolumeImages(Series series, Work volume)
        {
            return new List<ImageFileResult>();
        }

        public override List<ImageFileResult> ChapterImages(Series series, WorkFile workFile)
        {
            return new List<ImageFileResult>();
        }
    }
}
