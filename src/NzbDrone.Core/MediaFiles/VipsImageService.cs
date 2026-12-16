using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using NLog;
using NzbDrone.Core.MediaFiles.MediaInfo;

namespace NzbDrone.Core.MediaFiles
{
    public interface IVipsImageService
    {
        ComicPageSampleModel ReadPage(Stream source, long maxBytes = ComicImageReader.MaxImageBytes);
        void Resize(string source, string destination, int height);
    }

    public class VipsImageService : IVipsImageService
    {
        private const int ThumbnailWidth = 256;
        private const int MaxThumbnailHeight = 10_000_000;
        private const long MaxParallelImagePixels = 25_000_000;
        private const int CoverJpegQuality = 92;
        private const int DarkBarLuma = 32;
        private const int BarLumaTolerance = 16;
        private const int MinimumBarShare = 20;

        private static readonly Dictionary<string, string> PageLoaders = new(StringComparer.Ordinal)
        {
            { "VipsForeignLoadJpegBuffer", "JPEG" },
            { "VipsForeignLoadPngBuffer", "PNG" },
            { "VipsForeignLoadWebpBuffer", "Webp" },
            { "VipsForeignLoadNsgifBuffer", "GIF" },
            { "VipsForeignLoadTiffBuffer", "TIFF" },
            { "VipsForeignLoadHeifBuffer", "AVIF" }
        };

        private static readonly HashSet<string> CoverLoaders = new(StringComparer.Ordinal)
        {
            "VipsForeignLoadJpegFile",
            "VipsForeignLoadPngFile",
            "VipsForeignLoadWebpFile"
        };

        private readonly Logger _logger;

        public VipsImageService(Logger logger)
        {
            _logger = logger;
            Available = NetVips.ModuleInitializer.VipsInitialized;

            if (!Available)
            {
                _logger.Warn(NetVips.ModuleInitializer.Exception, "libvips is not available, comic pages are read from their headers only and covers are not resized");
                return;
            }

            NetVips.Cache.Max = 0;
            NetVips.Operation.Block("VipsForeignLoad", true);

            foreach (var loader in PageLoaders.Keys)
            {
                NetVips.Operation.Block(loader[..^"Buffer".Length], false);
            }

            NetVips.Log.SetLogHandler("VIPS", NetVips.Enums.LogLevelFlags.Error | NetVips.Enums.LogLevelFlags.Critical | NetVips.Enums.LogLevelFlags.Warning, (domain, _, message) => _logger.Debug("{0}: {1}", domain, message));
        }

        public ComicPageSampleModel ReadPage(Stream source, long maxBytes = ComicImageReader.MaxImageBytes)
        {
            if (source is MemoryStream { Position: 0 } memory && memory.Length <= maxBytes)
            {
                return ReadPage(memory);
            }

            using var buffer = LimitedRead.ToMemory(source, maxBytes, "Image");

            return ReadPage(buffer);
        }

