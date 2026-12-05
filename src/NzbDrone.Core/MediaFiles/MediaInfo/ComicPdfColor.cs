using System;
using System.IO;
using System.Linq;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Graphics.Colors;
using UglyToad.PdfPig.Tokens;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public interface IComicPdfColor
    {
        ComicColorProfile Classify(IPdfImage image);
    }

    public class ComicPdfColor : IComicPdfColor
    {
        private readonly IComicPdfImageInspector _imageInspector;
        private readonly IVipsImageService _vipsImageService;

        public ComicPdfColor(IComicPdfImageInspector imageInspector, IVipsImageService vipsImageService)
        {
            _imageInspector = imageInspector;
            _vipsImageService = vipsImageService;
        }

        public ComicColorProfile Classify(IPdfImage image)
        {
            if (IsGray(image))
            {
                return ComicColorProfile.Grayscale;
            }

            try
            {
                var data = GetDecodableImage(image);

                if (data == null)
                {
                    return ComicColorProfile.Unknown;
                }

                using var stream = new MemoryStream(data);

                return _vipsImageService.ReadPage(stream).ColorProfile;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return ComicColorProfile.Unknown;
            }
        }

        private static bool IsGray(IPdfImage image)
        {
            if (image.IsImageMask)
            {
                return true;
            }

            if (ComicPdfFilter.GetFilters(image.ImageDictionary).Any(f => f is NameToken { Data: "JBIG2Decode" or "CCITTFaxDecode" or "CCF" }))
            {
                return true;
            }

            return image.ColorSpaceDetails?.Type is ColorSpace.DeviceGray or ColorSpace.CalGray ||
                   image.ColorSpaceDetails is ICCBasedColorSpaceDetails { NumberOfColorComponents: 1 };
        }

        private byte[] GetDecodableImage(IPdfImage image)
        {
            if (image.WidthInSamples <= 0 ||
                image.HeightInSamples <= 0 ||
                image.WidthInSamples > ComicPdfImageInspector.MaxImageSide ||
                image.HeightInSamples > ComicPdfImageInspector.MaxImageSide ||
                (long)image.WidthInSamples * image.HeightInSamples > ComicImageReader.MaxImagePixels ||
                image.RawMemory.Length > ComicImageReader.MaxImageBytes ||
                image.MaskImage != null ||
                image.Decode?.Count > 0 ||
                image.ImageDictionary.ContainsKey(NameToken.Mask) ||
                image.ImageDictionary.ContainsKey(NameToken.Smask))
            {
                return null;
            }

            if (_imageInspector.IsJpeg(image))
            {
                var data = image.RawMemory.ToArray();

                return image.ColorSpaceDetails?.Type == ColorSpace.DeviceRGB && _imageInspector.IsPlainJpegColorSpace(image) && data.Length > 2 && data[0] == 0xFF && data[1] == 0xD8 ? data : null;
            }

            return _imageInspector.IsPlainPngColorSpace(image) && _imageInspector.IsImageDataBounded(image) && image.TryGetPng(out var png) ? png : null;
        }
    }
}
