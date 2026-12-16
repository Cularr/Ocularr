using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.MediaFiles.BookMetadata;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicEbookInfoReaderFixture : CoreTest<ComicEbookInfoReader>
    {
        private static byte[] GivenEpub(string title)
        {
            using var buffer = new MemoryStream();

            using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
            {
                void Add(string name, string content)
                {
                    using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
                    writer.Write(content);
                }

                Add("mimetype", "application/epub+zip");
                Add("META-INF/container.xml", "<?xml version=\"1.0\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"content.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>");
                Add("content.opf", $"<?xml version=\"1.0\"?><package xmlns=\"http://www.idpf.org/2007/opf\" version=\"2.0\" unique-identifier=\"id\"><metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:title>{title}</dc:title><dc:identifier id=\"id\">book</dc:identifier><dc:language>en</dc:language></metadata><manifest><item id=\"ncx\" href=\"toc.ncx\" media-type=\"application/x-dtbncx+xml\"/><item id=\"p1\" href=\"p1.xhtml\" media-type=\"application/xhtml+xml\"/></manifest><spine toc=\"ncx\"><itemref idref=\"p1\"/></spine></package>");
                Add("toc.ncx", "<?xml version=\"1.0\"?><ncx xmlns=\"http://www.daisy.org/z3986/2005/ncx/\" version=\"2005-1\"><head/><docTitle><text>t</text></docTitle><navMap><navPoint id=\"n1\" playOrder=\"1\"><navLabel><text>1</text></navLabel><content src=\"p1.xhtml\"/></navPoint></navMap></ncx>");
                Add("p1.xhtml", "<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\"><head><title>p</title></head><body><p>page</p></body></html>");
            }

            return buffer.ToArray();
        }

        [Test]
        public void should_read_epub_from_given_stream()
        {
            var stored = Path.Combine(TempFolder, "stored.epub");
            var path = Path.Combine(TempFolder, "missing", "book.epub");
            File.WriteAllBytes(stored, GivenEpub("Provider Book"));

            using var stream = File.OpenRead(stored);

            Subject.ReadEpub(path, stream).Title.Should().Be("Provider Book");
            Mocker.GetMock<IDiskProvider>().Verify(s => s.OpenReadStream(It.IsAny<string>()), Times.Never());
        }

        [TestCase("kcc-manga.mobi", true)]
        [TestCase("kcc-comic.mobi", false)]
        public void should_read_reading_direction_from_kindle_page_progression(string name, bool rightToLeft)
        {
            var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Comics", "Kindle", name);

            using var stream = File.OpenRead(path);

            Subject.ReadMobi(path, stream).IsRightToLeft.Should().Be(rightToLeft);
        }

        [TestCase("kcc-manga.mobi")]
        [TestCase("kcc-comic.mobi")]
        public void should_count_and_sample_kindle_pages(string name)
        {
            Mocker.GivenVipsImageService();
            var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Comics", "Kindle", name);

            using var stream = File.OpenRead(path);
            var model = Subject.ReadMobi(path, stream);

            model.PageCount.Should().Be(2);
            model.ImageWidth.Should().BeGreaterThan(0);
        }

        [Test]
        public void should_sample_hd_images_from_companion_file()
        {
            Mocker.GivenVipsImageService();
            var path = Path.Combine(TempFolder, "book.mobi");
            var companion = Path.Combine(TempFolder, "book.azw.res");
            var page = Enumerable.Repeat((byte)200, 1234 * 1850 * 3).ToArray().ToJpeg(1234, 1850);
            File.Copy(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Comics", "Kindle", "kcc-manga.mobi"), path);
            File.WriteAllBytes(companion, TestBooks.Azw6("kcc-manga", page, page));
            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(companion)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.OpenReadStream(companion)).Returns(() => File.OpenRead(companion));

            using var stream = File.OpenRead(path);
            var model = Subject.ReadMobi(path, stream);

            model.PageCount.Should().Be(2);
            model.ImageWidth.Should().Be(1234);
        }
    }
}