        public void Resize(string source, string destination, int height)
        {
            if (!Available)
            {
                throw new NotSupportedException("Resizing covers requires libvips");
            }

            var loader = NetVips.Image.FindLoad(source);

            if (loader == null || !CoverLoaders.Contains(loader))
            {
                throw new NotSupportedException($"Unsupported cover format {loader ?? "unknown"}");
            }

            using var cover = WithoutCmykProfile(NetVips.Image.NewFromFile(source));
            using var image = cover.Interpretation == NetVips.Enums.Interpretation.Cmyk
                ? cover.ThumbnailImage(MaxThumbnailHeight, height: height, size: NetVips.Enums.Size.Both, noRotate: true)
                : NetVips.Image.Thumbnail(source, MaxThumbnailHeight, height: height, size: NetVips.Enums.Size.Both, noRotate: true);

            if (Path.GetExtension(destination).Equals(".jpg", StringComparison.OrdinalIgnoreCase) || Path.GetExtension(destination).Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
            {
                image.Jpegsave(destination, q: CoverJpegQuality, keep: NetVips.Enums.ForeignKeep.None);
            }
            else
            {
                image.WriteToFile(destination, new NetVips.VOption { { "keep", NetVips.Enums.ForeignKeep.None } });
            }
        }

        internal SemaphoreSlim LargeImageGate { get; } = new(1, 1);

        internal bool Available { get; set; }

        internal bool IsPageLoader(string loader)
        {
            return loader != null && PageLoaders.ContainsKey(loader);
        }

        internal NetVips.Image OpenPage(byte[] bytes)
        {
            return WithoutCmykProfile(NetVips.Image.NewFromBuffer(bytes));
        }

        private ComicPageSampleModel ReadPage(MemoryStream buffer)
        {
            var bytes = buffer.TryGetBuffer(out var segment) && segment.Offset == 0 && segment.Count == segment.Array.Length ? segment.Array : buffer.ToArray();

            if (!Available)
            {
                return ReadHeader(bytes, null);
            }

            var loader = NetVips.Image.FindLoadBuffer(bytes);

            var headerPixels = 0L;

            if (loader == "VipsForeignLoadWebpBuffer" && ComicImageHeader.TryReadSize(bytes, out var webpWidth, out var webpHeight, out _))
            {
                headerPixels = (long)webpWidth * webpHeight;

                if (headerPixels > ComicImageReader.MaxImagePixels)
                {
                    return new ComicPageSampleModel { Width = webpWidth, Height = webpHeight, ImageFormat = PageLoaders[loader], ColorProfile = ComicColorProfile.Unknown };
                }
            }

            return headerPixels > MaxParallelImagePixels ? Gated(() => ReadPage(bytes, loader, true)) : ReadPage(bytes, loader, false);
        }

        private ComicPageSampleModel ReadPage(byte[] bytes, string loader, bool gated)
        {
            var page = IsPageLoader(loader) ? OpenPage(bytes) : null;

            if (page != null && loader == "VipsForeignLoadHeifBuffer" && !(page.Contains("heif-compression") && page.Get("heif-compression") as string == "av1"))
            {
                page.Dispose();
                page = null;
            }

            if (page == null)
            {
                return ReadHeader(bytes, loader);
            }

            using (page)
            {
                var width = page.Width;
                var height = page.Height;
                var format = PageLoaders[loader];
                var quality = format == "JPEG" ? ComicJpegQuality.Read(bytes) : null;

                if ((long)width * height > ComicImageReader.MaxImagePixels)
                {
                    return new ComicPageSampleModel { Width = width, Height = height, ImageFormat = format, ColorProfile = ComicColorProfile.Unknown, JpegQuality = quality };
                }

                var (rgba, thumbnailWidth, thumbnailHeight) = gated || (long)width * height <= MaxParallelImagePixels ? Thumbnail(bytes, page, loader) : Gated(() => Thumbnail(bytes, page, loader));
                var columns = GetContentColumns(rgba, thumbnailWidth, thumbnailHeight);

                return new ComicPageSampleModel
                {
                    Width = width,
                    Height = height,
                    ImageFormat = format,
                    ColorProfile = ComicPageColor.Classify(rgba, thumbnailWidth, thumbnailHeight),
                    JpegQuality = quality,
                    TopEdge = GetEdge(rgba, thumbnailWidth, 0, columns),
                    BottomEdge = GetEdge(rgba, thumbnailWidth, thumbnailHeight - 1, columns)
                };
            }
        }

        private ComicPageSampleModel ReadHeader(byte[] bytes, string loader)
        {
            if (!ComicImageHeader.TryReadSize(bytes, out var width, out var height, out var format))
            {
                throw new NotSupportedException($"Unsupported page format {loader ?? "unknown"}");
            }

            return new ComicPageSampleModel
            {
                Width = width,
                Height = height,
                ImageFormat = format,
                ColorProfile = ComicColorProfile.Unknown,
                JpegQuality = format == "JPEG" ? ComicJpegQuality.Read(bytes) : null
            };
        }

        private ThumbnailData Thumbnail(byte[] bytes, NetVips.Image page, string loader)
        {
            using var thumbnail = page.Interpretation == NetVips.Enums.Interpretation.Cmyk
                ? page.ThumbnailImage(ThumbnailWidth, height: MaxThumbnailHeight, size: NetVips.Enums.Size.Down, noRotate: true)
                : NetVips.Image.ThumbnailBuffer(bytes, ThumbnailWidth, height: MaxThumbnailHeight, size: NetVips.Enums.Size.Down, noRotate: true, optionString: loader == "VipsForeignLoadPngBuffer" ? "fail_on=truncated" : "");
            using var srgb = thumbnail.Colourspace(NetVips.Enums.Interpretation.Srgb);
            using var bytesPerBand = srgb.Cast(NetVips.Enums.BandFormat.Uchar);
            using var rgba = bytesPerBand.Bands >= 4 ? bytesPerBand.ExtractBand(0, 4) : bytesPerBand.Bandjoin(255);

            return new ThumbnailData(rgba.WriteToMemory<byte>(), rgba.Width, rgba.Height);
        }

        private T Gated<T>(Func<T> read)
        {
            LargeImageGate.Wait();

            try
            {
                return read();
            }
            finally
            {
                LargeImageGate.Release();
            }
        }

        private NetVips.Image WithoutCmykProfile(NetVips.Image image)
        {
            if (image.Interpretation != NetVips.Enums.Interpretation.Cmyk || !image.Contains("icc-profile-data"))
            {
                return image;
            }

            using (image)
            {
                return image.Mutate(mutable => mutable.Remove("icc-profile-data"));
            }
        }

        private byte[] GetEdge(byte[] rgba, int width, int y, EdgeColumns columns)
        {
            var edge = new byte[ComicPageLayout.EdgeSamples];

            for (var i = 0; i < edge.Length; i++)
            {
                edge[i] = GetLuma(rgba, width, columns.Left + (i * (columns.Right - columns.Left) / edge.Length), y);
            }

            return edge;
        }

        private EdgeColumns GetContentColumns(byte[] rgba, int width, int height)
        {
            var full = new EdgeColumns(0, width);
            var corner = GetLuma(rgba, width, 0, 0);

            if (corner > DarkBarLuma)
            {
                return full;
            }

            var left = 0;

            while (left < width && IsBar(rgba, width, height, left, corner))
            {
                left++;
            }

            var right = width;

            while (right > left && IsBar(rgba, width, height, right - 1, corner))
            {
                right--;
            }

            var minimum = width / MinimumBarShare;

            if (left < minimum || width - right < minimum || right - left <= 2)
            {
                return full;
            }

            return new EdgeColumns(left + 1, right - 1);
        }

        private bool IsBar(byte[] rgba, int width, int height, int x, byte corner)
        {
            return Math.Abs(GetLuma(rgba, width, x, 0) - corner) <= BarLumaTolerance &&
                   Math.Abs(GetLuma(rgba, width, x, height - 1) - corner) <= BarLumaTolerance;
        }

        private byte GetLuma(byte[] rgba, int width, int x, int y)
        {
            var pixel = ((y * width) + x) * 4;

            return (byte)(((rgba[pixel] * 299) + (rgba[pixel + 1] * 587) + (rgba[pixel + 2] * 114)) / 1000);
        }

        private sealed record ThumbnailData(byte[] Rgba, int Width, int Height);

        private sealed record EdgeColumns(int Left, int Right);
    }
}
