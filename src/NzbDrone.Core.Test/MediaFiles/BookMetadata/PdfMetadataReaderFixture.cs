using System.IO;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.Test.Framework;
using UglyToad.PdfPig;

namespace NzbDrone.Core.Test.MediaFiles.BookMetadata
{
    [TestFixture]
    public class PdfMetadataReaderFixture : CoreTest<PdfMetadataReader>
    {
        private const string Xmp = @"<?xpacket begin="""" id=""W5M0MpCehiHzreSzNTczkc9d""?>
<x:xmpmeta xmlns:x=""adobe:ns:meta/"">
  <rdf:RDF xmlns:rdf=""http://www.w3.org/1999/02/22-rdf-syntax-ns#"">
    <rdf:Description rdf:about="""" xmlns:dc=""http://purl.org/dc/elements/1.1/"" xmlns:prism=""http://prismstandard.org/namespaces/basic/2.0/"" xmlns:xmp=""http://ns.adobe.com/xap/1.0/"">
      <dc:title><rdf:Alt><rdf:li xml:lang=""x-default"">Spider-Man by Todd McFarlane</rdf:li></rdf:Alt></dc:title>
      <dc:creator><rdf:Seq><rdf:li>Todd McFarlane</rdf:li><rdf:li>Rob Liefeld</rdf:li></rdf:Seq></dc:creator>
      <dc:publisher><rdf:Bag><rdf:li>Marvel</rdf:li></rdf:Bag></dc:publisher>
      <dc:date><rdf:Seq><rdf:li>2021-05-04</rdf:li></rdf:Seq></dc:date>
      <dc:language><rdf:Bag><rdf:li>en</rdf:li></rdf:Bag></dc:language>
      <prism:isbn>978-1-302-92899-5</prism:isbn>
    </rdf:Description>
  </rdf:RDF>
</x:xmpmeta>
<?xpacket end=""w""?>";

        private BookMetadataModel Read(byte[] pdf)
        {
            using var stream = new MemoryStream(pdf);
            using var document = PdfDocument.Open(stream);

            return Subject.Read(document);
        }

        [Test]
        public void should_read_info_dictionary()
        {
            var model = Read(TestBooks.Pdf("/Title (Info Title) /Author (Info Author) /CreationDate (D:20190302120000Z)", null));

            model.Title.Should().Be("Info Title");
            model.Authors.Should().Equal("Info Author");
            model.Year.Should().Be(2019);
            model.Month.Should().Be(3);
            model.PageCount.Should().Be(1);
        }

        [Test]
        public void should_prefer_xmp_fields()
        {
            var model = Read(TestBooks.Pdf("/Title (Info Title) /Author (Info Author)", Xmp));

            model.Title.Should().Be("Spider-Man by Todd McFarlane");
            model.Authors.Should().Equal("Todd McFarlane", "Rob Liefeld");
            model.Publisher.Should().Be("Marvel");
            model.Year.Should().Be(2021);
            model.Month.Should().Be(5);
            model.Language.Should().Be("en");
            model.Isbn.Should().Be("9781302928995");
        }

        [Test]
        public void should_read_deflated_xmp()
        {
            Read(TestBooks.Pdf("/Title (Info Title)", Xmp, true)).Isbn.Should().Be("9781302928995");
        }

        [Test]
        public void should_ignore_xmp_that_inflates_past_limit()
        {
            var bomb = Encoding.UTF8.GetBytes(Xmp.Replace("</x:xmpmeta>", "</x:xmpmeta>" + new string(' ', 3 * 1024 * 1024)));

            var model = Read(TestBooks.Pdf("/Title (Info Title)", null, true, bomb));

            model.Title.Should().Be("Info Title");
            model.Isbn.Should().BeNull();
        }

        [Test]
        public void should_ignore_dtd_bearing_xmp()
        {
            var xmp = Xmp.Replace("<x:xmpmeta", "<!DOCTYPE x [<!ENTITY a \"boom\">]><x:xmpmeta");

            var model = Read(TestBooks.Pdf("/Title (Info Title)", xmp));

            model.Title.Should().Be("Info Title");
            model.Isbn.Should().BeNull();
        }
    }
}
