using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicArchiveServiceFixture : ComicArchiveFixtureBase<ComicArchiveService>
    {
        [Test]
        public void should_list_unpadded_pages_in_natural_order()
        {
            var path = GivenZip(".cbz", ("p10.jpg", "page"), ("p2.jpg", "page"), ("p1.jpg", "page"));

            Subject.GetImageEntries(path).Should().Equal("p1.jpg", "p2.jpg", "p10.jpg");
        }

        [Test]
        public void should_list_jpeg_2000_and_heif_pages()
        {
            var path = GivenZip(".cbz", ("001.jp2", "page"), ("002.j2k", "page"), ("003.heic", "page"), ("004.heif", "page"), ("notes.txt", "text"));

            Subject.GetImageEntries(path).Should().Equal("001.jp2", "002.j2k", "003.heic", "004.heif");
        }

        [Test]
        public void should_list_jfif_and_jpe_pages()
        {
            var path = GivenZip(".cbz", ("001.jfif", "page"), ("002.JPE", "page"), ("notes.txt", "text"));

            Subject.GetImageEntries(path).Should().Equal("001.jfif", "002.JPE");
        }

        [Test]
        public void should_report_intact_zip()
        {
            var path = GivenZip(".cbz", ("001.jpg", "page one"), ("002.jpg", "page two"));

            Subject.IsIntact(path).Should().BeTrue();
        }

        [Test]
        public void should_report_zip_with_flipped_byte_as_damaged()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".cbz", CompressionLevel.NoCompression, ("001.jpg", Enumerable.Repeat((byte)7, 4096).ToArray()));
            var bytes = File.ReadAllBytes(path);
            bytes[1000] ^= 0xFF;
            File.WriteAllBytes(path, bytes);

            Subject.IsIntact(path).Should().BeFalse();
        }

        [Test]
        public void should_report_truncated_zip_as_damaged()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".cbz", CompressionLevel.NoCompression, ("001.jpg", Enumerable.Repeat((byte)7, 4096).ToArray()));
            var bytes = File.ReadAllBytes(path);
            File.WriteAllBytes(path, bytes[..(bytes.Length / 2)]);

            Subject.IsIntact(path).Should().BeFalse();
        }

        [Test]
        public void should_report_empty_archive_file_as_damaged()
        {
            var path = GetTempFilePath() + ".cbz";
            File.WriteAllBytes(path, Array.Empty<byte>());

            Subject.IsIntact(path).Should().BeFalse();
        }

        [Test]
        public void should_not_report_files_that_are_not_archives()
        {
            var path = GetTempFilePath() + ".pdf";
            File.WriteAllText(path, "%PDF-1.4 not checked");

            Subject.IsIntact(path).Should().BeTrue();
        }
    }
}
