using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicContainerInspectorFixture : TestBase
    {
        [TestCase(".cbz", ".cbz")]
        [TestCase(".zip", ".zip")]
        [TestCase(".cbr", ".cbz")]
        [TestCase(".cb7", ".cbz")]
        public void should_name_zip_content_as_zip(string extension, string expected)
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + extension, ("001.jpg", "page"));

            ComicContainerInspector.GetExtension(path).Should().Be(expected);
        }

        [TestCase(".cbz", ".cbr")]
        [TestCase(".rar", ".rar")]
        [TestCase(".cbr", ".cbr")]
        public void should_name_rar_content_as_rar(string extension, string expected)
        {
            var path = TestArchives.CreateWithHeader(GetTempFilePath() + extension, TestArchives.RarHeader);

            ComicContainerInspector.GetExtension(path).Should().Be(expected);
        }

        [Test]
        public void should_sniff_only_the_start_of_a_large_file()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".cbz", ("001.jpg", "page"));

            using (var stream = System.IO.File.OpenWrite(path))
            {
                stream.SetLength(32 * 1024 * 1024);
            }

            ComicContainerInspector.IsZip(path);
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            ComicContainerInspector.IsZip(path).Should().BeTrue();

            (System.GC.GetAllocatedBytesForCurrentThread() - before).Should().BeLessThan(1024 * 1024);
        }

        [Test]
        public void should_name_7z_content_as_7z()
        {
            var path = TestArchives.CreateWithHeader(GetTempFilePath() + ".cbz", TestArchives.SevenZipHeader);

            ComicContainerInspector.GetExtension(path).Should().Be(".cb7");
        }

        [Test]
        public void should_keep_extension_of_epub()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".epub", ("mimetype", "application/epub+zip"), ("META-INF/container.xml", "<container/>"));

            ComicContainerInspector.GetExtension(path).Should().Be(".epub");
        }

        [Test]
        public void should_keep_extension_of_missing_file()
        {
            ComicContainerInspector.GetExtension("/missing/Chapter 1.cbz").Should().Be(".cbz");
        }
    }
}
