using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    [NonParallelizable]
    public class ComicFileConverterFixture : ComicFileConverterFixtureBase
    {
        [TestCase("ArchiveFormats/format_cbr.cbr")]
        [TestCase("ArchiveFormats/format_cb7.cb7")]
        [TestCase("ArchiveFormats/format_cbt.cbt")]
        [TestCase("ArchiveFormats/format_rar.rar")]
        [TestCase("ArchiveFormats/format_tar.tar")]
        [TestCase("ArchiveFormatSpecific/RAR/rar5_solid.cbr")]
        [TestCase("ArchiveFormatSpecific/Legacy/T01.cb7")]
        public void should_repack_archive_without_changing_pages(string fixture)
        {
            var path = GivenFixture(fixture);
            var expected = ArchiveHashes(path);

            var result = Subject.ConvertToCbz(path);

            result.Should().Be(Path.ChangeExtension(path, ".cbz"));
            ArchiveHashes(result).Should().BeEquivalentTo(expected);
            File.Exists(result + ".partial").Should().BeFalse();
        }

        [Test]
        public void should_keep_comic_info_when_repacking()
        {
            var path = GivenFixture("ArchiveFormatSpecific/Legacy/T01.cbr");
            var expected = Mocker.Resolve<IComicArchiveMetadataReader>().ExtractComicInfo(path);

            var result = Subject.ConvertToCbz(path);

            expected.Should().NotBeNull();
            Mocker.Resolve<IComicArchiveMetadataReader>().ExtractComicInfo(result).Should().BeEquivalentTo(expected);
        }

        [Test]
        public void should_repack_folder()
        {
            var path = GivenFixture("ArchiveFormats/format_folder");
            var expected = Directory.GetFiles(path, "*", SearchOption.AllDirectories)
                .Where(f => ComicArchiveEntries.IsImageEntry(f))
                .ToDictionary(f => Path.GetRelativePath(path, f).Replace('\\', '/'), f => SHA256.HashData(File.ReadAllBytes(f)).ToHexString());

            var result = Subject.ConvertToCbz(path);

            result.Should().Be(path + ".cbz");
            ArchiveHashes(result).Should().BeEquivalentTo(expected);
        }

        [Test]
        public void should_not_convert_zip_archives()
        {
            var path = GivenFixture("ArchiveFormats/format_cbz.cbz");

            Subject.ConvertToCbz(path).Should().BeNull();
        }

        [Test]
        public void should_leave_encrypted_archive_untouched()
        {
            var path = GivenFixture("ArchiveFormatSpecific/RAR/rar5_encrypted_data.cbr");

            Subject.ConvertToCbz(path).Should().BeNull();

            File.Exists(path).Should().BeTrue();
            Directory.GetFiles(_work).Should().HaveCount(1);
        }

        [Test]
        public void should_not_overwrite_existing_cbz()
        {
            var path = GivenFixture("ArchiveFormats/format_cbr.cbr");
            File.WriteAllText(Path.ChangeExtension(path, ".cbz"), "existing");

            Subject.ConvertToCbz(path).Should().BeNull();

            File.ReadAllText(Path.ChangeExtension(path, ".cbz")).Should().Be("existing");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_move_original_to_recycle_bin_and_update_file()
        {
            Mocker.GetMock<IUpdateComicInfo>().Setup(u => u.Update(It.IsAny<WorkFile>(), It.IsAny<Series>())).Returns(true);
            Mocker.GetMock<IConfigService>().SetupGet(c => c.ConvertToCbz).Returns(true);
            var path = GivenFixture("ArchiveFormats/format_cbr.cbr");
            var series = new Series { Path = _work };
            var workFile = new WorkFile { RelativePath = "format_cbr.cbr" };

            Subject.ConvertImported(workFile, series);

            workFile.RelativePath.Should().Be("format_cbr.cbz");
            workFile.Size.Should().Be(new FileInfo(Path.Combine(_work, "format_cbr.cbz")).Length);
            Mocker.GetMock<IRecycleBinProvider>().Verify(r => r.DeleteMedia(path, It.IsAny<string>()), Times.Once());
            Mocker.GetMock<IUpdateComicInfo>().Verify(u => u.Update(workFile, series), Times.Once());
        }

        [Test]
        public void should_not_convert_on_import_when_disabled()
        {
            GivenFixture("ArchiveFormats/format_cbr.cbr");
            var workFile = new WorkFile { RelativePath = "format_cbr.cbr" };

            Subject.ConvertImported(workFile, new Series { Path = _work });

            workFile.RelativePath.Should().Be("format_cbr.cbr");
            File.Exists(Path.Combine(_work, "format_cbr.cbz")).Should().BeFalse();
        }

        [Test]
        public void should_not_convert_archive_with_other_files()
        {
            var path = GivenTar("chapter.cbt", ("001.jpg", Jpeg(10, 10, 1)), ("credits.txt", new byte[] { 65 }));

            Subject.ConvertToCbz(path).Should().BeNull();
            Directory.GetFiles(_work).Should().HaveCount(1);
        }

        [Test]
        public void should_not_convert_archive_with_ambiguous_names()
        {
            var path = GivenTar("chapter.cbt", ("./001.jpg", Jpeg(10, 10, 1)), ("001.jpg", Jpeg(10, 10, 2)));

            Subject.ConvertToCbz(path).Should().BeNull();
        }

        [Test]
        public void should_keep_metadata_under_standard_name()
        {
            var path = GivenTar("chapter.cbt", ("001.jpg", Jpeg(10, 10, 1)), ("comicinfo.xml", System.Text.Encoding.UTF8.GetBytes("<ComicInfo><Title>Kept</Title></ComicInfo>")));

            var result = Subject.ConvertToCbz(path);

            using var zip = ZipFile.OpenRead(result);
            zip.Entries.Select(e => e.FullName).Should().BeEquivalentTo("001.jpg", "ComicInfo.xml");
        }

        [Test]
        public void should_append_extension_to_folder_without_comic_folder_extension()
        {
            var path = Path.Combine(_work, "Ch. 2.5");
            Directory.CreateDirectory(path);
            File.WriteAllBytes(Path.Combine(path, "001.jpg"), Jpeg(10, 10, 1));

            Subject.ConvertToCbz(path).Should().Be(path + ".cbz");
        }

        [Test]
        public void should_keep_original_when_recycling_fails()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.ConvertToCbz).Returns(true);
            Mocker.GetMock<IRecycleBinProvider>().Setup(r => r.DeleteMedia(It.IsAny<string>(), It.IsAny<string>())).Throws(new IOException("locked"));
            var path = GivenFixture("ArchiveFormats/format_cbr.cbr");
            var workFile = new WorkFile { RelativePath = "format_cbr.cbr" };

            Subject.ConvertImported(workFile, new Series { Path = _work });

            workFile.RelativePath.Should().Be("format_cbr.cbr");
            File.Exists(path).Should().BeTrue();
            File.Exists(Path.ChangeExtension(path, ".cbz")).Should().BeFalse();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_cbz_when_folder_was_partly_recycled()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.ConvertToCbz).Returns(true);
            var path = GivenFixture("ArchiveFormats/format_folder");
            Mocker.GetMock<IRecycleBinProvider>()
                  .Setup(r => r.DeleteMedia(path, It.IsAny<string>()))
                  .Callback((string p, string s) => File.Delete(Directory.GetFiles(p, "*.*", SearchOption.AllDirectories).First(ComicArchiveEntries.IsImageEntry)))
                  .Throws(new IOException("disk full"));
            var workFile = new WorkFile { RelativePath = "format_folder" };

            Subject.ConvertImported(workFile, new Series { Path = _work });

            workFile.RelativePath.Should().Be("format_folder.cbz");
            File.Exists(path + ".cbz").Should().BeTrue();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_convert_when_output_would_exceed_free_space()
        {
            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetAvailableSpace(It.IsAny<string>())).Returns((100L * 1024 * 1024) + 10);
            var path = GivenTar("chapter.cbt", ("001.jpg", Jpeg(100, 100, 1)));

            Subject.ConvertToCbz(path).Should().BeNull();
            Directory.GetFiles(_work).Should().HaveCount(1);
        }

        [Test]
        [Platform(Exclude = "Win")]
        public void should_not_follow_symlinks_in_folders()
        {
            var outside = Path.Combine(TempFolder, "outside.jpg");
            File.WriteAllBytes(outside, Jpeg(10, 10, 1));
            var path = Path.Combine(_work, "Ch. 3");
            Directory.CreateDirectory(path);
            File.WriteAllBytes(Path.Combine(path, "001.jpg"), Jpeg(10, 10, 2));
            File.CreateSymbolicLink(Path.Combine(path, "002.jpg"), outside);

            Subject.ConvertToCbz(path).Should().BeNull();
            File.Exists(path + ".cbz").Should().BeFalse();
        }
    }
}
