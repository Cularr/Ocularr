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
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicArchiveServiceFixture : CoreTest<ComicArchiveService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IComicInfoXmlWriter>(new ComicInfoXmlWriter());
            Mocker.SetConstant<IMetronInfoXmlWriter>(new MetronInfoXmlWriter());

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns((string path) => File.Exists(path));
        }

        private string GivenZip(string extension, params (string Name, string Content)[] entries)
        {
            return TestArchives.CreateZip(GetTempFilePath() + extension, entries);
        }

        [Test]
        public void should_list_unpadded_pages_in_natural_order()
        {
            var path = GivenZip(".cbz", ("p10.jpg", "page"), ("p2.jpg", "page"), ("p1.jpg", "page"));

            Subject.GetImageEntries(path).Should().Equal("p1.jpg", "p2.jpg", "p10.jpg");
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

            var partial = ComicArchiveService.GetPartialPath(path);

            Path.GetDirectoryName(partial).Should().Be(TempFolder);
            Path.GetFileName(partial).GetByteCount().Should().BeLessThanOrEqualTo(LongPathSupport.MaxFileNameLength);
            partial.Should().MatchRegex(@"\.[0-9a-f]{32}\.partial$");
        }

        [Test]
        public void should_write_comic_info_to_archive_with_long_name()
        {
            var path = TestArchives.CreateZip(Path.Combine(TempFolder, new string('a', 232) + ".cbz"), ("001.jpg", "page"));

            Subject.WriteComicInfo(path, new ComicInfoModel { Series = "Fresh" });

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

            Subject.WriteComicInfo(path, new ComicInfoModel { Series = "Fresh" });

            using var archive = ZipFile.OpenRead(path);
            archive.Entries.Should().ContainSingle(e => e.Name.Equals("ComicInfo.xml", StringComparison.OrdinalIgnoreCase))
                .Which.FullName.Should().Be("ComicInfo.xml");
            archive.Entries.Should().Contain(e => e.FullName == "001.jpg");
        }

        private string GivenComicFolder()
        {
            var folder = Path.Combine(TempFolder, "Series c001");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "001.jpg"), "page");

            return folder;
        }

        private void GivenRealParsers()
        {
            Mocker.SetConstant<IComicInfoXmlParser>(Mocker.Resolve<ComicInfoXmlParser>());
            Mocker.SetConstant<ICoMetXmlParser>(Mocker.Resolve<CoMetXmlParser>());
            Mocker.SetConstant<IMetronInfoXmlParser>(Mocker.Resolve<MetronInfoXmlParser>());

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(It.IsAny<string>(), It.IsAny<bool>())).Returns<string, bool>((p, r) => Directory.GetFiles(p, "*", r ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(It.IsAny<string>())).Returns<string>(File.OpenRead);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.WriteAllText(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>(File.WriteAllText);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>())).Callback<string, string, bool>(File.Move);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.DeleteFile(It.IsAny<string>())).Callback<string>(File.Delete);
        }

        [Test]
        public void should_write_and_read_tags_of_comic_folder()
        {
            GivenRealParsers();
            var folder = GivenComicFolder();
            File.WriteAllText(Path.Combine(folder, "comicinfo.xml"), "<ComicInfo><Series>Stale</Series></ComicInfo>");

            Subject.CanWrite(folder).Should().BeTrue();

            Subject.WriteComicInfo(folder, new ComicInfoModel { Series = "Fresh" });

            Subject.ExtractComicInfo(folder).Series.Should().Be("Fresh");
            Directory.GetFiles(folder).Select(Path.GetFileName).Should().BeEquivalentTo("001.jpg", "ComicInfo.xml");
        }

        [Test]
        public void should_extract_metadata_of_folder_regardless_of_file_name_case()
        {
            GivenRealParsers();
            var folder = GivenComicFolder();
            File.WriteAllText(Path.Combine(folder, "comicinfo.xml"), "<ComicInfo><Series>Lower</Series></ComicInfo>");
            File.WriteAllText(Path.Combine(folder, "metroninfo.xml"), "<MetronInfo><Number>7</Number></MetronInfo>");

            var metadata = Subject.ExtractMetadata(folder);

            metadata.ComicInfo.Series.Should().Be("Lower");
            metadata.MetronInfo.Number.Should().Be("7");
        }

        [Test]
        public void should_use_first_comicinfo_entry_of_archive()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("ComicInfo.xml", "<ComicInfo><Series>First</Series></ComicInfo>"), ("extra/ComicInfo.xml", "<ComicInfo><Series>Second</Series></ComicInfo>"), ("001.jpg", "page"));

            Subject.ExtractMetadata(path).ComicInfo.Series.Should().Be(Subject.ExtractComicInfo(path).Series);
        }

        [Test]
        public void should_fall_back_to_comet_of_archive()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("Captain Science 001/CoMet.xml", "<comet><series>Captain Science</series><issue>1</issue><writer>Joe Orlando</writer></comet>"), ("Captain Science 001/001.jpg", "page"));

            var metadata = Subject.ExtractMetadata(path);

            metadata.ComicInfo.Series.Should().Be("Captain Science");
            metadata.ComicInfo.Number.Should().Be("1");
            metadata.ComicInfo.Writer.Should().Be("Joe Orlando");
        }

        [Test]
        public void should_not_treat_comet_as_existing_comicinfo()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("CoMet.xml", "<comet><series>Captain Science</series></comet>"), ("001.jpg", "page"));
            var folder = GivenComicFolder();
            File.WriteAllText(Path.Combine(folder, "CoMet.xml"), "<comet><series>Captain Science</series></comet>");

            Subject.ExtractComicInfo(path).Should().BeNull();
            Subject.ExtractComicInfo(folder).Should().BeNull();
        }

        [Test]
        public void should_prefer_comicinfo_over_comet()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("comet.xml", "<comet><series>CoMet</series></comet>"), ("ComicInfo.xml", "<ComicInfo><Series>ComicInfo</Series></ComicInfo>"), ("001.jpg", "page"));

            Subject.ExtractMetadata(path).ComicInfo.Series.Should().Be("ComicInfo");
            Subject.ExtractComicInfo(path).Series.Should().Be("ComicInfo");
        }

        [Test]
        public void should_fall_back_to_comet_of_folder()
        {
            GivenRealParsers();
            var folder = GivenComicFolder();
            File.WriteAllText(Path.Combine(folder, "comet.xml"), "<comet><series>Captain Science</series></comet>");

            Subject.ExtractMetadata(folder).ComicInfo.Series.Should().Be("Captain Science");
        }

        [Test]
        public void should_copy_comet_when_converting()
        {
            var path = GivenZip(".cbz", ("comet.xml", "<comet><series>Captain Science</series></comet>"), ("001.jpg", "page"));

            using var buffer = new MemoryStream();

            using (var target = new ZipArchive(buffer, ZipArchiveMode.Create, true))
            {
                Subject.CopyToZip(path, target, long.MaxValue);
            }

            using var result = new ZipArchive(new MemoryStream(buffer.ToArray()));
            result.Entries.Select(e => e.FullName).Should().Contain("CoMet.xml");
        }

        [Test]
        public void should_prefer_root_comicinfo_over_nested_entry()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("old/ComicInfo.xml", "<ComicInfo><Series>Superman</Series></ComicInfo>"), ("old/MetronInfo.xml", "<MetronInfo><Number>2</Number></MetronInfo>"), ("ComicInfo.xml", "<ComicInfo><Series>Batman</Series></ComicInfo>"), ("MetronInfo.xml", "<MetronInfo><Number>1</Number></MetronInfo>"), ("001.jpg", "page"));

            var metadata = Subject.ExtractMetadata(path);

            metadata.ComicInfo.Series.Should().Be("Batman");
            metadata.MetronInfo.Number.Should().Be("1");
            Subject.ExtractComicInfo(path).Series.Should().Be("Batman");
            Subject.ExtractMetronInfo(path).Number.Should().Be("1");
        }

        [Test]
        public void should_read_nested_comicinfo_without_root_entry()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("old/ComicInfo.xml", "<ComicInfo><Series>Superman</Series></ComicInfo>"), ("001.jpg", "page"));

            Subject.ExtractMetadata(path).ComicInfo.Series.Should().Be("Superman");
            Subject.ExtractComicInfo(path).Series.Should().Be("Superman");
        }

        [Test]
        public void should_read_metron_info_of_comic_folder()
        {
            GivenRealParsers();
            var folder = GivenComicFolder();

            Subject.WriteMetronInfo(folder, new MetronInfoModel { Number = "7" });

            Subject.ExtractMetronInfo(folder).Number.Should().Be("7");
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

            Subject.WriteComicInfo(folder, new ComicInfoModel { Series = "Fresh" });

            File.ReadAllText(seeding).Should().Contain("Seeding");
            Subject.ExtractComicInfo(folder).Series.Should().Be("Fresh");
        }

        [Test]
        [Platform(Exclude = "Win")]
        public void should_replace_hardlinked_archive_instead_of_editing_it()
        {
            var seeding = GivenZip(".cbz", ("001.jpg", "page"));
            var path = Path.Combine(TempFolder, "Series v01.cbz");
            link(seeding, path).Should().Be(0);
            var seedingBytes = File.ReadAllBytes(seeding);

            Subject.WriteComicInfo(path, new ComicInfoModel { Series = "Fresh" });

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

            Assert.Throws<InvalidDataException>(() => Subject.WriteComicInfo(path, new ComicInfoModel { Series = "Fresh" }));

            File.ReadAllBytes(path).Should().Equal(broken);
            Directory.GetFiles(Path.GetDirectoryName(path), "*.partial").Should().BeEmpty();
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_report_intact_zip()
        {
            var path = GivenZip(".cbz", ("001.jpg", "page one"), ("002.jpg", "page two"));

            Subject.IsIntact(path).Should().BeTrue();
        }

        [Test]
        public void should_report_zip_with_flipped_byte_as_damaged()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".cbz", CompressionLevel.NoCompression, ("001.jpg", Enumerable.Repeat((byte)7, 4096).ToArray()));
            var bytes = File.ReadAllBytes(path);
            bytes[1000] ^= 0xFF;
            File.WriteAllBytes(path, bytes);

            Subject.IsIntact(path).Should().BeFalse();
        }

        [Test]
        public void should_report_truncated_zip_as_damaged()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".cbz", CompressionLevel.NoCompression, ("001.jpg", Enumerable.Repeat((byte)7, 4096).ToArray()));
            var bytes = File.ReadAllBytes(path);
            File.WriteAllBytes(path, bytes[..(bytes.Length / 2)]);

            Subject.IsIntact(path).Should().BeFalse();
        }

        [Test]
        public void should_report_empty_archive_file_as_damaged()
        {
            var path = GetTempFilePath() + ".cbz";
            File.WriteAllBytes(path, Array.Empty<byte>());

            Subject.IsIntact(path).Should().BeFalse();
        }

        [Test]
        public void should_apply_configured_permissions_to_replaced_archive()
        {
            var path = GivenZip(".cbz", ("001.jpg", "page"));

            Subject.WriteComicInfo(path, new ComicInfoModel { Series = "Fresh" });

            Mocker.GetMock<IMediaFileAttributeService>()
                  .Verify(v => v.SetFilePermissions(It.Is<string>(p => p.StartsWith(path + ".") && p.EndsWith(".partial"))), Times.Once());
        }

        [Test]
        public void should_not_report_files_that_are_not_archives()
        {
            var path = GetTempFilePath() + ".pdf";
            File.WriteAllText(path, "%PDF-1.4 not checked");

            Subject.IsIntact(path).Should().BeTrue();
        }

        [DllImport("libc", SetLastError = true)]
        private static extern int link(string oldpath, string newpath);
    }
}
