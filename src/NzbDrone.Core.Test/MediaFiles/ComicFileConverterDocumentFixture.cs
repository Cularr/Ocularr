using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    [NonParallelizable]
    public class ComicFileConverterDocumentFixture : ComicFileConverterFixtureBase
    {
        [Test]
        public void should_extract_jpeg_pages_from_pdf_unchanged()
        {
            var pages = new[] { Jpeg(800, 1131, 10), Jpeg(800, 1131, 200) };
            var builder = new PdfDocumentBuilder();

            foreach (var page in pages)
            {
                builder.AddPage(595, 842).AddJpeg(page, A4);
            }

            var path = Path.Combine(_work, "chapter.pdf");
            File.WriteAllBytes(path, builder.Build());

            var result = Subject.ConvertToCbz(path);

            result.Should().NotBeNull();
            ZipPageHashes(result).Should().Equal(pages.Select(p => SHA256.HashData(p).ToHexString()));
        }

        [Test]
        public void should_not_convert_pdf_with_extra_images()
        {
            var path = GivenFixture("ArchiveFormatSpecific/PDF/pdf_with_images.pdf");

            Subject.ConvertToCbz(path).Should().BeNull();
            Directory.GetFiles(_work).Should().HaveCount(1);
        }

        [Test]
        public void should_not_convert_pdf_with_visible_text()
        {
            var builder = new PdfDocumentBuilder();
            var font = builder.AddStandard14Font(Standard14Font.Helvetica);
            var page = builder.AddPage(595, 842);
            page.AddJpeg(Jpeg(800, 1131, 10), A4);
            page.AddText("Translator notes", 12, new PdfPoint(40, 40), font);

            var path = Path.Combine(_work, "chapter.pdf");
            File.WriteAllBytes(path, builder.Build());

            Subject.ConvertToCbz(path).Should().BeNull();
            Directory.GetFiles(_work).Should().HaveCount(1);
        }

        [Test]
        public void should_not_convert_vector_pdf()
        {
            var path = GivenFixture("ArchiveFormatSpecific/PDF/pdf_no_images.pdf");

            Subject.ConvertToCbz(path).Should().BeNull();
        }

        [Test]
        public void should_convert_image_only_epub_in_reading_order()
        {
            var path = GivenFixture("ArchiveFormatSpecific/EPUB/epub_reading_order.epub");

            var result = Subject.ConvertToCbz(path);

            result.Should().NotBeNull();
            ZipPageHashes(result).Should().HaveCount(Mocker.Resolve<ComicFileInfoReader>().GetComicInfo(path).PageCount);
            Mocker.Resolve<IComicArchiveMetadataReader>().ExtractComicInfo(result).Title.Should().Be("Ocularr Diagnostic EPUB");

            using var epub = ZipFile.OpenRead(path);
            var expected = new[] { "OEBPS/i2.png", "OEBPS/i0.png", "OEBPS/i1.png" }.Select(n =>
            {
                using var stream = epub.GetEntry(n).Open();
                return SHA256.HashData(stream).ToHexString();
            });
            ZipPageHashes(result).Should().Equal(expected);
        }

        [Test]
        public void should_not_convert_pdf_with_margins()
        {
            var builder = new PdfDocumentBuilder();
            builder.AddPage(595, 842).AddJpeg(Jpeg(800, 1131, 10), new PdfRectangle(40, 40, 555, 802));

            var path = Path.Combine(_work, "chapter.pdf");
            File.WriteAllBytes(path, builder.Build());

            Subject.ConvertToCbz(path).Should().BeNull();
        }

        [Test]
        public void should_not_convert_pdf_with_vector_marks()
        {
            var builder = new PdfDocumentBuilder();
            var page = builder.AddPage(595, 842);
            page.AddJpeg(Jpeg(800, 1131, 10), A4);
            page.DrawLine(new PdfPoint(10, 10), new PdfPoint(60, 10), 1);

            var path = Path.Combine(_work, "chapter.pdf");
            File.WriteAllBytes(path, builder.Build());

            Subject.ConvertToCbz(path).Should().BeNull();
        }

        [Test]
        public void should_keep_pdf_title_as_comic_info()
        {
            var builder = new PdfDocumentBuilder();
            builder.DocumentInformation.Title = "Chapter Title";
            builder.AddPage(595, 842).AddJpeg(Jpeg(800, 1131, 10), A4);

            var path = Path.Combine(_work, "chapter.pdf");
            File.WriteAllBytes(path, builder.Build());

            var result = Subject.ConvertToCbz(path);

            Mocker.Resolve<IComicArchiveMetadataReader>().ExtractComicInfo(result).Title.Should().Be("Chapter Title");
        }

        [Test]
        public void should_not_convert_epub_with_generated_style_content()
        {
            var path = GivenFixture("ArchiveFormatSpecific/EPUB/epub_reading_order.epub");

            using (var zip = ZipFile.Open(path, ZipArchiveMode.Update))
            {
                var opf = zip.GetEntry("OEBPS/content.opf");
                string content;

                using (var reader = new StreamReader(opf.Open()))
                {
                    content = reader.ReadToEnd();
                }

                opf.Delete();

                using (var writer = new StreamWriter(zip.CreateEntry("OEBPS/content.opf").Open()))
                {
                    writer.Write(content.Replace("<manifest>", "<manifest><item id=\"css\" href=\"style.css\" media-type=\"text/css\"/>"));
                }

                using (var writer = new StreamWriter(zip.CreateEntry("OEBPS/style.css").Open()))
                {
                    writer.Write("div::before { content: \"Translation note\"; }");
                }
            }

            Subject.ConvertToCbz(path).Should().BeNull();
        }

        [Test]
        public void should_convert_epub_with_plain_svg_wrapper()
        {
            var path = GivenEpub("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 150\"><image width=\"100\" height=\"150\" xlink:href=\"i0.jpg\"/></svg>");

            Subject.ConvertToCbz(path).Should().NotBeNull();
        }

        [Test]
        public void should_not_convert_epub_with_cropping_svg_wrapper()
        {
            var path = GivenEpub("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 50 150\"><image width=\"100\" height=\"150\" xlink:href=\"i0.jpg\"/></svg>");

            Subject.ConvertToCbz(path).Should().BeNull();
        }

        [Test]
        public void should_not_convert_epub_with_oversized_page()
        {
            var path = GivenEpub("<div><img src=\"i0.jpg\"/></div><!--" + new string('x', 3 * 1024 * 1024) + "-->");

            Subject.ConvertToCbz(path).Should().BeNull();
        }
    }
}
