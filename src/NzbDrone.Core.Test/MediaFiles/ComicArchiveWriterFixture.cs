using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicArchiveWriterFixture : ComicArchiveFixtureBase<ComicArchiveWriter>
    {
        [Test]
        public void should_replace_duplicate_comic_info_entries_of_same_name()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".cbz",
                ("ComicInfo.xml", "<ComicInfo><Series>Stale</Series></ComicInfo>"),
                ("ComicInfo.xml", "<ComicInfo><Series>Stale</Series></ComicInfo>"),
                ("001.jpg", "page"));

            Subject.WriteMetadata(path, new ComicInfoModel { Series = "Fresh" }, null);

            using var archive = ZipFile.OpenRead(path);
            archive.Entries.Should().ContainSingle(e => e.FullName == "ComicInfo.xml");
            archive.Entries.Should().ContainSingle(e => e.FullName == "001.jpg");
            using var reader = new StreamReader(archive.Entries.Single(e => e.FullName == "ComicInfo.xml").Open());
            reader.ReadToEnd().Should().Contain("Fresh");
        }

        [Test]
        public void should_keep_archive_comment_when_writing_tags()
        {
            var path = TestArchives.SetComment(GivenZip(".cbz", ("001.jpg", "page")), "{\"ComicBookInfo/1.0\": {\"series\": \"Kept\"}}");

            Subject.WriteMetadata(path, new ComicInfoModel { Series = "Fresh" }, null);

            using var archive = ZipFile.OpenRead(path);
            archive.Comment.Should().Be("{\"ComicBookInfo/1.0\": {\"series\": \"Kept\"}}");
        }

        [Test]
        public void should_keep_archive_comment_when_rewriting_duplicate_entries()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".cbz",
                ("ComicInfo.xml", "<ComicInfo><Series>Stale</Series></ComicInfo>"),
                ("ComicInfo.xml", "<ComicInfo><Series>Stale</Series></ComicInfo>"),
                ("001.jpg", "page"));
            TestArchives.SetComment(path, "Scanned by Kept");

            Subject.WriteMetadata(path, new ComicInfoModel { Series = "Fresh" }, null);

            using var archive = ZipFile.OpenRead(path);
            archive.Comment.Should().Be("Scanned by Kept");
        }

        [TestCase(".cbz")]
        [TestCase(".cbr")]
        [TestCase(".zip")]
        public void should_write_to_zip_container_whatever_its_extension(string extension)
        {
            var path = GivenZip(extension, ("001.jpg", "page"));

            Subject.CanWrite(path).Should().BeTrue();
        }

        [Test]
        public void should_not_write_to_rar_named_cbz()
        {
            var path = TestArchives.CreateWithHeader(GetTempFilePath() + ".cbz", TestArchives.RarHeader);

            Subject.CanWrite(path).Should().BeFalse();
        }

        [Test]
        public void should_not_write_to_7z_named_cbz()
        {
            var path = TestArchives.CreateWithHeader(GetTempFilePath() + ".cbz", TestArchives.SevenZipHeader);

            Subject.CanWrite(path).Should().BeFalse();
        }

        [Test]
        public void should_not_write_to_epub()
        {
            var path = GivenZip(".epub", ("mimetype", "application/epub+zip"), ("META-INF/container.xml", "<container/>"));

            Subject.CanWrite(path).Should().BeFalse();
        }

        [Test]
        public void should_not_write_to_missing_file()
        {
            Subject.CanWrite(GetTempFilePath() + ".cbz").Should().BeFalse();
        }

        [Test]
        public void should_keep_partial_file_name_within_file_name_limit()
        {
            var path = Path.Combine(TempFolder, new string('a', 240) + ".cbz");

            var partial = ComicArchiveEntries.GetPartialPath(path);

            Path.GetDirectoryName(partial).Should().Be(TempFolder);
            Path.GetFileName(partial).GetByteCount().Should().BeLessThanOrEqualTo(LongPathSupport.MaxFileNameLength);
            partial.Should().MatchRegex(@"\.[0-9a-f]{32}\.partial$");
        }

        [Test]
        public void should_write_comic_info_to_archive_with_long_name()
        {
            var path = TestArchives.CreateZip(Path.Combine(TempFolder, new string('a', 232) + ".cbz"), ("001.jpg", "page"));

            Subject.WriteMetadata(path, new ComicInfoModel { Series = "Fresh" }, null);

            using var zip = ZipFile.OpenRead(path);
            zip.GetEntry("ComicInfo.xml").Should().NotBeNull();
        }

        [Test]
        public void should_replace_every_copy_of_comic_info()
        {
            var path = GivenZip(".cbz",
                ("Chapter 1/ComicInfo.xml", "<ComicInfo><Series>Stale</Series></ComicInfo>"),
                ("ComicInfo.xml", "<ComicInfo><Series>Stale</Series></ComicInfo>"),
                ("comicinfo.xml", "<ComicInfo><Series>Stale</Series></ComicInfo>"),
                ("001.jpg", "page"));

            Subject.WriteMetadata(path, new ComicInfoModel { Series = "Fresh" }, null);

            using var archive = ZipFile.OpenRead(path);
            archive.Entries.Should().ContainSingle(e => e.Name.Equals("ComicInfo.xml", StringComparison.OrdinalIgnoreCase))
                .Which.FullName.Should().Be("ComicInfo.xml");
            archive.Entries.Should().Contain(e => e.FullName == "001.jpg");
        }

        [Test]
        public void should_write_and_read_tags_of_comic_folder()
        {
            GivenRealParsers();
            var folder = GivenComicFolder();
            File.WriteAllText(Path.Combine(folder, "comicinfo.xml"), "<ComicInfo><Series>Stale</Series></ComicInfo>");

            Subject.CanWrite(folder).Should().BeTrue();

            Subject.WriteMetadata(folder, new ComicInfoModel { Series = "Fresh" }, null);

            MetadataReader.ExtractComicInfo(folder).Series.Should().Be("Fresh");
            Directory.GetFiles(folder).Select(Path.GetFileName).Should().BeEquivalentTo("001.jpg", "ComicInfo.xml");
        }

        [Test]
        [Platform(Exclude = "Win")]
        public void should_replace_hardlinked_comic_info_instead_of_editing_it()
        {
            GivenRealParsers();
            var folder = GivenComicFolder();
            var seeding = Path.Combine(TempFolder, "seeding-ComicInfo.xml");
            File.WriteAllText(seeding, "<ComicInfo><Series>Seeding</Series></ComicInfo>");
            link(seeding, Path.Combine(folder, "ComicInfo.xml")).Should().Be(0);

            Subject.WriteMetadata(folder, new ComicInfoModel { Series = "Fresh" }, null);

            File.ReadAllText(seeding).Should().Contain("Seeding");
            MetadataReader.ExtractComicInfo(folder).Series.Should().Be("Fresh");
        }

        [Test]
        [Platform(Exclude = "Win")]
        public void should_replace_hardlinked_archive_instead_of_editing_it()
        {
            var seeding = GivenZip(".cbz", ("001.jpg", "page"));
            var path = Path.Combine(TempFolder, "Series v01.cbz");
            link(seeding, path).Should().Be(0);
            var seedingBytes = File.ReadAllBytes(seeding);

            Subject.WriteMetadata(path, new ComicInfoModel { Series = "Fresh" }, null);

            File.ReadAllBytes(seeding).Should().Equal(seedingBytes);

            using var archive = ZipFile.OpenRead(path);
            archive.Entries.Should().Contain(e => e.FullName == "ComicInfo.xml");
            archive.Entries.Should().Contain(e => e.FullName == "001.jpg");
        }

        [Test]
        public void should_leave_archive_and_no_partial_when_write_fails()
        {
            var path = GetTempFilePath() + ".cbz";
            var broken = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x00, 0x01, 0x02 };
            File.WriteAllBytes(path, broken);

            Assert.Throws<InvalidDataException>(() => Subject.WriteMetadata(path, new ComicInfoModel { Series = "Fresh" }, null));

            File.ReadAllBytes(path).Should().Equal(broken);
            Directory.GetFiles(Path.GetDirectoryName(path), "*.partial").Should().BeEmpty();
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_apply_configured_permissions_to_replaced_archive()
        {
            var path = GivenZip(".cbz", ("001.jpg", "page"));

            Subject.WriteMetadata(path, new ComicInfoModel { Series = "Fresh" }, null);

            Mocker.GetMock<IMediaFileAttributeService>()
                  .Verify(v => v.SetFilePermissions(It.Is<string>(p => p.StartsWith(path + ".") && p.EndsWith(".partial"))), Times.Once());
        }

        [DllImport("libc", SetLastError = true)]
        private static extern int link(string oldpath, string newpath);
    }
}
