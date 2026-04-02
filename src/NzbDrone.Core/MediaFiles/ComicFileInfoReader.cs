using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using MimeDetective;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Qualities;
using SixLabors.ImageSharp;
using UglyToad.PdfPig;
using VersOne.Epub;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicFileInfoReader
    {
        ComicMediaInfoModel GetComicInfo(string filename);
        int GetPageCount(string filename);
    }

    public class ComicFileInfoReader : IComicFileInfoReader
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IComicArchiveService _comicArchiveService;
        private readonly IComicInfoXmlParser _comicInfoXmlParser;
        private readonly IMetronInfoXmlParser _metronInfoXmlParser;
        private readonly IMetronInfoMapper _metronInfoMapper;
        private readonly Logger _logger;
        private static readonly IContentInspector _contentInspector;

        public const int MINIMUM_COMIC_INFO_SCHEMA_REVISION = 1;
        public const int CURRENT_COMIC_INFO_SCHEMA_REVISION = 1;
        private const double PDF_POINTS_TO_PIXELS = 150.0 / 72.0;
        private const long MaxEpubFileSize = 10L * 1024 * 1024 * 1024;
        private const long MaxMobiFileSize = 10L * 1024 * 1024 * 1024;
        private const long MaxMetadataXmlFileSize = 256 * 1024;

        private static readonly HashSet<string> ArchiveExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            "cbz", "cbr", "cb7", "cbt", "cba", "zip", "rar", "7z", "tar"
        };

        private static readonly HashSet<string> EpubExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            "epub"
        };

        private static readonly HashSet<string> PdfExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            "pdf"
        };

        private static readonly HashSet<string> MobiExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            "mobi", "azw", "azw3"
        };

        private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            "jpg", "jpeg", "png", "gif", "webp", "avif", "bmp", "tiff", "tif"
        };

        static ComicFileInfoReader()
        {
            var definitions = EbookDefinitions.All()
                .Concat(MimeDetective.Definitions.DefaultDefinitions.All())
                .ToImmutableArray();

            _contentInspector = new ContentInspectorBuilder
            {
                Definitions = definitions
            }.Build();
        }

        public ComicFileInfoReader(
            IDiskProvider diskProvider,
            IComicArchiveService comicArchiveService,
            IComicInfoXmlParser comicInfoXmlParser,
            IMetronInfoXmlParser metronInfoXmlParser,
            IMetronInfoMapper metronInfoMapper,
            Logger logger)
        {
            _diskProvider = diskProvider;
            _comicArchiveService = comicArchiveService;
            _comicInfoXmlParser = comicInfoXmlParser;
            _metronInfoXmlParser = metronInfoXmlParser;
            _metronInfoMapper = metronInfoMapper;
            _logger = logger;
        }

        public ComicMediaInfoModel GetComicInfo(string filename)
        {
            if (!_diskProvider.FileExists(filename) && !_diskProvider.FolderExists(filename))
            {
                throw new FileNotFoundException("Media file does not exist: " + filename);
            }

            try
            {
                _logger.Debug("Getting comic info from {0}", filename);
                var format = GetContainerFormat(filename);

                if (_diskProvider.FolderExists(filename))
                {
                    return GetComicInfoFromFolder(filename);
                }

                if (ArchiveExtensions.Contains(format))
                {
                    return GetComicInfoFromArchive(filename);
                }

                if (PdfExtensions.Contains(format))
                {
                    return GetComicInfoFromPdf(filename);
                }

                if (EpubExtensions.Contains(format))
                {
                    if (!ValidateFileSize(filename, MaxEpubFileSize, "EPUB"))
                    {
                        return new ComicMediaInfoModel { SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION };
                    }

                    return GetComicInfoFromEpub(filename);
                }

                if (MobiExtensions.Contains(format))
                {
                    if (!ValidateFileSize(filename, MaxMobiFileSize, "MOBI"))
                    {
                        return new ComicMediaInfoModel { SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION };
                    }

                    return GetComicInfoFromMobi(filename);
                }

                _logger.Debug("Unsupported comic format: {0}", format);
                return new ComicMediaInfoModel { SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION };
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to parse comic info from file: {0}", filename);
                return null;
            }
        }

        public int GetPageCount(string filename)
        {
            return GetComicInfo(filename)?.PageCount ?? 0;
        }

        private ComicMediaInfoModel GetComicInfoFromArchive(string filename)
        {
            var model = new ComicMediaInfoModel
            {
                SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION,
                ContainerFormat = GetContainerFormat(filename)
            };

            var metadata = _comicArchiveService.ExtractMetadata(filename);

            if (metadata.HasMetronInfo)
            {
                PopulateFromMetronInfo(model, metadata.MetronInfo);
                _logger.Debug("Populated comic info from MetronInfo.xml: {0}", filename);
            }
            else if (metadata.HasComicInfo)
            {
                PopulateFromComicInfo(model, metadata.ComicInfo);
                _logger.Debug("Populated comic info from ComicInfo.xml: {0}", filename);
            }

            SampleArchiveImages(filename, model);

            if (model.PageCount == 0)
            {
                model.PageCount = _comicArchiveService.GetImageCount(filename);
            }

            return model;
        }

        private ComicMediaInfoModel GetComicInfoFromFolder(string folderPath)
        {
            var model = new ComicMediaInfoModel
            {
                SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION,
                ContainerFormat = "folder"
            };

            var metadataLoaded = false;

            var metronInfoPath = Path.Combine(folderPath, "MetronInfo.xml");
            if (_diskProvider.FileExists(metronInfoPath) && ValidateFileSize(metronInfoPath, MaxMetadataXmlFileSize, "MetronInfo.xml"))
            {
                try
                {
                    var metronInfo = _metronInfoXmlParser.Parse(_diskProvider.ReadAllText(metronInfoPath));
                    if (metronInfo != null)
                    {
                        PopulateFromMetronInfo(model, metronInfo);
                        metadataLoaded = true;
                        _logger.Debug("Populated comic info from MetronInfo.xml in folder: {0}", folderPath);
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Failed to read MetronInfo.xml from folder: {0}", folderPath);
                }
            }

            if (!metadataLoaded)
            {
                var comicInfoPath = Path.Combine(folderPath, "ComicInfo.xml");
                if (_diskProvider.FileExists(comicInfoPath) && ValidateFileSize(comicInfoPath, MaxMetadataXmlFileSize, "ComicInfo.xml"))
                {
                    try
                    {
                        var comicInfo = _comicInfoXmlParser.Parse(_diskProvider.ReadAllText(comicInfoPath));
                        if (comicInfo != null)
                        {
                            PopulateFromComicInfo(model, comicInfo);
                            _logger.Debug("Populated comic info from ComicInfo.xml in folder: {0}", folderPath);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Warn(ex, "Failed to read ComicInfo.xml from folder: {0}", folderPath);
                    }
                }
            }

            var imageFiles = _diskProvider.GetFiles(folderPath, true)
                .Where(f => ImageExtensions.Contains(Path.GetExtension(f).TrimStart('.').ToLowerInvariant()))
                .ToList();

            model.PageCount = imageFiles.Count;

            if (imageFiles.Count > 0)
            {
                SampleFolderImages(imageFiles, model);
            }

            return model;
        }

        private ComicMediaInfoModel GetComicInfoFromPdf(string filename)
        {
            var model = new ComicMediaInfoModel
            {
                SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION,
                ContainerFormat = "pdf",
                QualitySource = QualitySource.Scan
            };

            try
            {
                using var document = PdfDocument.Open(filename);
                model.PageCount = document.NumberOfPages;

                var info = document.Information;
                if (info.Title.IsNotNullOrWhiteSpace())
                {
                    model.Title = info.Title;
                }

                if (info.Author.IsNotNullOrWhiteSpace())
                {
                    model.Writers = info.Author;
                }

                if (document.NumberOfPages > 0)
                {
                    SamplePdfImages(document, model);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to read PDF info: {0}", filename);
            }

            return model;
        }

        private ComicMediaInfoModel GetComicInfoFromEpub(string filename)
        {
            var model = new ComicMediaInfoModel
            {
                SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION,
                ContainerFormat = "epub",
                QualitySource = QualitySource.Digital
            };

            try
            {
                using var epub = EpubReader.OpenBook(filename);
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
                model.PageCount = readingOrder?.Count ?? 0;

                var imageRefs = epub.Content?.Images?.Local;
                if (imageRefs?.Count > 0)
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

        private ComicMediaInfoModel GetComicInfoFromMobi(string filename)
        {
            var model = new ComicMediaInfoModel
            {
                SchemaRevision = CURRENT_COMIC_INFO_SCHEMA_REVISION,
                ContainerFormat = "MOBI",
                QualitySource = QualitySource.Digital
            };

            try
            {
                using var stream = File.OpenRead(filename);
                var metadata = new MobiMetadata.MobiMetadata();
                metadata.ReadMetadataAsync(stream).GetAwaiter().GetResult();

                var mobiHeader = metadata.MobiHeader;
                var exthHeader = mobiHeader?.ExthHeader;

                // Basic metadata
                model.Title = mobiHeader?.FullName;
                model.LanguageISO = exthHeader?.Language;
                model.Publisher = exthHeader?.Publisher;

                // Authors
                if ((exthHeader?.Author).IsNotNullOrWhiteSpace())
                {
                    model.Writers = exthHeader.Author;
                }

                // Page count (from KF8 navigation if available)
                if (metadata.IsKf8 || metadata.IsDualMobi)
                {
                    metadata.ParseKf8Async().GetAwaiter().GetResult();
                    model.PageCount = metadata.Navigation?.Entries?.Count ?? 0;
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

        private static List<int> GetSampleIndices(int count, bool zeroBased)
        {
            var offset = zeroBased ? 0 : 1;
            var indices = new List<int> { offset };

            for (var i = 100; i < count; i += 100)
            {
                indices.Add(i + offset);
            }

            if (count >= 3 && indices.Count < 3)
            {
                var mid = (count / 2) + offset;
                var last = (count - 1) + offset;

                if (!indices.Contains(mid))
                {
                    indices.Add(mid);
                }

                if (!indices.Contains(last))
                {
                    indices.Add(last);
                }
            }

            indices.Sort();
            return indices;
        }

        private static void ProcessSamples(List<SampleData> samples, ComicMediaInfoModel model)
        {
            if (samples.Count == 0)
            {
                return;
            }

            var dim = samples.Count > 1 ? samples[1] : samples[0];
            model.ImageWidth = dim.Width;
            model.ImageHeight = dim.Height;

            var formatCounts = new Dictionary<string, int>();
            var grayCount = 0;

            foreach (var s in samples)
            {
                formatCounts.TryGetValue(s.Format, out var c);
                formatCounts[s.Format] = c + 1;

                if (s.ColorProfile == ComicColorProfile.Grayscale)
                {
                    grayCount++;
                }
            }

            var maxFmt = string.Empty;
            var maxCnt = 0;

            foreach (var kv in formatCounts)
            {
                if (kv.Value > maxCnt)
                {
                    maxCnt = kv.Value;
                    maxFmt = kv.Key;
                }
            }

            model.ImageFormat = maxFmt;
            model.ColorProfile = grayCount > samples.Count / 2 ? ComicColorProfile.Grayscale : ComicColorProfile.StandardRGB;
        }

        private void SamplePdfImages(PdfDocument document, ComicMediaInfoModel model)
        {
            var pageCount = document.NumberOfPages;
            var sampleIndices = GetSampleIndices(pageCount, false);
            var samples = new List<SampleData>();

            foreach (var pageNum in sampleIndices)
            {
                if (pageNum > pageCount)
                {
                    continue;
                }

                try
                {
                    var page = document.GetPage(pageNum);
                    var images = page.GetImages().ToList();

                    if (images.Count > 0)
                    {
                        var largest = images[0];
                        var maxArea = largest.WidthInSamples * largest.HeightInSamples;

                        for (var j = 1; j < images.Count; j++)
                        {
                            var area = images[j].WidthInSamples * images[j].HeightInSamples;
                            if (area > maxArea)
                            {
                                maxArea = area;
                                largest = images[j];
                            }
                        }

                        var bpp = largest.BitsPerComponent * (largest.IsImageMask ? 1 : GetPdfColorComponents(largest));
                        samples.Add(new SampleData
                        {
                            Width = largest.WidthInSamples,
                            Height = largest.HeightInSamples,
                            Format = "PDF",
                            ColorProfile = GetColorProfile(bpp)
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "Failed to sample PDF page {0}", pageNum);
                }
            }

            if (samples.Count > 0)
            {
                ProcessSamples(samples, model);
            }
            else
            {
                var firstPage = document.GetPage(1);
                model.ImageWidth = (int)(firstPage.Width * PDF_POINTS_TO_PIXELS);
                model.ImageHeight = (int)(firstPage.Height * PDF_POINTS_TO_PIXELS);
                _logger.Debug("No embedded images in PDF, using estimated dimensions");
            }
        }

        private void SampleArchiveImages(string archivePath, ComicMediaInfoModel model)
        {
            var entries = _comicArchiveService.GetImageEntries(archivePath);
            if (entries.Count == 0)
            {
                return;
            }

            var sampleIndices = GetSampleIndices(entries.Count, true);
            var samples = new List<SampleData>();

            foreach (var idx in sampleIndices)
            {
                if (idx >= entries.Count)
                {
                    continue;
                }

                try
                {
                    using var stream = _comicArchiveService.GetEntryStream(archivePath, entries[idx]);
                    if (stream == null)
                    {
                        continue;
                    }

                    var imgInfo = Image.Identify(stream);
                    if (imgInfo != null)
                    {
                        samples.Add(new SampleData
                        {
                            Width = imgInfo.Width,
                            Height = imgInfo.Height,
                            Format = imgInfo.Metadata?.DecodedImageFormat?.Name ?? "Unknown",
                            ColorProfile = GetColorProfile(imgInfo.PixelType?.BitsPerPixel ?? 24)
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "Failed to sample archive image {0}", entries[idx]);
                }
            }

            ProcessSamples(samples, model);
        }

        private void SampleFolderImages(List<string> imageFiles, ComicMediaInfoModel model)
        {
            if (imageFiles.Count == 0)
            {
                return;
            }

            imageFiles.Sort(StringComparer.OrdinalIgnoreCase);
            var sampleIndices = GetSampleIndices(imageFiles.Count, true);
            var samples = new List<SampleData>();

            foreach (var idx in sampleIndices)
            {
                if (idx >= imageFiles.Count)
                {
                    continue;
                }

                try
                {
                    var imgInfo = Image.Identify(imageFiles[idx]);
                    if (imgInfo != null)
                    {
                        samples.Add(new SampleData
                        {
                            Width = imgInfo.Width,
                            Height = imgInfo.Height,
                            Format = imgInfo.Metadata?.DecodedImageFormat?.Name ?? "Unknown",
                            ColorProfile = GetColorProfile(imgInfo.PixelType?.BitsPerPixel ?? 24)
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "Failed to sample folder image {0}", imageFiles[idx]);
                }
            }

            ProcessSamples(samples, model);
        }

        private static int GetPdfColorComponents(UglyToad.PdfPig.Content.IPdfImage img)
        {
            var colorSpace = img.ColorSpaceDetails?.Type.ToString();

            return colorSpace switch
            {
                "DeviceGray" or "CalGray" => 1,
                "DeviceCMYK" => 4,
                "Indexed" => 1,
                _ => 3
            };
        }

        private static ComicColorProfile GetColorProfile(int bpp)
        {
            return bpp <= 16 ? ComicColorProfile.Grayscale : ComicColorProfile.StandardRGB;
        }

        private void PopulateFromComicInfo(ComicMediaInfoModel model, ComicInfoModel info)
        {
            model.Title = info.Title;
            model.PageCount = info.PageCount;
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

            if (info.BlackAndWhite?.Equals("Yes", StringComparison.OrdinalIgnoreCase) == true)
            {
                model.ColorProfile = ComicColorProfile.Grayscale;
            }

            model.QualitySource = DetermineQualitySource(info.Format, info.ScanInformation);
        }

        private void PopulateFromMetronInfo(ComicMediaInfoModel model, MetronInfoModel info)
        {
            model.PageCount = info.PageCount;
            model.LanguageISO = info.Series?.Language;
            model.Publisher = info.Publisher?.Name;
            if (info.Series != null)
            {
                model.Series = info.Series.Name;
                model.Volume = info.Series.Volume;

                if (info.Series.Format.IsNotNullOrWhiteSpace())
                {
                    model.QualitySource = DetermineQualitySourceFromMetronFormat(info.Series.Format);
                }
            }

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
                var writers = new List<string>();
                var pencillers = new List<string>();
                var inkers = new List<string>();
                var colorists = new List<string>();
                var letterers = new List<string>();
                var coverArtists = new List<string>();
                var translators = new List<string>();

                foreach (var credit in info.Credits)
                {
                    var creatorName = credit.Creator?.Value;

                    if (creatorName.IsNullOrWhiteSpace())
                    {
                        continue;
                    }

                    foreach (var role in credit.Roles ?? Enumerable.Empty<MetronInfoRole>())
                    {
                        switch (role.Name)
                        {
                            case MetronRoleValues.Writer:
                            case MetronRoleValues.Script:
                            case MetronRoleValues.Story:
                            case MetronRoleValues.Plot:
                                if (!writers.Contains(creatorName))
                                {
                                    writers.Add(creatorName);
                                }

                                break;

                            case MetronRoleValues.Penciller:
                            case MetronRoleValues.Artist:
                            case MetronRoleValues.Illustrator:
                            case MetronRoleValues.Breakdowns:
                            case MetronRoleValues.Layouts:
                                if (!pencillers.Contains(creatorName))
                                {
                                    pencillers.Add(creatorName);
                                }

                                break;

                            case MetronRoleValues.Inker:
                            case MetronRoleValues.Embellisher:
                            case MetronRoleValues.Finishes:
                            case MetronRoleValues.InkAssists:
                                if (!inkers.Contains(creatorName))
                                {
                                    inkers.Add(creatorName);
                                }

                                break;

                            case MetronRoleValues.Colorist:
                            case MetronRoleValues.ColorSeparations:
                            case MetronRoleValues.ColorAssists:
                            case MetronRoleValues.ColorFlats:
                            case MetronRoleValues.DigitalArtTechnician:
                            case MetronRoleValues.GrayTone:
                                if (!colorists.Contains(creatorName))
                                {
                                    colorists.Add(creatorName);
                                }

                                break;

                            case MetronRoleValues.Letterer:
                                if (!letterers.Contains(creatorName))
                                {
                                    letterers.Add(creatorName);
                                }

                                break;

                            case MetronRoleValues.Cover:
                                if (!coverArtists.Contains(creatorName))
                                {
                                    coverArtists.Add(creatorName);
                                }

                                break;

                            case MetronRoleValues.Translator:
                                if (!translators.Contains(creatorName))
                                {
                                    translators.Add(creatorName);
                                }

                                break;
                        }
                    }
                }

                model.Writers = writers.Count > 0 ? string.Join(", ", writers) : null;
                model.Pencillers = pencillers.Count > 0 ? string.Join(", ", pencillers) : null;
                model.Inkers = inkers.Count > 0 ? string.Join(", ", inkers) : null;
                model.Colorists = colorists.Count > 0 ? string.Join(", ", colorists) : null;
                model.Letterers = letterers.Count > 0 ? string.Join(", ", letterers) : null;
                model.CoverArtists = coverArtists.Count > 0 ? string.Join(", ", coverArtists) : null;
                model.Translators = translators.Count > 0 ? string.Join(", ", translators) : null;
            }

            if (!string.IsNullOrWhiteSpace(info.MangaVolume))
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

            return !string.IsNullOrWhiteSpace(scanInfo) ? QualitySource.Scan : QualitySource.Unknown;
        }

        internal string GetContainerFormat(string filename)
        {
            var ext = Path.GetExtension(filename)?.ToLowerInvariant()?.TrimStart('.') ?? "unknown";

            try
            {
                var match = _contentInspector.Inspect(filename).ByMimeType().FirstOrDefault();
                if (match != null)
                {
                    return match.MimeType switch
                    {
                        // Custom ebook definitions (from EbookDefinitions.cs)
                        "application/epub+zip" => "epub",
                        "application/x-mobipocket-ebook" => "mobi",
                        "application/vnd.amazon.ebook" => ext is "azw3" or "kf8" ? "azw3" : "mobi",
                        "application/vnd.comicbook+zip" => "cbz",
                        "application/vnd.comicbook-rar" => "cbr",
                        "application/x-cb7" => "cb7",

                        // Default definitions fallbacks
                        "application/zip" or "application/x-compressed" when ext == "cbz" => "cbz",
                        "application/zip" or "application/x-compressed" => "cbz",
                        "application/x-rar-compressed" when ext == "cbr" => "cbr",
                        "application/x-7z-compressed" when ext == "cb7" => "cb7",
                        "application/x-tar" => "cbt",
                        "application/pdf" => "pdf",
                        _ => ext.TrimStart('.')
                    };
                }
            }
            catch
            {
                // Fall back to extension
            }

            return ext;
        }

        private string FindHdCompanion(string filename)
        {
            // Check for .azw.res companion (common HD format)
            var azwResPath = Path.ChangeExtension(filename, ".azw.res");
            if (File.Exists(azwResPath))
            {
                return azwResPath;
            }

            // Check for .azw6 companion
            var azw6Path = Path.ChangeExtension(filename, ".azw6");
            if (File.Exists(azw6Path))
            {
                return azw6Path;
            }

            return null;
        }

        private void SampleMobiImages(string filename, MobiMetadata.MobiMetadata metadata, ComicMediaInfoModel model)
        {
            // Try HD companion file first for accurate quality measurement
            var hdPath = FindHdCompanion(filename);

            if (hdPath != null)
            {
                using var hdStream = File.OpenRead(hdPath);
                metadata.LoadImagesAsync(hdStream).GetAwaiter().GetResult();
            }
            else
            {
                metadata.LoadImagesAsync().GetAwaiter().GetResult();
            }

            var images = metadata.Images;

            if (images.Count == 0)
            {
                return;
            }

            model.PageCount = images.Count;

            // Sample indices: first, every 100th, middle, last
            var sampleIndices = GetSampleIndices(images.Count, true);
            var samples = new List<SampleData>();

            foreach (var idx in sampleIndices)
            {
                if (idx >= images.Count)
                {
                    continue;
                }

                try
                {
                    using var imageStream = metadata.OpenImageStream(idx);
                    if (imageStream == null)
                    {
                        continue;
                    }

                    var imgInfo = Image.Identify(imageStream);
                    if (imgInfo != null)
                    {
                        samples.Add(new SampleData
                        {
                            Width = imgInfo.Width,
                            Height = imgInfo.Height,
                            Format = imgInfo.Metadata?.DecodedImageFormat?.Name ?? "Unknown",
                            ColorProfile = GetColorProfile(imgInfo.PixelType?.BitsPerPixel ?? 24)
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "Failed to sample MOBI image index {0}", idx);
                }
            }

            ProcessSamples(samples, model);
        }

        private void SampleEpubImages(IReadOnlyList<EpubLocalByteContentFileRef> imageRefs, ComicMediaInfoModel model)
        {
            if (imageRefs.Count == 0)
            {
                return;
            }

            var sampleIndices = GetSampleIndices(imageRefs.Count, true);
            var samples = new List<SampleData>();

            foreach (var idx in sampleIndices)
            {
                if (idx >= imageRefs.Count)
                {
                    continue;
                }

                try
                {
                    using var stream = imageRefs[idx].GetContentStream();
                    var imgInfo = Image.Identify(stream);
                    if (imgInfo != null)
                    {
                        samples.Add(new SampleData
                        {
                            Width = imgInfo.Width,
                            Height = imgInfo.Height,
                            Format = imgInfo.Metadata?.DecodedImageFormat?.Name ?? "Unknown",
                            ColorProfile = GetColorProfile(imgInfo.PixelType?.BitsPerPixel ?? 24)
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.Debug(ex, "Failed to sample EPUB image index {0}", idx);
                }
            }

            ProcessSamples(samples, model);
        }

        private bool ValidateFileSize(string path, long maxBytes, string formatName)
        {
            try
            {
                var fileSize = _diskProvider.GetFileSize(path);

                if (fileSize > maxBytes)
                {
                    _logger.Warn("{0} file exceeds maximum allowed size of {1} GB: {2} ({3} bytes)", formatName, maxBytes / (1024 * 1024 * 1024), path, fileSize);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to check file size for {0}", path);
                return false;
            }
        }

        private struct SampleData
        {
            public int Width;
            public int Height;
            public string Format;
            public ComicColorProfile ColorProfile;
        }
    }
}
