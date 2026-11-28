using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MediaFixtureStoreFixture : TestBase
    {
        private string _root;
        private static readonly byte[] Content = Encoding.UTF8.GetBytes("fixture bytes");
        private static readonly string[] Files = { "Webtoon/chapter.cbz" };

        [SetUp]
        public void Setup()
        {
            _root = TempFolder;
            Directory.CreateDirectory(Path.Combine(_root, "Webtoon"));
        }

        [TestCase("fixture bytes")]
        [TestCase("updated local media")]
        public async Task should_use_existing_files_without_downloading(string content)
        {
            var path = Path.Combine(_root, Files[0]);
            await File.WriteAllTextAsync(path, content);
            var downloads = 0;

            await MediaFixtureStore.EnsureAvailable(_root, Files, () =>
            {
                downloads++;
                return Task.FromResult(CreateRelease((Files[0], Content)));
            });

            downloads.Should().Be(0);
            (await File.ReadAllTextAsync(path)).Should().Be(content);
        }

        [Test]
        public async Task should_download_missing_files_only_once()
        {
            var downloads = 0;
            Task<Stream> Download()
            {
                downloads++;
                return Task.FromResult(CreateRelease((Files[0], Content)));
            }

            await MediaFixtureStore.EnsureAvailable(_root, Files, Download);
            await MediaFixtureStore.EnsureAvailable(_root, Files, Download);

            downloads.Should().Be(1);
            (await File.ReadAllBytesAsync(Path.Combine(_root, Files[0]))).Should().Equal(Content);
        }

        [Test]
        public async Task should_not_download_again_after_release_lacked_missing_files()
        {
            var downloads = 0;
            Task<Stream> Download()
            {
                downloads++;
                return Task.FromResult(CreateRelease(("Webtoon/other.cbz", Content)));
            }

            Func<Task> first = () => MediaFixtureStore.EnsureAvailable(_root, Files, Download);
            Func<Task> second = () => MediaFixtureStore.EnsureAvailable(_root, Files, Download);

            await first.Should().ThrowAsync<InvalidDataException>().WithMessage("*Webtoon/chapter.cbz*");
            await second.Should().ThrowAsync<InvalidDataException>().WithMessage("*Webtoon/chapter.cbz*");
            downloads.Should().Be(1);
        }

        [Test]
        public async Task should_fail_without_downloading_when_local_media_is_incomplete()
        {
            var path = Path.Combine(_root, Files[0]);
            await File.WriteAllTextAsync(path, "local edit");
            var required = new[] { Files[0], "Webtoon/second.cbz" };
            var downloads = 0;

            Func<Task> act = () => MediaFixtureStore.EnsureAvailable(_root, required, () =>
            {
                downloads++;
                return Task.FromResult(CreateRelease((required[0], Content), (required[1], Content)));
            });

            await act.Should().ThrowAsync<InvalidDataException>().WithMessage("*Webtoon/second.cbz*");
            downloads.Should().Be(0);
            (await File.ReadAllTextAsync(path)).Should().Be("local edit");
        }

        [Test]
        public async Task should_install_folder_media_and_exclude_unrelated_reports()
        {
            var required = new[] { "ArchiveFormats/folder" };
            var entries = new[] { ("ArchiveFormats/folder/001.png", Content), ("Reports/private.json", Content) };

            await MediaFixtureStore.EnsureAvailable(_root, required, () => Task.FromResult(CreateRelease(entries)));

            (await File.ReadAllBytesAsync(Path.Combine(_root, required[0], "001.png"))).Should().Equal(Content);
            Directory.Exists(Path.Combine(_root, "Reports")).Should().BeFalse();
        }

        [TestCase("another.cbz")]
        [TestCase("../escape.cbz")]
        [TestCase("C:/escape.cbz")]
        [TestCase("Webtoon\\..\\escape.cbz")]
        public async Task should_install_nothing_when_release_is_invalid(string entry)
        {
            var required = new[] { Files[0], "missing.cbz" };

            Func<Task> act = () => MediaFixtureStore.EnsureAvailable(_root, required, () => Task.FromResult(CreateRelease((entry, Content))));

            await act.Should().ThrowAsync<InvalidDataException>();
            File.Exists(Path.Combine(_root, Files[0])).Should().BeFalse();
            File.Exists(Path.Combine(_root, "missing.cbz")).Should().BeFalse();
        }

        private static Stream CreateRelease(params (string Name, byte[] Content)[] entries)
        {
            var stream = new MemoryStream();

            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                foreach (var item in entries)
                {
                    using var entry = zip.CreateEntry(item.Name).Open();
                    entry.Write(item.Content);
                }
            }

            stream.Position = 0;
            return stream;
        }
    }
}
