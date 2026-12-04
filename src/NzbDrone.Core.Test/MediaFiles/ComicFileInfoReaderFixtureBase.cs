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
            return heights.Select((_, i) => MediaFixtureStore.ReadPage($"Webtoon/Pages/strip_{width}_{string.Join("-", heights)}_{i:00}.png")).ToArray();
        }

        protected static byte[] CreatePageBytes(int width, int height, bool mirrored)
        {
            return MediaFixtureStore.ReadPage($"Webtoon/Pages/gradient_{width}x{height}{(mirrored ? "_mirrored" : "")}.png");
        }

        protected static byte[] CreateGrayscaleJpegBytes(int width = 100, int height = 100)
        {
            return MediaFixtureStore.ReadPage($"ImageFormats/Pages/luminance_{width}x{height}.jpg");
        }

        protected static byte[] CreateColorJpegBytes(int width = 100, int height = 100)
        {
            return MediaFixtureStore.ReadPage($"ImageFormats/Pages/rgb_220-40-80_{width}x{height}.jpg");
        }

        protected static byte[] CreateColorPngBytes(int width = 100, int height = 100)
        {
            return MediaFixtureStore.ReadPage($"ImageFormats/Pages/rgb_220-40-80_{width}x{height}.png");
        }
    }
}
