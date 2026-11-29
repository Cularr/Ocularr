using System;
using System.IO;
using System.Threading;
using NzbDrone.Core.MediaFiles.MediaInfo;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Bmp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;

namespace NzbDrone.Core.MediaFiles
{
    internal static class ComicImageReader
    {
        public const long MaxImageBytes = 150 * 1024 * 1024;
        public const long MaxSampleBytes = 64 * 1024 * 1024;
        public const long MaxImagePixels = 100_000_000;

        private const int ThumbnailWidth = 256;
        private const long MaxParallelImagePixels = 25_000_000;

        private static readonly SemaphoreSlim LargeImageGate = new(1, 1);

        internal static readonly SixLabors.ImageSharp.Configuration PageConfiguration = new(new JpegConfigurationModule(), new PngConfigurationModule(), new WebpConfigurationModule(), new GifConfigurationModule(), new BmpConfigurationModule());

        public static string GetMimeType(Stream source)
        {
            try
            {
                return Image.DetectFormat(new DecoderOptions { Configuration = PageConfiguration }, source).DefaultMimeType;
            }
            catch (UnknownImageFormatException)
            {
                return null;
            }
        }

        public static bool HasImageSignature(ReadOnlySpan<byte> header)
        {
            return header.Length >= 4 &&
                   ((header[0] == 0xFF && header[1] == 0xD8) ||
                    (header[0] == 0x89 && header[1] == 'P' && header[2] == 'N' && header[3] == 'G') ||
                    (header[0] == 'G' && header[1] == 'I' && header[2] == 'F') ||
                    (header[0] == 'B' && header[1] == 'M') ||
                    (header[0] == 'I' && header[1] == 'I' && header[2] == 42 && header[3] == 0) ||
                    (header[0] == 'M' && header[1] == 'M' && header[2] == 0 && header[3] == 42) ||
                    (header[0] == 0xFF && header[1] == 0x4F && header[2] == 0xFF && header[3] == 0x51) ||
                    (header[0] == 0xFF && header[1] == 0x0A) ||
                    (header.Length >= 12 && header[0] == 0 && header[1] == 0 && header[2] == 0 && header[3] == 12 && header[4] == 'J' && header[5] == 'X' && header[6] == 'L' && header[7] == ' ' && header[8] == 0x0D && header[9] == 0x0A && header[10] == 0x87 && header[11] == 0x0A) ||
                    (header.Length >= 8 && header[0] == 0 && header[1] == 0 && header[2] == 0 && header[3] == 12 && header[4] == 'j' && header[5] == 'P' && header[6] == ' ' && header[7] == ' ') ||
                    (header.Length >= 12 && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F' && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P') ||
                    (header.Length >= 12 && header[4] == 'f' && header[5] == 't' && header[6] == 'y' && header[7] == 'p'));
        }

        public static ComicPageSampleModel Read(Stream source, long maxBytes = MaxImageBytes)
        {
            if (source is MemoryStream { Position: 0 } memory && memory.Length <= maxBytes)
            {
                return Read(memory);
            }

            using var buffer = LimitedRead.ToMemory(source, maxBytes, "Image");

            return Read(buffer);
        }

        private static ComicPageSampleModel Read(MemoryStream buffer)
        {
            try
            {
                var info = Image.Identify(new DecoderOptions { Configuration = PageConfiguration }, buffer);
                var format = info.Metadata.DecodedImageFormat?.Name ?? "Unknown";
                int? quality = info.Metadata.DecodedImageFormat is JpegFormat ? info.Metadata.GetJpegMetadata().Quality : null;

                if ((long)info.Width * info.Height > MaxImagePixels)
                {
                    return new ComicPageSampleModel { Width = info.Width, Height = info.Height, ImageFormat = format, ColorProfile = ComicColorProfile.Unknown, JpegQuality = quality };
                }

                buffer.Position = 0;
                using var image = Decode((long)info.Width * info.Height, () => Image.Load<Rgba32>(new DecoderOptions { Configuration = PageConfiguration, MaxFrames = 1, TargetSize = GetThumbnailSize(info.Width, info.Height) }, buffer));
                return CreateSample(info.Width, info.Height, format, image, quality);
            }
            catch (UnknownImageFormatException)
            {
                var bytes = buffer.TryGetBuffer(out var segment) && segment.Offset == 0 && segment.Count == segment.Array.Length ? segment.Array : buffer.ToArray();
                var loader = NetVips.Image.FindLoadBuffer(bytes);
                var (loaded, format) = loader switch
                {
                    "VipsForeignLoadHeifBuffer" => (NetVips.Image.HeifloadBuffer(bytes, n: 1), "AVIF"),
                    "VipsForeignLoadTiffBuffer" => (NetVips.Image.TiffloadBuffer(bytes), "TIFF"),
                    _ => (null, null)
                };

                if (loaded != null && format == "AVIF" && !(loaded.Contains("heif-compression") && loaded.Get("heif-compression") as string == "av1"))
                {
                    loaded.Dispose();
                    loaded = null;
                }

                if (loaded == null)
                {
                    return ComicImageHeader.TryReadSize(bytes, out var headerWidth, out var headerHeight, out var headerFormat)
                        ? new ComicPageSampleModel { Width = headerWidth, Height = headerHeight, ImageFormat = headerFormat, ColorProfile = ComicColorProfile.Unknown }
                        : throw new UnknownImageFormatException($"Unsupported page format {loader ?? "unknown"}");
                }

                using var page = loaded;
                var width = page.Width;
                var height = page.Height;

                if ((long)width * height > MaxImagePixels)
                {
                    return new ComicPageSampleModel { Width = width, Height = height, ImageFormat = format, ColorProfile = ComicColorProfile.Unknown };
                }

                var size = GetThumbnailSize(width, height);
                using var image = Decode((long)width * height, () =>
                {
                    using var thumbnail = page.ThumbnailImage(size.Width, height: size.Height);
                    return Image.Load<Rgba32>(new DecoderOptions { Configuration = PageConfiguration }, thumbnail.WriteToBuffer(".png"));
                });
                return CreateSample(width, height, format, image, null);
            }
        }

        private static Image<Rgba32> Decode(long pixels, Func<Image<Rgba32>> decode)
        {
            if (pixels <= MaxParallelImagePixels)
            {
                return decode();
            }

            LargeImageGate.Wait();

            try
            {
                return decode();
            }
            finally
            {
                LargeImageGate.Release();
            }
        }

        private static Size GetThumbnailSize(int width, int height)
        {
            return width <= ThumbnailWidth ? new Size(width, height) : new Size(ThumbnailWidth, Math.Max(1, (int)((long)height * ThumbnailWidth / width)));
        }

        private static ComicPageSampleModel CreateSample(int width, int height, string format, Image<Rgba32> image, int? quality)
        {
            return new ComicPageSampleModel
            {
                Width = width,
                Height = height,
                ImageFormat = format,
                ColorProfile = ComicPageColor.Classify(image),
                JpegQuality = quality,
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
    }
}
