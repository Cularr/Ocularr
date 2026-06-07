using System;
using System.IO;
using NzbDrone.Core.MediaFiles.MediaInfo;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.PixelFormats;

namespace NzbDrone.Core.MediaFiles
{
    internal static class ComicImageReader
    {
        public const long MaxImageBytes = 150 * 1024 * 1024;
        public const long MaxImagePixels = 100_000_000;

        public static (int Width, int Height, string Format, ComicColorProfile Color) Read(Stream source, long maxBytes = MaxImageBytes)
        {
            using var buffer = LimitedRead.ToMemory(source, maxBytes, "Image");
            try
            {
                var info = Image.Identify(buffer);
                var format = info.Metadata.DecodedImageFormat?.Name ?? "Unknown";

                if ((long)info.Width * info.Height > MaxImagePixels)
                {
                    return (info.Width, info.Height, format, ComicColorProfile.Unknown);
                }

                buffer.Position = 0;
                using var image = Image.Load<Rgba32>(new DecoderOptions { MaxFrames = 1, TargetSize = new Size(256, 256) }, buffer);
                return (info.Width, info.Height, format, GetColor(image));
            }
            catch (UnknownImageFormatException)
            {
                using var avif = NetVips.Image.HeifloadBuffer(buffer.ToArray(), n: 1);
                var width = avif.Width;
                var height = avif.Height;

                if ((long)width * height > MaxImagePixels)
                {
                    return (width, height, "AVIF", ComicColorProfile.Unknown);
                }

                using var thumbnail = avif.ThumbnailImage(256, height: 256);
                using var image = Image.Load<Rgba32>(thumbnail.WriteToBuffer(".png"));
                return (width, height, "AVIF", GetColor(image));
            }
        }

        private static ComicColorProfile GetColor(Image<Rgba32> image)
        {
            var color = false;
            image.ProcessPixelRows(accessor =>
            {
                for (var y = 0; y < accessor.Height && !color; y++)
                {
                    foreach (var pixel in accessor.GetRowSpan(y))
                    {
                        if (pixel.A > 0 && (Math.Abs(pixel.R - pixel.G) > 4 || Math.Abs(pixel.R - pixel.B) > 4 || Math.Abs(pixel.G - pixel.B) > 4))
                        {
                            color = true;
                            break;
                        }
                    }
                }
            });
            return color ? ComicColorProfile.StandardRGB : ComicColorProfile.Grayscale;
        }
    }
}
