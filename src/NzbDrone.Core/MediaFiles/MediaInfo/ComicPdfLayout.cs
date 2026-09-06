using System;
using System.Collections.Generic;
using System.Linq;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Graphics.Colors;
using UglyToad.PdfPig.Tokens;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public static class ComicPdfLayout
    {
        private const double RasterPageCoverage = 0.5;
        private const double MainImageShare = 0.1;
        private const double VectorArtCoverage = 0.25;
        private const double MinimumArtSize = 2;
        private const int CoverageGrid = 128;
        private const double PageEdgeTolerance = 0.01;

        public static ComicPageSampleModel SamplePage(Page page, out bool isVector)
        {
            var pageWidth = page.Width;
            var pageHeight = page.Height;
            var placed = GetPlacedImages(page);

            isVector = !CoversPage(placed.Select(i => i.Bounds), pageWidth, pageHeight, RasterPageCoverage) && HasPdfVectorArt(page, pageWidth, pageHeight);

            if (placed.Count == 0 || isVector)
            {
                return null;
            }

            var largest = placed.Max(i => i.Area);
            var main = placed.Where(i => i.Area >= largest * MainImageShare).ToList();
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

        public static (byte[] Data, string Extension)? GetLosslessPageImage(Page page, Func<IToken, IToken> resolve)
        {
            var images = page.GetImages().ToList();

            if (images.Count != 1 ||
                page.Rotation.Value != 0 ||
                !IsPlainPlacement(page, resolve) ||
                HasAnnotations(page, resolve) ||
                page.Paths.Any(p => !p.IsClipping && (p.IsFilled || p.IsStroked)) ||
                page.Paths.Any(p => p.IsClipping && !IsRectangleCovering(p, images[0].Bounds)) ||
                page.Letters.Any(l => l.RenderingMode != TextRenderingMode.Neither))
            {
                return null;
            }

            var image = images[0];

            if (image.IsImageMask ||
                image.IsInlineImage ||
                image.MaskImage != null ||
                image.Decode?.Count > 0 ||
                image.ImageDictionary.ContainsKey(NameToken.Mask) ||
                image.ImageDictionary.ContainsKey(NameToken.Smask) ||
                !FillsPage(image.Bounds, page.Width, page.Height))
            {
                return null;
            }

            if (IsJpeg(image))
            {
                var data = image.RawMemory.ToArray();

                return IsPlainJpegColorSpace(image) && data.Length > 2 && data[0] == 0xFF && data[1] == 0xD8 ? (data, ".jpg") : null;
            }

            return IsPlainPngColorSpace(image) && image.TryGetPng(out var png) ? (png, ".png") : null;
        }

        private static bool IsPlainPlacement(Page page, Func<IToken, IToken> resolve)
        {
            var matrix = new PageTransform(1.0, 0.0, 0.0, 1.0);
            var stack = new Stack<PageTransform>();
            var placements = 0;

            foreach (var operation in page.Operations)
            {
                switch (operation)
                {
                    case UglyToad.PdfPig.Graphics.Operations.SpecialGraphicsState.Push:
                        stack.Push(matrix);
                        break;
                    case UglyToad.PdfPig.Graphics.Operations.SpecialGraphicsState.Pop:
                        matrix = stack.Count > 0 ? stack.Pop() : matrix;
                        break;
                    case UglyToad.PdfPig.Graphics.Operations.SpecialGraphicsState.ModifyCurrentTransformationMatrix cm:
                        var a = Convert.ToDouble(cm.Value[0]);
                        var b = Convert.ToDouble(cm.Value[1]);
                        var c = Convert.ToDouble(cm.Value[2]);
                        var d = Convert.ToDouble(cm.Value[3]);
                        matrix = new PageTransform((a * matrix.A) + (b * matrix.C), (a * matrix.B) + (b * matrix.D), (c * matrix.A) + (d * matrix.C), (c * matrix.B) + (d * matrix.D));
                        break;
                    case UglyToad.PdfPig.Graphics.Operations.InvokeNamedXObject invoke:
                        placements++;

                        if (matrix.A <= 0 || matrix.D <= 0 || Math.Abs(matrix.B) > 1e-6 || Math.Abs(matrix.C) > 1e-6 ||
                            GetResource(page, resolve, "XObject", invoke.Name) is not StreamToken { StreamDictionary: var xobject } ||
                            !xobject.TryGet(NameToken.Create("Subtype"), out var subtype) ||
                            resolve(subtype) is not NameToken { Data: "Image" })
                        {
                            return false;
                        }

                        break;
                    case UglyToad.PdfPig.Graphics.Operations.SpecialGraphicsState.SetGraphicsStateParametersFromDictionary state:
                        if (GetResource(page, resolve, "ExtGState", state.Name) is not DictionaryToken parameters || !IsNeutralGraphicsState(parameters, resolve))
                        {
                            return false;
                        }

                        break;
                    case UglyToad.PdfPig.Graphics.Operations.InlineImages.BeginInlineImage:
                    case UglyToad.PdfPig.Graphics.Operations.PaintShading:
                        return false;
                }
            }

            return placements == 1;
        }

        private static bool HasAnnotations(Page page, Func<IToken, IToken> resolve)
        {
            return page.Dictionary.TryGet(NameToken.Create("Annots"), out var annotations) &&
                   resolve(annotations) is not ArrayToken { Length: 0 };
        }

        private static IToken GetResource(Page page, Func<IToken, IToken> resolve, string category, NameToken name)
        {
            if (!page.Dictionary.TryGet(NameToken.Create("Resources"), out var resources) ||
                resolve(resources) is not DictionaryToken resourceDictionary ||
                !resourceDictionary.TryGet(NameToken.Create(category), out var entries) ||
                resolve(entries) is not DictionaryToken entryDictionary ||
                !entryDictionary.TryGet(name, out var entry))
            {
                return null;
            }

            return resolve(entry);
        }

        private static bool IsNeutralGraphicsState(DictionaryToken parameters, Func<IToken, IToken> resolve)
        {
            foreach (var (key, value) in parameters.Data)
            {
                var neutral = key switch
                {
                    "CA" or "ca" => resolve(value) is NumericToken { Double: >= 1 },
                    "SMask" => resolve(value) is NameToken { Data: "None" },
                    "BM" => resolve(value) is NameToken { Data: "Normal" or "Compatible" },
                    "Type" or "RI" or "OP" or "op" or "OPM" or "SA" or "FL" or "SM" or "AIS" or "TK" or "LW" or "LC" or "LJ" or "ML" or "D" => true,
                    _ => false
                };

                if (!neutral)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsRectangleCovering(UglyToad.PdfPig.Graphics.PdfPath clip, PdfRectangle bounds)
        {
            if (clip.Count != 1 || !clip[0].IsDrawnAsRectangle || clip[0].GetDrawnRectangle() is not { } rectangle ||
                Math.Abs(Math.Sin(2 * rectangle.Rotation * Math.PI / 180)) > 1e-6)
            {
                return false;
            }

            var corners = new[] { rectangle.BottomLeft, rectangle.BottomRight, rectangle.TopLeft, rectangle.TopRight };

            return corners.Min(c => c.X) <= bounds.Left + 1 &&
                   corners.Min(c => c.Y) <= bounds.Bottom + 1 &&
                   corners.Max(c => c.X) >= bounds.Right - 1 &&
                   corners.Max(c => c.Y) >= bounds.Top - 1;
        }

        private static bool FillsPage(PdfRectangle bounds, double pageWidth, double pageHeight)
        {
            var toleranceX = pageWidth * PageEdgeTolerance;
            var toleranceY = pageHeight * PageEdgeTolerance;

            return Math.Abs(bounds.Left) <= toleranceX &&
                   Math.Abs(bounds.Bottom) <= toleranceY &&
                   Math.Abs(bounds.Right - pageWidth) <= toleranceX &&
                   Math.Abs(bounds.Top - pageHeight) <= toleranceY;
        }

        private static bool IsPlainJpegColorSpace(IPdfImage image)
        {
            if (image.ImageDictionary.ContainsKey(NameToken.DecodeParms))
            {
                return false;
            }

            return image.ColorSpaceDetails?.Type is ColorSpace.DeviceGray or ColorSpace.DeviceRGB;
        }

        private static bool IsPlainPngColorSpace(IPdfImage image)
        {
            var details = image.ColorSpaceDetails;

            if (image.BitsPerComponent > 8 || details == null)
            {
                return false;
            }

            return details.Type is ColorSpace.DeviceGray or ColorSpace.DeviceRGB ||
                   (details is IndexedColorSpaceDetails indexed && indexed.BaseColorSpace?.Type is ColorSpace.DeviceGray or ColorSpace.DeviceRGB);
        }

        private static bool IsJpeg(IPdfImage image)
        {
            if (!image.ImageDictionary.TryGet(NameToken.Filter, out var filter))
            {
                return false;
            }

            return filter switch
            {
                NameToken name => name.Data == "DCTDecode",
                ArrayToken { Length: 1 } array => array[0] is NameToken { Data: "DCTDecode" },
                _ => false
            };
        }

        private static List<PdfPlacedImage> GetPlacedImages(Page page)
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
                placed.Add(swapsAxis ? new PdfPlacedImage(image, bounds, area, densityY, densityX, bpp) : new PdfPlacedImage(image, bounds, area, densityX, densityY, bpp));
            }

            return placed;
        }

        private static PdfRectangle ClampToPage(PdfRectangle bounds, double pageWidth, double pageHeight)
        {
            var corners = new[] { bounds.BottomLeft, bounds.BottomRight, bounds.TopLeft, bounds.TopRight };
            var left = Math.Max(0, corners.Min(c => c.X));
            var right = Math.Min(pageWidth, corners.Max(c => c.X));
            var bottom = Math.Max(0, corners.Min(c => c.Y));
            var top = Math.Min(pageHeight, corners.Max(c => c.Y));

            return new PdfRectangle(left, bottom, Math.Max(left, right), Math.Max(bottom, top));
        }

        private static bool CoversPage(IEnumerable<PdfRectangle> rectangles, double pageWidth, double pageHeight, double share)
        {
            var grid = new bool[CoverageGrid, CoverageGrid];
            var needed = (int)Math.Ceiling(share * CoverageGrid * CoverageGrid);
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
            var first = (int)Math.Ceiling((start * CoverageGrid / size) - 0.5);
            var last = (int)Math.Ceiling((end * CoverageGrid / size) - 0.5);

            return new CellRange(Math.Clamp(first, 0, CoverageGrid), Math.Clamp(last, 0, CoverageGrid));
        }

        private static bool HasPdfVectorArt(Page page, double pageWidth, double pageHeight)
        {
            var art = page.Paths
                .Where(p => !p.IsClipping && ((p.IsStroked && !IsWhite(p.StrokeColor)) || (p.IsFilled && !IsWhite(p.FillColor))))
                .Select(p => p.GetBoundingRectangle())
                .Where(r => r.HasValue)
                .Select(r => ClampToPage(r.Value, pageWidth, pageHeight))
                .Where(r => r.Width >= MinimumArtSize && r.Height >= MinimumArtSize);

            return CoversPage(art, pageWidth, pageHeight, VectorArtCoverage);
        }

        private static bool IsWhite(IColor color)
        {
            if (color == null || color is PatternColor)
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

        private sealed record PdfPlacedImage(IPdfImage Image, PdfRectangle Bounds, double Area, double DensityX, double DensityY, int BitsPerPixel);

        private static int GetPdfColorComponents(IPdfImage img)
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

        private sealed record PageTransform(double A, double B, double C, double D);

        private sealed record CellRange(int Start, int End);
    }
}
