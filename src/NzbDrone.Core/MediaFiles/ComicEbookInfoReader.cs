using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;
using VersOne.Epub;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicEbookInfoReader
    {
        ComicMediaInfoModel ReadEpub(string filename, Stream stream);
        ComicMediaInfoModel ReadMobi(string filename, Stream stream);
    }

    public class ComicEbookInfoReader : IComicEbookInfoReader
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IVipsImageService _vipsImageService;
        private readonly Logger _logger;

        public ComicEbookInfoReader(IDiskProvider diskProvider, IVipsImageService vipsImageService, Logger logger)
        {
            _diskProvider = diskProvider;
            _vipsImageService = vipsImageService;
            _logger = logger;
        }

        public ComicMediaInfoModel ReadEpub(string filename, Stream stream)
        {
            var model = new ComicMediaInfoModel
            {
                SchemaRevision = ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION,
                ContainerFormat = "epub",
                QualitySource = QualitySource.Digital
            };

            try
            {
                if (!ComicEpubLayout.IsWithinLimits(stream, ComicBookReader.MaxEpubFileSize))
                {
                    _logger.Warn("EPUB has entries that are too large to read safely: {0}", filename);
                    return model;
                }

                stream.Position = 0;
                using var epub = EpubReader.OpenBook(stream);
                model.Title = epub.Title;

                if (epub.AuthorList?.Count > 0)
                {
                    model.Writers = string.Join(", ", epub.AuthorList);
                }

                var languages = epub.Schema?.Package?.Metadata?.Languages;

                if (languages?.Count > 0)
                {
                    model.LanguageISO = languages[0].Language;
                }

                var readingOrder = epub.GetReadingOrder();

                var imageRefs = ComicEpubLayout.GetImagesInReadingOrder(epub.Content?.Images?.Local, readingOrder, out var pageImages);
                model.PageCount = pageImages > 0 ? pageImages : readingOrder?.Count ?? 0;

                if (imageRefs.Count > 0)
                {
                    SampleEpubImages(imageRefs, model);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to read EPUB info: {0}", filename);
            }

            return model;
        }

        public ComicMediaInfoModel ReadMobi(string filename, Stream stream)
        {
            var model = new ComicMediaInfoModel
            {
                SchemaRevision = ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION,
                ContainerFormat = "MOBI",
                QualitySource = QualitySource.Digital
            };

            try
            {
                using var metadata = new MobiMetadata.MobiMetadata();
                metadata.ReadMetadataAsync(stream).GetAwaiter().GetResult();

                var mobiHeader = metadata.MobiHeader;
                var exthHeader = mobiHeader?.ExthHeader;

                // Basic metadata
                model.Title = mobiHeader?.FullName;
                model.LanguageISO = exthHeader?.Language;
                model.Publisher = exthHeader?.Publisher;
                model.IsRightToLeft = string.Equals(exthHeader?.PageProgressionDirection, "rtl", StringComparison.OrdinalIgnoreCase);

                // Authors
                if ((exthHeader?.Author).IsNotNullOrWhiteSpace())
                {
                    model.Writers = exthHeader.Author;
                }

                // Sample images for dimensions with majority voting
                SampleMobiImages(filename, metadata, model);

                // DRM status
                if (mobiHeader?.HasDrm == true)
                {
                    model.QualitySource = QualitySource.Digital;
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to read MOBI metadata from {0}", filename);
            }

            return model;
        }

        private string FindHdCompanion(string filename)
        {
            // Check for .azw.res companion (common HD format)
            var azwResPath = Path.ChangeExtension(filename, ".azw.res");

            if (_diskProvider.FileExists(azwResPath))
            {
                return azwResPath;
            }

            // Check for .azw6 companion
            var azw6Path = Path.ChangeExtension(filename, ".azw6");

            if (_diskProvider.FileExists(azw6Path))
            {
                return azw6Path;
            }

            return null;
        }

        private void SampleMobiImages(string filename, MobiMetadata.MobiMetadata metadata, ComicMediaInfoModel model)
        {
            var hdPath = FindHdCompanion(filename);
            using var hdStream = hdPath == null ? null : _diskProvider.OpenReadStream(hdPath);

            var pages = metadata.ReadDocumentManifestAsync(CancellationToken.None).GetAwaiter().GetResult().Documents
                .Where(d => d.SpineItem?.Linear != false)
                .Select(d => new ComicDocument<uint>(d.Images.Where(i => !i.IsCover && !i.IsMagnificationTarget).Select(i => i.ResourceIndex), d.HasBodyText))
                .ToPages();

            if (pages.Samples.Count > 0)
            {
                metadata.LoadResourceDirectoryAsync(hdStream, CancellationToken.None).GetAwaiter().GetResult();
                model.PageCount = pages.PageCount;

                SampleMobiPages(pages.Samples.Count, idx => metadata.OpenResourceImageStreamAsync(pages.Samples[idx], true, CancellationToken.None).GetAwaiter().GetResult(), model);
                return;
            }

            metadata.LoadImagesAsync(hdStream).GetAwaiter().GetResult();

            if (metadata.Images.Count > 0)
            {
                model.PageCount = metadata.Images.Count;

                SampleMobiPages(metadata.Images.Count, metadata.OpenImageStream, model);
            }
        }

        private void SampleMobiPages(int count, Func<int, Stream> open, ComicMediaInfoModel model)
        {
            var samples = ComicPageSampler.Decode(_vipsImageService, "MOBI", ComicPageSampler.ReadPages("MOBI", ComicPageSampler.GetSampleIndices(count), open));

            ComicPageSampler.ProcessSamples(samples, model);
        }

        private void SampleEpubImages(IReadOnlyList<EpubLocalByteContentFileRef> imageRefs, ComicMediaInfoModel model)
        {
            var samples = ComicPageSampler.Decode(_vipsImageService, "EPUB", ComicPageSampler.ReadPages("EPUB", ComicPageSampler.GetSampleIndices(imageRefs.Count), idx => imageRefs[idx].GetContentStream()));

            ComicPageSampler.ProcessSamples(samples, model);
        }
    }
}
