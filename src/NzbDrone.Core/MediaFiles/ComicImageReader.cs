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
        public static (int Width, int Height, string Format, ComicColorProfile Color) Read(Stream source)
        {
            using var buffer = new MemoryStream();
            source.CopyTo(buffer);
            buffer.Position = 0;
            try
            {
                var info = Image.Identify(buffer);
                buffer.Position = 0;
                using var image = Image.Load<Rgba32>(new DecoderOptions { MaxFrames = 1, TargetSize = new Size(256, 256) }, buffer);
                return (info.Width, info.Height, info.Metadata.DecodedImageFormat?.Name ?? "Unknown", GetColor(image));
            }
            catch (UnknownImageFormatException)
            {
                using var avif = NetVips.Image.HeifloadBuffer(buffer.ToArray(), n: 1);
                var width = avif.Width;
                var height = avif.Height;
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
