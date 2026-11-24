using System;
using System.Collections.Generic;
using System.Linq;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Tokens;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public interface IComicPdfPageImages
    {
        PdfPageImage? GetLosslessPageImage(Page page, Func<IToken, IToken> resolve);
    }

    public class ComicPdfPageImages : IComicPdfPageImages
    {
        private const double PageEdgeTolerance = 0.01;

        private readonly IComicPdfImageInspector _imageInspector;

        public ComicPdfPageImages(IComicPdfImageInspector imageInspector)
        {
            _imageInspector = imageInspector;
        }

        public PdfPageImage? GetLosslessPageImage(Page page, Func<IToken, IToken> resolve)
        {
            var images = page.GetImages().ToList();

            if (images.Count != 1 ||
                page.Operations.Count > ComicPdfTokenizer.MaxOperations ||
                page.Rotation.Value != 0 ||
                !IsPlainPlacement(page, resolve) ||
                HasAnnotations(page, resolve) ||
                page.Paths.Any(p => !p.IsClipping && (p.IsFilled || p.IsStroked)) ||
                page.Paths.Any(p => p.IsClipping && !IsRectangleCovering(p, images[0].BoundingBox)) ||
                page.Letters.Any(l => l.RenderingMode != TextRenderingMode.Neither))
            {
                return null;
            }

            var image = images[0];

            if (image.WidthInSamples <= 0 ||
                image.HeightInSamples <= 0 ||
                image.WidthInSamples > ComicPdfImageInspector.MaxImageSide ||
                image.HeightInSamples > ComicPdfImageInspector.MaxImageSide ||
                (long)image.WidthInSamples * image.HeightInSamples > ComicImageReader.MaxImagePixels ||
                image.RawMemory.Length > ComicImageReader.MaxImageBytes ||
                image.IsImageMask ||
                image.IsInlineImage ||
                image.MaskImage != null ||
                image.Decode?.Count > 0 ||
                image.ImageDictionary.ContainsKey(NameToken.Mask) ||
                image.ImageDictionary.ContainsKey(NameToken.Smask) ||
                !FillsPage(image.BoundingBox, page.Width, page.Height))
            {
                return null;
            }

            if (_imageInspector.IsJpeg(image))
            {
                var data = image.RawMemory.ToArray();

                return _imageInspector.IsPlainJpegColorSpace(image) && data.Length > 2 && data[0] == 0xFF && data[1] == 0xD8 ? new PdfPageImage(data, ".jpg") : null;
            }

            return _imageInspector.IsPlainPngColorSpace(image) && _imageInspector.IsImageDataBounded(image) && image.TryGetPng(out var png) ? new PdfPageImage(png, ".png") : null;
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
                        if (stack.Count >= ComicPdfTokenizer.MaxStateDepth)
                        {
                            return false;
                        }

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

        private sealed record PageTransform(double A, double B, double C, double D);
    }
}
