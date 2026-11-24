using System;
using System.Collections.Generic;
using System.Linq;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Graphics.Colors;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public interface IComicPdfPageSampler
    {
        ComicPageSampleModel SamplePage(Page page, out bool isVector);
    }

    public class ComicPdfPageSampler : IComicPdfPageSampler
    {
        private const double RasterPageCoverage = 0.5;
        private const double MainImageShare = 0.1;
        private const double ColorImageShare = 0.25;
        private const double VectorArtCoverage = 0.25;
        private const double MinimumArtSize = 2;
        private const int CoverageGrid = 128;
        private const int MaxPlacedImages = 1_000;
        private const int MaxCoverageShapes = 10_000;

        private readonly IComicPdfColor _comicPdfColor;

        public ComicPdfPageSampler(IComicPdfColor comicPdfColor)
        {
            _comicPdfColor = comicPdfColor;
        }

        public ComicPageSampleModel SamplePage(Page page, out bool isVector)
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
                ColorProfile = placed.Count(i => i.Area >= largest * ColorImageShare) > 1 ? ComicColorProfile.Unknown : _comicPdfColor.Classify(placed.MaxBy(i => i.Area).Image)
            };
        }

        private static List<PdfPlacedImage> GetPlacedImages(Page page)
        {
            var pageWidth = page.Width;
            var pageHeight = page.Height;
            var placed = new List<PdfPlacedImage>();

            foreach (var image in page.GetImages().Take(MaxPlacedImages))
            {
                var bounds = ClampToPage(image.BoundingBox, pageWidth, pageHeight);
                var area = bounds.Width * bounds.Height;

                if (area <= 0 || image.BoundingBox.Area <= 0 || image.WidthInSamples <= 1 || image.HeightInSamples <= 1)
                {
                    continue;
                }

                var swapsAxis = Math.Abs(Math.Sin(image.BoundingBox.Rotation * Math.PI / 180)) > Math.Abs(Math.Cos(image.BoundingBox.Rotation * Math.PI / 180));
                var densityX = image.WidthInSamples / Math.Abs(image.BoundingBox.Width);
                var densityY = image.HeightInSamples / Math.Abs(image.BoundingBox.Height);
                placed.Add(swapsAxis ? new PdfPlacedImage(image, bounds, area, densityY, densityX) : new PdfPlacedImage(image, bounds, area, densityX, densityY));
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

            foreach (var rectangle in rectangles.Take(MaxCoverageShapes))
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

        private sealed record PdfPlacedImage(IPdfImage Image, PdfRectangle Bounds, double Area, double DensityX, double DensityY);

        private sealed record CellRange(int Start, int End);
    }
}
