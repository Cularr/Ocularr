using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MetadataXmlFixture : CoreTest
    {
        private const string Utf16Declaration = "<?xml version=\"1.0\" encoding=\"utf-16\"?>";
        private const string Body = "<ComicInfo><Series>シリーズタイトル Café</Series></ComicInfo>";

        private static string ReadSeries(byte[] bytes)
        {
            return MetadataXml.Load(new MemoryStream(bytes)).Root.Element("Series").Value;
        }

        [TestCase("7", 7)]
        [TestCase("3.0", 3)]
        [TestCase("10.5", null)]
        public void should_read_whole_numbers_only(string value, int? expected)
        {
            var root = XElement.Parse($"<ComicInfo><Volume>{value}</Volume></ComicInfo>");

            MetadataXml.GetInt(root, "Volume").Should().Be(expected);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void should_read_utf8_declared_as_utf16(bool byteOrderMark)
        {
            var bytes = new UTF8Encoding(byteOrderMark).GetPreamble().Concat(Encoding.UTF8.GetBytes(Utf16Declaration + Body)).ToArray();

            ReadSeries(bytes).Should().Be("シリーズタイトル Café");
        }

        [Test]
        public void should_read_utf16_declared_as_utf16()
        {
            var bytes = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(Utf16Declaration + Body)).ToArray();

            ReadSeries(bytes).Should().Be("シリーズタイトル Café");
        }

        [Test]
        public void should_read_latin1_declared_as_latin1()
        {
            var bytes = Encoding.Latin1.GetBytes("<?xml version=\"1.0\" encoding=\"iso-8859-1\"?><ComicInfo><Series>Café</Series></ComicInfo>");

            ReadSeries(bytes).Should().Be("Café");
        }

        [Test]
        public void should_throw_on_broken_xml()
        {
            var bytes = Encoding.UTF8.GetBytes(Utf16Declaration + "<ComicInfo><Series>Broken</ComicInfo>");

            Assert.Throws<XmlException>(() => MetadataXml.Load(new MemoryStream(bytes)));
        }
    }
}
