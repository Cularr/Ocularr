using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public partial class ArchivePackExtractorFixture : CoreTest<ArchivePackExtractor>
    {
        private string _downloads;
        private string _temp;

        [SetUp]
        public void Setup()
        {
            _downloads = Path.Combine(TempFolder, "downloads");
            _temp = Path.Combine(TempFolder, "app", "temp");
            Directory.CreateDirectory(_downloads);
            Directory.CreateDirectory(_temp);

            Mocker.GetMock<IAppFolderInfo>().SetupGet(s => s.TempFolder).Returns(_temp);

            var disk = Mocker.GetMock<IDiskProvider>();
            disk.Setup(s => s.CreateFolder(It.IsAny<string>())).Callback<string>(p => Directory.CreateDirectory(p));
            disk.Setup(s => s.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            disk.Setup(s => s.DeleteFolder(It.IsAny<string>(), It.IsAny<bool>())).Callback<string, bool>(Directory.Delete);
            disk.Setup(s => s.GetAvailableSpace(It.IsAny<string>())).Returns((long?)null);
            disk.Setup(s => s.FileExists(It.IsAny<string>())).Returns<string>(File.Exists);
            disk.Setup(s => s.EnsureFolder(It.IsAny<string>())).Callback<string>(p => Directory.CreateDirectory(p));
            disk.Setup(s => s.GetFileSize(It.IsAny<string>())).Returns<string>(p => new FileInfo(p).Length);
        }

        private string DownloadPath(string name) => Path.Combine(_downloads, name);

        private string GivenPack(params string[] names)
        {
            return TestArchives.CreateZip(DownloadPath("pack.zip"), CompressionLevel.NoCompression, names.Select(n => (n, TestArchives.Cbz(n))).ToArray());
        }

        private void AssertFailedCleanly(ArchivePackExtraction extraction)
        {
            ExceptionVerification.IgnoreWarns();
            extraction.Success.Should().BeFalse();
            extraction.Error.Should().NotBeNullOrWhiteSpace();
            extraction.Files.Should().BeEmpty();
            Directory.Exists(extraction.StagingFolder).Should().BeFalse();
            Directory.GetFiles(TempFolder, "evil*", SearchOption.AllDirectories).Should().BeEmpty();
        }

        private void GivenRealFiles()
        {
            var disk = Mocker.GetMock<IDiskProvider>();
            disk.Setup(s => s.GetFileSize(It.IsAny<string>())).Returns<string>(p => new FileInfo(p).Length);
            disk.Setup(s => s.FileGetLastWrite(It.IsAny<string>())).Returns<string>(File.GetLastWriteTimeUtc);
            disk.Setup(s => s.GetFiles(It.IsAny<string>(), It.IsAny<bool>())).Returns<string, bool>((p, r) => Directory.GetFiles(p, "*", r ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly));
        }

        [Test]
        public void should_reuse_review_extraction_of_same_pack()
        {
            GivenRealFiles();
            var path = GivenPack("Series v01.cbz", "Series v02.cbz");

            var first = Subject.ExtractForReview(path);
            File.Delete(first.Files.First());
            var second = Subject.ExtractForReview(path);

            first.Success.Should().BeTrue();
            second.StagingFolder.Should().Be(first.StagingFolder);
            second.Files.Should().HaveCount(1);
        }

        [Test]
        public void should_remove_review_folder_once_all_comics_are_imported()
        {
            GivenRealFiles();
            var extraction = Subject.ExtractForReview(GivenPack("Series v01.cbz", "Series v02.cbz"));

            File.Delete(extraction.Files[0]);
            Subject.CleanupReviews(extraction.Files);
            Directory.Exists(extraction.StagingFolder).Should().BeTrue();

            File.Delete(extraction.Files[1]);
            Subject.CleanupReviews(extraction.Files);
            Directory.Exists(extraction.StagingFolder).Should().BeFalse();
        }

        [Test]
        public void should_not_remove_unrelated_folders_when_cleaning_reviews()
        {
            GivenRealFiles();
            var other = Path.Combine(_temp, ArchivePackExtractor.StagingRoot, "auto");
            Directory.CreateDirectory(other);

            Subject.CleanupReviews(new[] { Path.Combine(other, "Series v01.cbz"), Path.Combine(_downloads, "Series v01.cbz") });

            Directory.Exists(other).Should().BeTrue();
            Directory.Exists(_downloads).Should().BeTrue();
        }

        [Test]
        public void should_detect_archive_of_comics_as_pack()
        {
            Subject.IsPack(GivenPack("Series v01.cbz", "Series v02.cbz")).Should().BeTrue();
        }

        [Test]
        public void should_not_detect_comic_archive_as_pack()
        {
            var path = TestArchives.CreateZip(DownloadPath("Series v01.cbz"), ("001.jpg", "page"), ("ComicInfo.xml", "<ComicInfo/>"));

            Subject.IsPack(path).Should().BeFalse();
        }

        [Test]
        public void should_not_detect_archive_with_pages_and_comics_as_pack()
        {
            var path = TestArchives.CreateZip(DownloadPath("Series v01.cbz"), ("001.jpg", "page"), ("bonus.cbz", "comic"));

            Subject.IsPack(path).Should().BeFalse();
        }

        [Test]
        public void should_detect_pack_with_cover_image()
        {
            var path = TestArchives.CreateZip(DownloadPath("pack.zip"), ("cover.jpg", "page"), ("Series v01.cbz", "comic"), ("Series v02.cbz", "comic"));

            Subject.IsPack(path).Should().BeTrue();
        }

        [Test]
        public void should_detect_pack_with_cover_per_comic()
        {
            var path = TestArchives.CreateZip(DownloadPath("Saga 001-003.zip"), ("Saga 001.cbz", "comic"), ("Saga 002.cbz", "comic"), ("Saga 003.cbz", "comic"), ("cover-1.jpg", "page"), ("cover-2.jpg", "page"), ("cover-3.jpg", "page"));

            Subject.IsPack(path).Should().BeTrue();
        }

        [Test]
        public void should_not_detect_comic_with_bonus_comics_as_pack()
        {
            var entries = Enumerable.Range(1, 20).Select(n => ($"{n:000}.jpg", "page")).Append(("bonus1.cbz", "comic")).Append(("bonus2.cbz", "comic")).ToArray();
            var path = TestArchives.CreateZip(DownloadPath("Series v01.cbz"), entries);

            Subject.IsPack(path).Should().BeFalse();
        }

        [Test]
        public void should_not_detect_non_archive_as_pack()
        {
            var path = DownloadPath("pack.zip");
            File.WriteAllText(path, "Series v01.cbz");

            Subject.IsPack(path).Should().BeFalse();
        }

        [Test]
        public void should_extract_comics_keeping_folders_and_skipping_other_files()
        {
            var two = TestArchives.Cbz("two");
            var path = TestArchives.CreateZip(
                DownloadPath("pack.zip"),
                CompressionLevel.Optimal,
                ("Volume 1/Series c001.cbz", TestArchives.Cbz("one")),
                ("Series c002.cbz", two),
                ("readme.txt", Encoding.UTF8.GetBytes("text")),
                ("setup.exe", Encoding.UTF8.GetBytes("exe")));

            var extraction = Subject.Extract(path);

            extraction.Success.Should().BeTrue(extraction.Error);
            extraction.Files.Select(f => Path.GetRelativePath(extraction.StagingFolder, f).Replace('\\', '/'))
                      .Should().BeEquivalentTo("Volume 1/Series c001.cbz", "Series c002.cbz");
            File.ReadAllBytes(extraction.Files.Single(f => f.EndsWith("c002.cbz"))).Should().Equal(two);
            extraction.StagingFolder.Should().StartWith(_temp);
            File.Exists(path).Should().BeTrue();
        }

        [Test]
        public void should_extract_solid_7z_pack()
        {
            var path = DownloadPath("pack.7z");
            File.Copy(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Archives", "pack.7z"), path);

            Subject.IsPack(path).Should().BeTrue();

            var extraction = Subject.Extract(path);

            extraction.Success.Should().BeTrue(extraction.Error);
            extraction.Files.Select(Path.GetFileName).Should().BeEquivalentTo("Series Title v01.cbz", "Series Title v02.cbz");
        }

        [TestCase("../evil.cbz")]
        [TestCase("..\\evil.cbz")]
        [TestCase("Volume 1/../../evil.cbz")]
        [TestCase("Volume 1\\..\\..\\evil.cbz")]
        [TestCase("/tmp/evil.cbz")]
        [TestCase("\\evil.cbz")]
        [TestCase("C:\\evil.cbz")]
        [TestCase("C:evil.cbz")]
        [TestCase("./../evil.cbz")]
        [TestCase("evil.cbz:stream")]
        [TestCase("evil\u0001.cbz")]
        [TestCase(" . /evil.cbz")]
        public void should_reject_pack_with_unsafe_entry_path(string name)
        {
            var path = GivenPack("Series v01.cbz", name);

            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_reject_tar_pack_with_unsafe_entry_path()
        {
            var path = TestArchives.CreateTar(DownloadPath("pack.tar"), ("../evil.cbz", TestArchives.Cbz("x"), '0', null));

            AssertFailedCleanly(Subject.Extract(path));
        }

        [TestCase('2')]
        [TestCase('1')]
        public void should_reject_tar_pack_with_links(char type)
        {
            var path = TestArchives.CreateTar(
                DownloadPath("pack.tar"),
                ("Series v01.cbz", TestArchives.Cbz("x"), '0', null),
                ("evil.cbz", new byte[0], type, "/etc/passwd"));

            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_reject_pack_exceeding_size_limit_by_actual_bytes()
        {
            Subject.Limits.MaxTotalBytes = 1024 * 1024;
            var path = TestArchives.CreateZip(DownloadPath("pack.zip"), CompressionLevel.SmallestSize, ("evil.cbz", new byte[20 * 1024 * 1024]));

            new FileInfo(path).Length.Should().BeLessThan(1024 * 1024);
            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_reject_pack_exceeding_size_limit_across_entries()
        {
            Subject.Limits.MaxTotalBytes = 1024 * 1024;
            var path = TestArchives.CreateZip(
                DownloadPath("pack.zip"),
                CompressionLevel.SmallestSize,
                ("evil1.cbz", new byte[600 * 1024]),
                ("evil2.cbz", new byte[600 * 1024]));

            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_reject_pack_without_enough_free_space()
        {
            Subject.Limits.MinFreeSpaceBytes = 1000;
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetAvailableSpace(It.IsAny<string>())).Returns(1010L);

            AssertFailedCleanly(Subject.Extract(GivenPack("evil.cbz")));
        }

        [Test]
        public void should_reject_pack_with_too_many_entries()
        {
            Subject.Limits.MaxEntries = 3;

            AssertFailedCleanly(Subject.Extract(GivenPack("evil1.cbz", "evil2.cbz", "evil3.cbz", "evil4.cbz")));
        }

        [Test]
        public void should_reject_encrypted_pack()
        {
            var path = TestArchives.MarkZipEncrypted(GivenPack("evil.cbz"));

            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_reject_pack_with_duplicate_entries()
        {
            var path = TestArchives.CreateZip(
                DownloadPath("pack.zip"),
                CompressionLevel.NoCompression,
                ("evil.cbz", TestArchives.Cbz("one")),
                ("evil.cbz", TestArchives.Cbz("two")));

            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_reject_pack_without_comics()
        {
            var path = TestArchives.CreateZip(DownloadPath("pack.zip"), CompressionLevel.NoCompression, ("evil.txt", Encoding.UTF8.GetBytes("text")));

            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_fail_cleanly_on_corrupt_archive()
        {
            var path = GivenPack("evil1.cbz", "evil2.cbz");
            var bytes = File.ReadAllBytes(path);
            File.WriteAllBytes(path, bytes.Take(bytes.Length / 2).ToArray());

            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_remove_staging_folder_on_cleanup()
        {
            var extraction = Subject.Extract(GivenPack("Series v01.cbz"));

            Subject.Cleanup(extraction);

            Directory.Exists(extraction.StagingFolder).Should().BeFalse();
        }

        [TestCase("../../outside/")]
        [TestCase("/tmp/outside/")]
        public void should_reject_pack_with_unsafe_directory_entry(string name)
        {
            var path = TestArchives.CreateZip(
                DownloadPath("pack.zip"),
                CompressionLevel.NoCompression,
                ("Series v01.cbz", TestArchives.Cbz("one")),
                (name, new byte[0]));

            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_reject_zip_pack_with_symlink()
        {
            var path = DownloadPath("pack.zip");

            using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                using (var stream = archive.CreateEntry("Series v01.cbz").Open())
                {
                    stream.Write(TestArchives.Cbz("one"));
                }

                var link = archive.CreateEntry("evil.cbz");
                link.ExternalAttributes = unchecked((int)0xA1FF0000);

                using var writer = new StreamWriter(link.Open());
                writer.Write("/etc/passwd");
            }

            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_reject_pack_by_declared_size_before_unpacking()
        {
            var path = DownloadPath("pack.7z");
            File.Copy(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Archives", "pack.7z"), path);
            Subject.Limits.MaxTotalBytes = 10;

            AssertFailedCleanly(Subject.Extract(path));
        }

        [Test]
        public void should_not_detect_archive_with_too_many_entries_as_pack()
        {
            Subject.Limits.MaxEntries = 3;

            Subject.IsPack(GivenPack("evil1.cbz", "evil2.cbz", "evil3.cbz", "evil4.cbz")).Should().BeFalse();
        }

        [Test]
        public void should_count_skipped_entries_against_size_limit()
        {
            Subject.Limits.MaxTotalBytes = 1024 * 1024;
            var path = TestArchives.CreateZip(
                DownloadPath("pack.zip"),
                CompressionLevel.SmallestSize,
                ("padding.txt", new byte[20 * 1024 * 1024]),
                ("evil.cbz", TestArchives.Cbz("one")));

            AssertFailedCleanly(Subject.Extract(path));
        }
    }
}
