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

        private const int ThumbnailWidth = 256;

        public static ComicPageSampleModel Read(Stream source, long maxBytes = MaxImageBytes)
        {
            using var buffer = LimitedRead.ToMemory(source, maxBytes, "Image");
            try
            {
                var info = Image.Identify(buffer);
                var format = info.Metadata.DecodedImageFormat?.Name ?? "Unknown";

                if ((long)info.Width * info.Height > MaxImagePixels)
                {
                    return new ComicPageSampleModel { Width = info.Width, Height = info.Height, ImageFormat = format, ColorProfile = ComicColorProfile.Unknown };
                }

                buffer.Position = 0;
                using var image = Image.Load<Rgba32>(new DecoderOptions { MaxFrames = 1, TargetSize = GetThumbnailSize(info.Width, info.Height) }, buffer);
                return CreateSample(info.Width, info.Height, format, image);
            }
            catch (UnknownImageFormatException)
            {
                using var avif = NetVips.Image.HeifloadBuffer(buffer.ToArray(), n: 1);
                var width = avif.Width;
                var height = avif.Height;

                if ((long)width * height > MaxImagePixels)
                {
                    return new ComicPageSampleModel { Width = width, Height = height, ImageFormat = "AVIF", ColorProfile = ComicColorProfile.Unknown };
                }

                var size = GetThumbnailSize(width, height);
                using var thumbnail = avif.ThumbnailImage(size.Width, height: size.Height);
                using var image = Image.Load<Rgba32>(thumbnail.WriteToBuffer(".png"));
                return CreateSample(width, height, "AVIF", image);
            }
        }

        private static Size GetThumbnailSize(int width, int height)
        {
            return width <= ThumbnailWidth ? new Size(width, height) : new Size(ThumbnailWidth, Math.Max(1, (int)((long)height * ThumbnailWidth / width)));
        }

        private static ComicPageSampleModel CreateSample(int width, int height, string format, Image<Rgba32> image)
        {
            return new ComicPageSampleModel
            {
                Width = width,
                Height = height,
                ImageFormat = format,
                ColorProfile = GetColor(image),
                TopEdge = GetEdge(image, 0),
                BottomEdge = GetEdge(image, image.Height - 1)
            };
        }

        private static byte[] GetEdge(Image<Rgba32> image, int y)
        {
            var edge = new byte[ComicPageLayout.EdgeSamples];

            for (var i = 0; i < edge.Length; i++)
            {
                var pixel = image[i * image.Width / edge.Length, y];
                edge[i] = (byte)(((pixel.R * 299) + (pixel.G * 587) + (pixel.B * 114)) / 1000);
            }

            return edge;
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
