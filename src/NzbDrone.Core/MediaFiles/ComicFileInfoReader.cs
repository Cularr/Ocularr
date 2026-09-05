using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Qualities;
using UglyToad.PdfPig;
using VersOne.Epub;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicFileInfoReader
    {
        ComicMediaInfoModel GetComicInfo(string filename);
        int? GetPageCount(string filename);
    }

    public partial class ComicFileInfoReader : IComicFileInfoReader
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IComicArchiveService _comicArchiveService;
        private readonly IComicInfoXmlParser _comicInfoXmlParser;
        private readonly IMetronInfoXmlParser _metronInfoXmlParser;
        private readonly IMetronInfoMapper _metronInfoMapper;
        private readonly Logger _logger;

        public const int MINIMUM_COMIC_INFO_SCHEMA_REVISION = 1;
        public const int CURRENT_COMIC_INFO_SCHEMA_REVISION = 1;
        private const int MaxSampleAnchors = 32;
        private const double PDF_POINTS_TO_PIXELS = 150.0 / 72.0;
        private const double PdfRasterPageCoverage = 0.5;
        private const double PdfMainImageShare = 0.1;
        private const double PdfVectorArtCoverage = 0.25;
        private const double PdfMinimumArtSize = 2;
        private const int PdfCoverageGrid = 128;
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

        public int? GetPageCount(string filename)
        {
            return GetComicInfo(filename)?.PageCount;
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

            SampleArchiveImages(filename, model, metadata.ComicInfo?.Pages);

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
                .Where(ComicFolder.IsPage)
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
                using var pdfStream = _diskProvider.OpenReadStream(filename);
                using var document = PdfDocument.Open(pdfStream);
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

                var imageRefs = GetEpubImagesInReadingOrder(epub.Content?.Images?.Local, readingOrder);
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
                using var stream = _diskProvider.OpenReadStream(filename);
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

        private static List<int> GetSampleIndices(int count, int anchors)
        {
            if (count < 4)
            {
                return Enumerable.Range(0, count).ToList();
            }

            var lastAnchor = count - 3;
            anchors = Math.Min(lastAnchor, anchors);
            var indices = new SortedSet<int>();

            for (var i = 0; i < anchors; i++)
            {
                var anchor = 1 + (anchors == 1 ? 0 : i * (lastAnchor - 1) / (anchors - 1));
                indices.Add(anchor);
                indices.Add(anchor + 1);
            }

            return indices.ToList();
        }

        private List<ComicPageSampleModel> CollectSamples(string source, int count, Func<int, ComicPageSampleModel> read)
        {
            var samples = new List<ComicPageSampleModel>();
            var visited = new HashSet<int>();

            for (var anchors = Math.Clamp(count / 10, 8, 16); ; anchors *= 2)
            {
                foreach (var idx in GetSampleIndices(count, Math.Min(anchors, MaxSampleAnchors)).Where(visited.Add))
                {
                    try
                    {
                        var sample = read(idx);
                        if (sample != null)
                        {
                            sample.PageIndex = idx;
                            samples.Add(sample);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Debug(ex, "Failed to sample {0} image {1}", source, idx);
                    }
                }

                if (anchors >= MaxSampleAnchors || anchors >= count - 3 || !ComicPageLayout.NeedsMoreSeams(samples))
                {
                    return samples;
                }
            }
        }

        private static void ProcessSamples(List<ComicPageSampleModel> samples, ComicMediaInfoModel model)
        {
            if (samples.Count == 0)
            {
                return;
            }

            var story = samples.Where(s => !s.IsCover).ToList();

            if (story.Count == 0)
            {
                story = samples;
            }

            model.IsWebtoon = ComicPageLayout.IsWebtoon(story);

            var winningTier = story.GroupBy(s => ComicPageLayout.GetTier(s.Height, s.Width, model.IsWebtoon))
                .OrderByDescending(g => g.Count()).First();
            var dim = winningTier.OrderBy(s => (long)s.Width * s.Height).ElementAt(winningTier.Count() / 2);
            model.ImageWidth = dim.Width;
            model.ImageHeight = dim.Height;
            model.ImageFormat = story.GroupBy(s => s.ImageFormat).OrderByDescending(g => g.Count()).First().Key;
            if (model.ColorProfile != ComicColorProfile.Grayscale)
            {
                model.ColorProfile = story.Count(s => s.ColorProfile == ComicColorProfile.Grayscale) > story.Count / 2
                    ? ComicColorProfile.Grayscale : ComicColorProfile.StandardRGB;
            }
        }

        private void SamplePdfImages(PdfDocument document, ComicMediaInfoModel model)
        {
            var vectorPages = 0;
            var samples = CollectSamples("PDF", document.NumberOfPages, idx =>
            {
                var page = document.GetPage(idx + 1);
                var sample = SamplePdfPage(page, out var isVector);

                if (isVector)
                {
                    vectorPages++;
                }

                return sample;
            });

            if (vectorPages > samples.Count)
            {
                model.IsVector = true;
                model.ImageFormat = "PDF";
                model.QualitySource = QualitySource.Digital;
                _logger.Debug("PDF pages are mostly vector content");
            }
            else if (samples.Count > 0)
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

        private static ComicPageSampleModel SamplePdfPage(UglyToad.PdfPig.Content.Page page, out bool isVector)
        {
            var pageWidth = page.Width;
            var pageHeight = page.Height;
            var placed = new List<PdfPlacedImage>();

            foreach (var image in page.GetImages())
            {
                var bounds = ClampToPage(image.Bounds, pageWidth, pageHeight);
                var area = bounds.Width * bounds.Height;

                if (area <= 0 || image.Bounds.Area <= 0 || image.WidthInSamples <= 1 || image.HeightInSamples <= 1)
                {
                    continue;
                }

                var bpp = image.BitsPerComponent * (image.IsImageMask ? 1 : GetPdfColorComponents(image));
                var swapsAxis = Math.Abs(Math.Sin(image.Bounds.Rotation * Math.PI / 180)) > Math.Abs(Math.Cos(image.Bounds.Rotation * Math.PI / 180));
                var densityX = image.WidthInSamples / Math.Abs(image.Bounds.Width);
                var densityY = image.HeightInSamples / Math.Abs(image.Bounds.Height);
                placed.Add(swapsAxis ? new PdfPlacedImage(bounds, area, densityY, densityX, bpp) : new PdfPlacedImage(bounds, area, densityX, densityY, bpp));
            }

            isVector = !CoversPage(placed.Select(i => i.Bounds), pageWidth, pageHeight, PdfRasterPageCoverage) && HasPdfVectorArt(page, pageWidth, pageHeight);

            if (placed.Count == 0 || isVector)
            {
                return null;
            }

            var largest = placed.Max(i => i.Area);
            var main = placed.Where(i => i.Area >= largest * PdfMainImageShare).ToList();
            var width = main.Max(i => i.Bounds.Right) - main.Min(i => i.Bounds.Left);
            var height = main.Max(i => i.Bounds.Top) - main.Min(i => i.Bounds.Bottom);

            return new ComicPageSampleModel
            {
                Width = (int)Math.Round(width * AreaWeightedUpperMedian(placed, i => i.DensityX)),
                Height = (int)Math.Round(height * AreaWeightedUpperMedian(placed, i => i.DensityY)),
                ImageFormat = "PDF",
                ColorProfile = GetColorProfile(placed.MaxBy(i => i.Area).BitsPerPixel)
            };
        }

        private static UglyToad.PdfPig.Core.PdfRectangle ClampToPage(UglyToad.PdfPig.Core.PdfRectangle bounds, double pageWidth, double pageHeight)
        {
            var corners = new[] { bounds.BottomLeft, bounds.BottomRight, bounds.TopLeft, bounds.TopRight };
            var left = Math.Max(0, corners.Min(c => c.X));
            var right = Math.Min(pageWidth, corners.Max(c => c.X));
            var bottom = Math.Max(0, corners.Min(c => c.Y));
            var top = Math.Min(pageHeight, corners.Max(c => c.Y));

            return new UglyToad.PdfPig.Core.PdfRectangle(left, bottom, Math.Max(left, right), Math.Max(bottom, top));
        }

        private static bool CoversPage(IEnumerable<UglyToad.PdfPig.Core.PdfRectangle> rectangles, double pageWidth, double pageHeight, double share)
        {
            var grid = new bool[PdfCoverageGrid, PdfCoverageGrid];
            var needed = (int)Math.Ceiling(share * PdfCoverageGrid * PdfCoverageGrid);
            var covered = 0;

            foreach (var rectangle in rectangles)
            {
                var (left, right) = GetCoveredCells(rectangle.Left, rectangle.Right, pageWidth);
                var (bottom, top) = GetCoveredCells(rectangle.Bottom, rectangle.Top, pageHeight);

                for (var x = left; x < right; x++)
                {
                    for (var y = bottom; y < top; y++)
                    {
                        if (!grid[x, y])
                        {
                            grid[x, y] = true;

                            if (++covered >= needed)
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        private static CellRange GetCoveredCells(double start, double end, double size)
        {
            var first = (int)Math.Ceiling((start * PdfCoverageGrid / size) - 0.5);
            var last = (int)Math.Ceiling((end * PdfCoverageGrid / size) - 0.5);

            return new CellRange(Math.Clamp(first, 0, PdfCoverageGrid), Math.Clamp(last, 0, PdfCoverageGrid));
        }

        private static bool HasPdfVectorArt(UglyToad.PdfPig.Content.Page page, double pageWidth, double pageHeight)
        {
            var art = page.Paths
                .Where(p => !p.IsClipping && ((p.IsStroked && !IsWhite(p.StrokeColor)) || (p.IsFilled && !IsWhite(p.FillColor))))
                .Select(p => p.GetBoundingRectangle())
                .Where(r => r.HasValue)
                .Select(r => ClampToPage(r.Value, pageWidth, pageHeight))
                .Where(r => r.Width >= PdfMinimumArtSize && r.Height >= PdfMinimumArtSize);

            return CoversPage(art, pageWidth, pageHeight, PdfVectorArtCoverage);
        }

        private static bool IsWhite(UglyToad.PdfPig.Graphics.Colors.IColor color)
        {
            if (color == null || color is UglyToad.PdfPig.Graphics.Colors.PatternColor)
            {
                return false;
            }

            var (r, g, b) = color.ToRGBValues();

            return r >= 0.98 && g >= 0.98 && b >= 0.98;
        }

        private static double AreaWeightedUpperMedian(List<PdfPlacedImage> images, Func<PdfPlacedImage, double> density)
        {
            var ordered = images.OrderBy(density).ToList();
            var half = ordered.Sum(i => i.Area) / 2;
            var sum = 0.0;

            foreach (var image in ordered)
            {
                sum += image.Area;

                if (sum > half)
                {
                    return density(image);
                }
            }

            return density(ordered[^1]);
        }

        private sealed record PdfPlacedImage(UglyToad.PdfPig.Core.PdfRectangle Bounds, double Area, double DensityX, double DensityY, int BitsPerPixel);

        private void SampleArchiveImages(string archivePath, ComicMediaInfoModel model, List<ComicPageInfo> pages)
        {
            var entries = _comicArchiveService.GetImageEntries(archivePath);
            var samples = CollectSamples("archive", entries.Count, idx =>
            {
                using var stream = _comicArchiveService.GetEntryStream(archivePath, entries[idx]);
                if (stream == null)
                {
                    return null;
                }

                var sample = ComicImageReader.Read(stream);
                sample.IsCover = pages?.Any(p => p.Image == idx && p.Type is ComicPageType.FrontCover or ComicPageType.BackCover or ComicPageType.InnerCover) == true;
                return sample;
            });

            ProcessSamples(samples, model);
        }

        private void SampleFolderImages(List<string> imageFiles, ComicMediaInfoModel model)
        {
            imageFiles.Sort(StringComparer.OrdinalIgnoreCase);
            var samples = CollectSamples("folder", imageFiles.Count, idx =>
            {
                using var stream = _diskProvider.OpenReadStream(imageFiles[idx]);
                return ComicImageReader.Read(stream);
            });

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

            return !string.IsNullOrWhiteSpace(scanInfo) ? QualitySource.Scan : QualitySource.Unknown;
        }

        internal string GetContainerFormat(string filename)
        {
            var ext = Path.GetExtension(filename)?.ToLowerInvariant()?.TrimStart('.') ?? "unknown";

            try
            {
                var mimeType = ComicContainerInspector.GetMimeType(filename);
                if (mimeType != null)
                {
                    return mimeType switch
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
            // Try HD companion file first for accurate quality measurement
            var hdPath = FindHdCompanion(filename);

            if (hdPath != null)
            {
                using var hdStream = _diskProvider.OpenReadStream(hdPath);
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

            var samples = CollectSamples("MOBI", images.Count, idx =>
            {
                using var imageStream = metadata.OpenImageStream(idx);
                return imageStream == null ? null : ComicImageReader.Read(imageStream);
            });

            ProcessSamples(samples, model);
        }

        private static List<EpubLocalByteContentFileRef> GetEpubImagesInReadingOrder(IReadOnlyList<EpubLocalByteContentFileRef> images, List<EpubLocalTextContentFileRef> readingOrder)
        {
            if (images == null || images.Count == 0)
            {
                return [];
            }

            var byPath = images.GroupBy(i => i.FilePath, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            var ordered = new List<EpubLocalByteContentFileRef>();

            foreach (var document in readingOrder ?? [])
            {
                var folder = document.FilePath.Contains('/') ? document.FilePath[..document.FilePath.LastIndexOf('/')] : string.Empty;

                foreach (Match match in EpubImageSourceRegex().Matches(document.ReadContent() ?? string.Empty))
                {
                    var source = Uri.UnescapeDataString(match.Groups["src"].Value.Split('#', '?')[0]);
                    if (byPath.TryGetValue(ResolveEpubPath(folder, source), out var image) && !ordered.Contains(image))
                    {
                        ordered.Add(image);
                    }
                }
            }

            ordered.AddRange(images.Except(ordered));
            return ordered;
        }

        private static string ResolveEpubPath(string folder, string source)
        {
            var parts = new List<string>();

            foreach (var part in (source.StartsWith('/') ? source : folder + "/" + source).Split('/'))
            {
                if (part == "..")
                {
                    if (parts.Count > 0)
                    {
                        parts.RemoveAt(parts.Count - 1);
                    }
                }
                else if (part.Length > 0 && part != ".")
                {
                    parts.Add(part);
                }
            }

            return string.Join('/', parts);
        }

        [GeneratedRegex(@"<(?:img|image)\b[^>]*?\s(?:src|xlink:href|href)\s*=\s*[""'](?<src>[^""']+)[""']", RegexOptions.IgnoreCase)]
        private static partial Regex EpubImageSourceRegex();

        private void SampleEpubImages(IReadOnlyList<EpubLocalByteContentFileRef> imageRefs, ComicMediaInfoModel model)
        {
            var samples = CollectSamples("EPUB", imageRefs.Count, idx =>
            {
                using var stream = imageRefs[idx].GetContentStream();
                return ComicImageReader.Read(stream);
            });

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

        private sealed record CellRange(int Start, int End);
    }
}
