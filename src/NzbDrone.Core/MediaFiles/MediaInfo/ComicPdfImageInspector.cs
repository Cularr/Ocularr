using System;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Graphics.Colors;
using UglyToad.PdfPig.Tokens;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public interface IComicPdfImageInspector
    {
        bool IsImageDataBounded(IPdfImage image);
        bool IsPlainJpegColorSpace(IPdfImage image);
        bool IsPlainPngColorSpace(IPdfImage image);
        bool IsJpeg(IPdfImage image);
    }

    public class ComicPdfImageInspector : IComicPdfImageInspector
    {
        public const int MaxImageSide = 30_000;

        private readonly IComicPdfStreamDecoder _decoder;

        public ComicPdfImageInspector(IComicPdfStreamDecoder decoder)
        {
            _decoder = decoder;
        }

        public bool IsImageDataBounded(IPdfImage image)
        {
            var rowBytes = (((long)image.WidthInSamples * GetPdfColorComponents(image) * image.BitsPerComponent) + 7) / 8;

            if (image.BitsPerComponent is not (1 or 2 or 4 or 8 or 16))
            {
                return false;
            }

            var expected = Math.Min(ComicImageReader.MaxImageBytes, ((rowBytes + 1) * image.HeightInSamples) + 1024);
            var filters = ComicPdfFilter.GetFilters(image.ImageDictionary);
            var data = image.RawMemory.ToArray();

            if (_decoder.HasAbbreviatedFilterKeys(image.ImageDictionary) || !HasPlainPredictor(image, rowBytes))
            {
                return false;
            }

            return filters.Count switch
            {
                0 => data.Length <= expected,
                1 when ComicPdfFilter.Classify(filters[0]) == ComicPdfFilterKind.Flate => _decoder.Inflate(data, expected) != null,
                _ => false
            };
        }

        private static bool HasPlainPredictor(IPdfImage image, long rowBytes)
        {
            var hasParameters = image.ImageDictionary.TryGet(NameToken.DecodeParms, out var parameters);

            if (!hasParameters || parameters is NullToken)
            {
                return true;
            }

            if ((parameters is ArrayToken { Length: 1 } array ? array[0] : parameters) is not DictionaryToken dictionary)
            {
                return false;
            }

            int Get(string key, int fallback) => dictionary.TryGet(NameToken.Create(key), out var value) ? value is NumericToken number ? number.Int : -1 : fallback;

            var predictor = Get("Predictor", 1);

            return predictor == 1 ||
                   (predictor is 2 or (>= 10 and <= 15) &&
                    Get("Columns", 1) == image.WidthInSamples &&
                    Get("Colors", 1) == GetPdfColorComponents(image) &&
                    Get("BitsPerComponent", 8) == image.BitsPerComponent &&
                    rowBytes > 0);
        }

        public bool IsPlainJpegColorSpace(IPdfImage image)
        {
            if (image.ImageDictionary.ContainsKey(NameToken.DecodeParms))
            {
                return false;
            }

            return image.ColorSpaceDetails?.Type is ColorSpace.DeviceGray or ColorSpace.DeviceRGB;
        }

        public bool IsPlainPngColorSpace(IPdfImage image)
        {
            var details = image.ColorSpaceDetails;

            if (image.BitsPerComponent > 8 || details == null)
            {
                return false;
            }

            return details.Type is ColorSpace.DeviceGray or ColorSpace.DeviceRGB ||
                   (details is IndexedColorSpaceDetails indexed && indexed.BaseColorSpace?.Type is ColorSpace.DeviceGray or ColorSpace.DeviceRGB);
        }

        public bool IsJpeg(IPdfImage image)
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
    }
}
