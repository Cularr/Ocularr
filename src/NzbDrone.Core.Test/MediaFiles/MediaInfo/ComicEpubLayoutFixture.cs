using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.MediaFiles.BookMetadata;
using VersOne.Epub;

namespace NzbDrone.Core.Test.MediaFiles.MediaInfo
{
    [TestFixture]
    public class ComicEpubLayoutFixture : CoreTest
    {
        private static string[] Page(params string[] images)
        {
            return images;
        }

        private static string[] PageWithText(params string[] images)
        {
            return images.Prepend("text").ToArray();
        }

        private static byte[] GivenEpub(params string[][] documents)
        {
            var images = documents.SelectMany(d => d.Where(i => i != "text")).Distinct().ToList();
            var manifest = string.Concat(documents.Select((d, i) => $"<item id=\"p{i}\" href=\"p{i}.xhtml\" media-type=\"application/xhtml+xml\"/>")) +
                           string.Concat(images.Select(i => $"<item id=\"{i}\" href=\"{i}.png\" media-type=\"image/png\"/>"));
            var spine = string.Concat(documents.Select((d, i) => $"<itemref idref=\"p{i}\"/>"));
            var opf = $"<?xml version=\"1.0\"?><package xmlns=\"http://www.idpf.org/2007/opf\" version=\"2.0\" unique-identifier=\"id\"><metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:title>Book</dc:title><dc:identifier id=\"id\">book</dc:identifier><dc:language>en</dc:language></metadata><manifest><item id=\"ncx\" href=\"toc.ncx\" media-type=\"application/x-dtbncx+xml\"/>{manifest}</manifest><spine toc=\"ncx\">{spine}</spine></package>";
            var ncx = "<?xml version=\"1.0\"?><ncx xmlns=\"http://www.daisy.org/z3986/2005/ncx/\" version=\"2005-1\"><head/><docTitle><text>t</text></docTitle><navMap><navPoint id=\"n1\" playOrder=\"1\"><navLabel><text>1</text></navLabel><content src=\"p0.xhtml\"/></navPoint></navMap></ncx>";

            using var buffer = new MemoryStream();
            buffer.Write(TestBooks.Epub(opf));

            using (var zip = new ZipArchive(buffer, ZipArchiveMode.Update, true))
            {
                void Add(string name, byte[] content)
                {
                    using var stream = zip.CreateEntry(name).Open();
                    stream.Write(content);
                }

                Add("OEBPS/toc.ncx", Encoding.UTF8.GetBytes(ncx));

                for (var i = 0; i < documents.Length; i++)
                {
                    var body = string.Concat(documents[i].Select(img => img == "text" ? "<p>Spoken line</p>" : $"<div><img src=\"{img}.png\" alt=\"\"/></div>"));
                    Add($"OEBPS/p{i}.xhtml", Encoding.UTF8.GetBytes($"<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\"><head><title>p</title></head><body>{body}</body></html>"));
                }

                foreach (var image in images)
                {
                    Add($"OEBPS/{image}.png", new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
                }
            }

            return buffer.ToArray();
        }

        private static List<string> GetImages(byte[] epub, out int pageCount)
        {
            using var stream = new MemoryStream(epub);
            using var book = EpubReader.OpenBook(stream);

            return ComicEpubLayout.GetImagesInReadingOrder(book.Content.Images.Local, book.GetReadingOrder(), out pageCount)
                                  .Select(i => Path.GetFileNameWithoutExtension(i.FilePath))
                                  .ToList();
        }

        [Test]
        public void should_count_converted_page_with_panel_fragments_once_and_not_sample_fragments()
        {
            var images = GetImages(GivenEpub(Page("page1"), Page("page2"), PageWithText("frag1", "frag2", "frag3")), out var pageCount);

            pageCount.Should().Be(3);
            images.Should().Equal("page1", "page2");
        }

        [Test]
        public void should_count_every_image_of_document_without_text()
        {
            var images = GetImages(GivenEpub(Page("page1", "page2", "page3")), out var pageCount);

            pageCount.Should().Be(3);
            images.Should().Equal("page1", "page2", "page3");
        }

        [Test]
        public void should_sample_fragments_when_every_document_is_a_converted_page()
        {
            var images = GetImages(GivenEpub(PageWithText("frag1", "frag2"), PageWithText("frag3", "frag4")), out var pageCount);

            pageCount.Should().Be(2);
            images.Should().Equal("frag1", "frag2", "frag3", "frag4");
        }

        [Test]
        public void should_keep_one_page_per_single_image_document()
        {
            var images = GetImages(GivenEpub(Page("page1"), PageWithText("page2"), Page("page3")), out var pageCount);

            pageCount.Should().Be(3);
            images.Should().Equal("page1", "page2", "page3");
        }
    }
}
