using System.IO;
using System.IO.Compression;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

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
        public void should_read_epub_through_disk_provider()
        {
            var stored = Path.Combine(TempFolder, "stored.epub");
            var path = Path.Combine(TempFolder, "missing", "book.epub");
            File.WriteAllBytes(stored, GivenEpub("Provider Book"));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.OpenReadStream(path))
                  .Returns(() => File.OpenRead(stored));

            Subject.ReadEpub(path).Title.Should().Be("Provider Book");
        }

        [TestCase("kcc-manga.mobi", true)]
        [TestCase("kcc-comic.mobi", false)]
        public void should_read_reading_direction_from_kindle_page_progression(string name, bool rightToLeft)
        {
            var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Comics", "Kindle", name);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(path)).Returns(() => File.OpenRead(path));

            Subject.ReadMobi(path).IsRightToLeft.Should().Be(rightToLeft);
        }
    }
}
