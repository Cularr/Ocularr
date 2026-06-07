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

        [DllImport("libc", SetLastError = true)]
        private static extern int link(string oldpath, string newpath);
    }
}
