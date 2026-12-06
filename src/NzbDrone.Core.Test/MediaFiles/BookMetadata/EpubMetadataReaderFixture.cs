using System.IO;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.BookMetadata
{
    [TestFixture]
    public class EpubMetadataReaderFixture : CoreTest<EpubMetadataReader>
    {
        private const string Epub2 = @"<?xml version=""1.0""?>
<package xmlns=""http://www.idpf.org/2007/opf"" version=""2.0"">
  <metadata xmlns:dc=""http://purl.org/dc/elements/1.1/"" xmlns:opf=""http://www.idpf.org/2007/opf"">
    <dc:title>A Series Title's Life, Vol. 1</dc:title>
    <dc:creator opf:role=""aut"">Silk Lily</dc:creator>
    <dc:publisher>Seven Oasis</dc:publisher>
    <dc:date>2013-09-17T00:00:00+00:00</dc:date>
    <dc:language>en</dc:language>
    <dc:identifier opf:scheme=""uuid"">0b9ea2c5-8b8f-4b1e-9e4c-1b3b0f0a8f1c</dc:identifier>
    <dc:identifier opf:scheme=""ISBN"">1-937867-52-8</dc:identifier>
    <meta name=""calibre:series"" content=""A Series Title's Life""/>
    <meta name=""calibre:series_index"" content=""1.0""/>
  </metadata>
  <manifest><item id=""p1"" href=""p1.xhtml"" media-type=""application/xhtml+xml""/><item id=""p2"" href=""p2.xhtml"" media-type=""application/xhtml+xml""/></manifest>
  <spine><itemref idref=""p1""/><itemref idref=""p2""/></spine>
</package>";

        private const string Epub3 = @"<?xml version=""1.0""?>
<package xmlns=""http://www.idpf.org/2007/opf"" version=""3.0"">
  <metadata xmlns:dc=""http://purl.org/dc/elements/1.1/"">
    <dc:title>Volume Two</dc:title>
    <dc:creator>Writer One</dc:creator>
    <dc:creator>Artist Two</dc:creator>
    <dc:identifier>urn:isbn:9781626920194</dc:identifier>
    <meta property=""belongs-to-collection"" id=""c01"">Series Title</meta>
    <meta refines=""#c01"" property=""collection-type"">series</meta>
    <meta refines=""#c01"" property=""group-position"">2</meta>
  </metadata>
  <spine><itemref idref=""p1""/></spine>
</package>";

        private BookMetadataModel Read(byte[] epub)
        {
            using var stream = new MemoryStream(epub);
            return Subject.Read(stream);
        }

        [Test]
        public void should_read_epub2_fields()
        {
            var model = Read(TestBooks.Epub(Epub2));

            model.Title.Should().Be("A Series Title's Life, Vol. 1");
            model.Authors.Should().Equal("Silk Lily");
            model.Publisher.Should().Be("Seven Oasis");
            model.Year.Should().Be(2013);
            model.Month.Should().Be(9);
            model.Language.Should().Be("en");
            model.Isbn.Should().Be("9781937867522");
            model.Series.Should().Be("A Series Title's Life");
            model.SeriesIndex.Should().Be("1.0");
            model.PageCount.Should().BeNull();
        }

        [Test]
        public void should_read_epub3_collection_and_urn_isbn()
        {
            var model = Read(TestBooks.Epub(Epub3));

            model.Title.Should().Be("Volume Two");
            model.Authors.Should().Equal("Writer One", "Artist Two");
            model.Isbn.Should().Be("9781626920194");
            model.Series.Should().Be("Series Title");
            model.SeriesIndex.Should().Be("2");
        }

        [Test]
        public void should_return_empty_for_oversized_opf()
        {
            var opf = Epub2.Replace("</metadata>", "</metadata><!--" + new string('x', 300 * 1024) + "-->");

            Read(TestBooks.Epub(opf)).IsEmpty.Should().BeTrue();
        }

        [Test]
        public void should_return_empty_for_malformed_opf()
        {
            Read(TestBooks.Epub("<package><metadata><dc:title>")).IsEmpty.Should().BeTrue();
        }

        [Test]
        public void should_return_empty_for_dtd_bearing_opf()
        {
            var opf = Epub2.Replace("<?xml version=\"1.0\"?>", "<?xml version=\"1.0\"?><!DOCTYPE package [<!ENTITY x \"boom\">]>");

            Read(TestBooks.Epub(opf)).IsEmpty.Should().BeTrue();
        }

        [Test]
        public void should_return_empty_for_non_zip()
        {
            Read(Encoding.ASCII.GetBytes("not a zip at all")).IsEmpty.Should().BeTrue();
        }

        [Test]
        public void should_not_read_page_images()
        {
            var image = new byte[4 * 1024 * 1024];
            var epub = TestBooks.Epub(Epub2, ("OEBPS/i0.jpg", image));

            using var stream = new CountingStream(epub);
            Subject.Read(stream).Title.Should().NotBeNull();

            stream.BytesRead.Should().BeLessThan(1024 * 1024);
        }

        [Test]
        public void should_prefer_series_collection_over_set()
        {
            var opf = Epub3.Replace(@"<meta property=""belongs-to-collection"" id=""c01"">Series Title</meta>", @"<meta property=""belongs-to-collection"" id=""s01"">Series Title Box Set</meta>
    <meta refines=""#s01"" property=""collection-type"">set</meta>
    <meta refines=""#s01"" property=""group-position"">1</meta>
    <meta property=""belongs-to-collection"" id=""c01"">Series Title</meta>");

            var model = Read(TestBooks.Epub(opf));

            model.Series.Should().Be("Series Title");
            model.SeriesIndex.Should().Be("2");
        }

        [Test]
        public void should_not_use_set_as_series()
        {
            var opf = Epub3.Replace(@"<meta refines=""#c01"" property=""collection-type"">series</meta>", @"<meta refines=""#c01"" property=""collection-type"">set</meta>");

            Read(TestBooks.Epub(opf)).Series.Should().BeNull();
        }
    }
}
