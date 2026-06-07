using System;
using System.IO;
using System.IO.Compression;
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
            var path = GetTempFilePath() + extension;

            using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                foreach (var (name, content) in entries)
                {
                    using var writer = new StreamWriter(archive.CreateEntry(name, CompressionLevel.NoCompression).Open());
                    writer.Write(content);
                }
            }

            return path;
        }

        private string GivenBytes(string extension, byte[] header)
        {
            var path = GetTempFilePath() + extension;
            var bytes = new byte[512];
            header.CopyTo(bytes, 0);
            File.WriteAllBytes(path, bytes);

            return path;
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
            var path = GivenBytes(".cbz", new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07, 0x01, 0x00 });

            Subject.CanWrite(path).Should().BeFalse();
        }

        [Test]
        public void should_not_write_to_7z_named_cbz()
        {
            var path = GivenBytes(".cbz", new byte[] { 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C, 0x00, 0x04 });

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
    }
}
