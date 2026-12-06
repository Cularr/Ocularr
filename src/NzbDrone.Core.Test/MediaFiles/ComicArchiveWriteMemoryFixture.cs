using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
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
    public class ComicArchiveWriteMemoryFixture : CoreTest<ComicArchiveWriter>
    {
        private const int PageBytes = 1024 * 1024;
        private const int Pages = 40;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenComicContainerInspector();
            Mocker.SetConstant<IComicInfoXmlWriter>(new ComicInfoXmlWriter());
            Mocker.SetConstant<IMetronInfoXmlWriter>(new MetronInfoXmlWriter());

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns((string path) => File.Exists(path));

            Mocker.GetMock<IDiskProvider>().Setup(s => s.ReplaceFile(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>((source, destination) => File.Move(source, destination, true));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenWriteStream(It.IsAny<string>())).Returns<string>(path => new FileStream(path, FileMode.Create));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(It.IsAny<string>())).Returns<string>(File.OpenRead);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.DeleteFile(It.IsAny<string>())).Callback<string>(File.Delete);
        }

        private string GivenArchiveWithComicInfoFirst()
        {
            var path = GetTempFilePath() + ".cbz";
            var random = new Random(1);
            var page = new byte[PageBytes];

            using var zip = ZipFile.Open(path, ZipArchiveMode.Create);

            using (var writer = new StreamWriter(zip.CreateEntry("ComicInfo.xml").Open()))
            {
                writer.Write("<ComicInfo><Series>Stale</Series></ComicInfo>");
            }

            for (var i = 0; i < Pages; i++)
            {
                random.NextBytes(page);
                using var stream = zip.CreateEntry($"{i:000}.jpg", CompressionLevel.NoCompression).Open();
                stream.Write(page);
            }

            return path;
        }

        [Test]
        public void should_not_buffer_pages_when_replacing_leading_comic_info()
        {
            var path = GivenArchiveWithComicInfoFirst();
            Subject.WriteMetadata(TestArchives.CreateZip(GetTempFilePath() + ".cbz", ("001.jpg", "page")), new ComicInfoModel { Series = "Series Title" }, null);

            var before = GC.GetAllocatedBytesForCurrentThread();
            Subject.WriteMetadata(path, new ComicInfoModel { Series = "Fresh" }, null);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            allocated.Should().BeLessThan(PageBytes * Pages / 4);
            Mocker.Resolve<ComicArchiveService>().IsIntact(path).Should().BeTrue();

            using var archive = ZipFile.OpenRead(path);
            archive.Entries.Count(e => e.Name.EndsWith(".jpg")).Should().Be(Pages);
            archive.Entries.Should().ContainSingle(e => e.Name == "ComicInfo.xml");
            using var reader = new StreamReader(archive.GetEntry("ComicInfo.xml").Open());
            reader.ReadToEnd().Should().Contain("Fresh");
        }
    }
}
