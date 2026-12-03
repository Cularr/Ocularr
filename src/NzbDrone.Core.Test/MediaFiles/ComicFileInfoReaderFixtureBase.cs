using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace NzbDrone.Core.Test.MediaFiles
{
    public abstract class ComicFileInfoReaderFixtureBase : CoreTest<ComicFileInfoReader>
    {
        protected const string ArchivePath = "/media/manga/chapter.cbz";

        private readonly Dictionary<string, Func<MemoryStream>> _entries = new();

        [SetUp]
        public void Setup()
        {
            Mocker.GivenComicInfoReaders();

            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.FileExists(ArchivePath))
                .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.FolderExists(ArchivePath))
                .Returns(false);

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns([]);

            _entries.Clear();

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ReadEntries(ArchivePath, It.IsAny<IReadOnlyCollection<string>>()))
                .Returns((string path, IReadOnlyCollection<string> names) => ReadEntries(names));
        }

        protected void GivenEntry(string name, Func<MemoryStream> open)
        {
            _entries[name] = open;
        }

        private IEnumerable<ComicArchiveData> ReadEntries(IReadOnlyCollection<string> names)
        {
            foreach (var name in names.Where(_entries.ContainsKey))
            {
                MemoryStream data = null;

                try
                {
                    data = _entries[name]();
                }
                catch (InvalidOperationException)
                {
                }

                if (data != null)
                {
                    yield return new ComicArchiveData(name, data);
                }
            }
        }

        protected static void WriteEntry(ZipArchive archive, string name, string content, CompressionLevel level = CompressionLevel.Optimal)
        {
            using var writer = new StreamWriter(archive.CreateEntry(name, level).Open());
            writer.Write(content);
        }

        protected void GivenArchivePages(params byte[][] pages)
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            var entries = pages.Select((_, i) => $"page{i:000}.png").ToList();

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(entries);

            for (var i = 0; i < pages.Length; i++)
            {
                var bytes = pages[i];
                GivenEntry(entries[i], () => new MemoryStream(bytes));
            }
        }

        protected static byte[][] SliceStrip(int width, params int[] heights)
        {
            using var strip = new Image<Rgb24>(width, heights.Sum());
            strip.ProcessPixelRows(accessor =>
            {
                for (var y = 0; y < accessor.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);

                    for (var x = 0; x < row.Length; x++)
                    {
                        var shade = (byte)(x * 255 / width);
                        row[x] = new Rgb24(shade, shade, (byte)((y / 8) % 256));
                    }
                }
            });

            var top = 0;
            return heights.Select(height =>
            {
                using var page = strip.Clone(c => c.Crop(new Rectangle(0, top, width, height)));
                top += height;
                using var ms = new MemoryStream();
                page.SaveAsPng(ms);
                return ms.ToArray();
            }).ToArray();
        }

        protected static byte[] CreatePageBytes(int width, int height, bool mirrored)
        {
            using var image = new Image<Rgb24>(width, height);
            image.ProcessPixelRows(accessor =>
            {
                for (var y = 0; y < accessor.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);

                    for (var x = 0; x < row.Length; x++)
                    {
                        var shade = (byte)(x * 255 / width);
                        row[x] = new Rgb24(mirrored ? (byte)(255 - shade) : shade, 0, 0);
                    }
                }
            });

            using var ms = new MemoryStream();
            image.SaveAsPng(ms);
            return ms.ToArray();
        }

        protected static byte[] CreateGrayscaleJpegBytes(int width = 100, int height = 100)
        {
            using var image = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.L8>(width, height);
            using var ms = new MemoryStream();
            image.SaveAsJpeg(ms, new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { ColorType = SixLabors.ImageSharp.Formats.Jpeg.JpegEncodingColor.Luminance });
            return ms.ToArray();
        }

        protected static byte[] CreateColorJpegBytes(int width = 100, int height = 100)
        {
            using var image = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgb24>(width, height, new SixLabors.ImageSharp.PixelFormats.Rgb24(220, 40, 80));
            using var ms = new MemoryStream();
            image.SaveAsJpeg(ms);
            return ms.ToArray();
        }

        protected static byte[] CreateColorPngBytes(int width = 100, int height = 100)
        {
            using var image = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgb24>(width, height, new SixLabors.ImageSharp.PixelFormats.Rgb24(220, 40, 80));
            using var ms = new MemoryStream();
            image.SaveAsPng(ms);
            return ms.ToArray();
        }
    }
}
