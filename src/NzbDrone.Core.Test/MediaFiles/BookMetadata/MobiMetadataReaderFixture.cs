using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.BookMetadata
{
    [TestFixture]
    public class MobiMetadataReaderFixture : CoreTest<MobiMetadataReader>
    {
        private BookMetadataModel Read(byte[] mobi)
        {
            using var stream = new MemoryStream(mobi);
            return Subject.Read(stream);
        }

        [Test]
        public void should_read_exth_fields()
        {
            var mobi = TestBooks.Mobi("Full Name", new[]
            {
                (100, "Silk Lily"),
                (101, "Seven Oasis"),
                (104, "978-1-937867-52-2"),
                (106, "2013-09-17"),
                (113, "B00ABCDEF1"),
                (503, "A Series Title's Life Vol. 1"),
                (524, "en")
            });

            var model = Read(mobi);

            model.Title.Should().Be("A Series Title's Life Vol. 1");
            model.Authors.Should().Equal("Silk Lily");
            model.Publisher.Should().Be("Seven Oasis");
            model.Isbn.Should().Be("9781937867522");
            model.Year.Should().Be(2013);
            model.Month.Should().Be(9);
            model.Asin.Should().Be("B00ABCDEF1");
            model.Language.Should().Be("en");
        }

        [Test]
        public void should_use_full_name_without_updated_title()
        {
            Read(TestBooks.Mobi("Full Name", new[] { (100, "A") })).Title.Should().Be("Full Name");
        }

        [Test]
        public void should_convert_isbn10()
        {
            Read(TestBooks.Mobi("X", new[] { (104, "1937867528") })).Isbn.Should().Be("9781937867522");
        }

        [Test]
        public void should_return_empty_for_truncated_file()
        {
            var mobi = TestBooks.Mobi("Full Name", new[] { (100, "Silk Lily") });

            Read(mobi.Take(120).ToArray()).IsEmpty.Should().BeTrue();
        }

        [Test]
        public void should_return_empty_for_non_mobi()
        {
            Read(Encoding.ASCII.GetBytes(new string('x', 200))).IsEmpty.Should().BeTrue();
        }

        [Test]
        public void should_not_read_exth_past_record()
        {
            var mobi = TestBooks.Mobi("Full Name", new[] { (100, "Silk Lily") });
            var exth = Encoding.ASCII.GetBytes("EXTH");
            var index = Enumerable.Range(0, mobi.Length - 4).First(i => mobi.Skip(i).Take(4).SequenceEqual(exth));
            mobi[index + 8] = 0x7F;

            Read(mobi).Title.Should().Be("Full Name");
        }

        [Test]
        public void should_not_read_page_images()
        {
            var mobi = TestBooks.Mobi("Full Name", new[] { (100, "A") }, new byte[4 * 1024 * 1024]);

            using var stream = new CountingStream(mobi);
            Subject.Read(stream).Title.Should().Be("Full Name");

            stream.BytesRead.Should().BeLessThan(64 * 1024);
        }

        [Test]
        public void should_decode_windows_1252_metadata()
        {
            var mobi = TestBooks.Mobi("A Series Title’s Life", new[] { (100, "François Œuvre") }, encoding: 1252);

            var model = Read(mobi);

            model.Title.Should().Be("A Series Title’s Life");
            model.Authors.Should().Equal("François Œuvre");
        }
    }
}
