using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;
using SharpCompress.Archives;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    [NonParallelizable]
    public class ComicFileConverterFixture : CoreTest<ComicFileConverter>
    {
        private static readonly PdfRectangle A4 = new(0, 0, 595, 842);

        private string _media;
        private string _work;

        [OneTimeSetUp]
        public async Task PrepareMedia()
        {
            _media = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Media");
            await MediaFixtureStore.EnsureAvailable(_media, MediaFixtureCatalog.Load().Select(c => c.Path).ToArray(), MediaFixtureStore.DownloadRelease);
        }

        [SetUp]
        public void Setup()
        {
            _work = Path.Combine(TempFolder, "convert");
            Directory.CreateDirectory(_work);

            var disk = Mocker.GetMock<IDiskProvider>();
            disk.Setup(d => d.FileExists(It.IsAny<string>())).Returns((string p) => File.Exists(p));
            disk.Setup(d => d.FolderExists(It.IsAny<string>())).Returns((string p) => Directory.Exists(p));
            disk.Setup(d => d.GetFiles(It.IsAny<string>(), It.IsAny<bool>())).Returns((string p, bool r) => Directory.GetFiles(p, "*", r ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly));
            disk.Setup(d => d.OpenReadStream(It.IsAny<string>())).Returns((string p) => File.OpenRead(p));
            disk.Setup(d => d.OpenWriteStream(It.IsAny<string>())).Returns((string p) => File.Create(p));
            disk.Setup(d => d.DeleteFile(It.IsAny<string>())).Callback((string p) => File.Delete(p));
            disk.Setup(d => d.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>())).Callback((string s, string d, bool o) => File.Move(s, d, o));
            disk.Setup(d => d.GetFileSize(It.IsAny<string>())).Returns((string p) => new FileInfo(p).Length);
            disk.Setup(d => d.GetParentFolder(It.IsAny<string>())).Returns((string p) => Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(p)));

            GivenPdfReader();
            Mocker.SetConstant<IComicInfoXmlWriter>(new ComicInfoXmlWriter());
            Mocker.SetConstant<IComicArchiveService>(new ComicArchiveService(new ComicInfoXmlParser(TestLogger), new CoMetXmlParser(TestLogger), new ComicInfoXmlWriter(), new MetronInfoXmlParser(TestLogger), new MetronInfoXmlWriter(), disk.Object, Mocker.GetMock<IMediaFileAttributeService>().Object, TestLogger));
        }

        private string GivenFixture(string relative)
        {
            var source = Path.Combine(_media, relative);
            var path = Path.Combine(_work, Path.GetFileName(relative));

            if (Directory.Exists(source))
            {
                Directory.CreateDirectory(path);

                foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
                {
                    var target = Path.Combine(path, Path.GetRelativePath(source, file));
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(file, target);
                }
            }
            else
            {
                File.Copy(source, path);
            }

            return path;
        }

        private static Dictionary<string, string> ArchiveHashes(string path)
        {
            using var archive = ArchiveFactory.OpenArchive(path);

            return archive.Entries.Where(e => !e.IsDirectory && ComicArchiveService.IsImageEntry(e.Key))
                .ToDictionary(e => e.Key.Replace('\\', '/'), e =>
                {
                    using var stream = e.OpenEntryStream();
                    return Convert.ToHexString(SHA256.HashData(stream));
                });
        }

        private static List<string> ZipPageHashes(string path)
        {
            using var zip = ZipFile.OpenRead(path);

            return zip.Entries.Where(e => ComicArchiveService.IsImageEntry(e.FullName))
                .OrderBy(e => e.FullName, StringComparer.Ordinal)
                .Select(e =>
                {
                    using var stream = e.Open();
                    return Convert.ToHexString(SHA256.HashData(stream));
                })
                .ToList();
        }

        private static byte[] Jpeg(int width, int height, byte shade)
        {
            using var image = new Image<Rgb24>(width, height, new Rgb24(shade, 120, 40));
            using var stream = new MemoryStream();
            image.SaveAsJpeg(stream);

            return stream.ToArray();
        }

        [TestCase("ArchiveFormats/format_cbr.cbr")]
        [TestCase("ArchiveFormats/format_cb7.cb7")]
        [TestCase("ArchiveFormats/format_cbt.cbt")]
        [TestCase("ArchiveFormats/format_rar.rar")]
        [TestCase("ArchiveFormats/format_tar.tar")]
        [TestCase("ArchiveFormatSpecific/RAR/rar5_solid.cbr")]
        [TestCase("ArchiveFormatSpecific/Legacy/T01.cb7")]
        public void should_repack_archive_without_changing_pages(string fixture)
        {
            var path = GivenFixture(fixture);
            var expected = ArchiveHashes(path);

            var result = Subject.ConvertToCbz(path);

            result.Should().Be(Path.ChangeExtension(path, ".cbz"));
            ArchiveHashes(result).Should().BeEquivalentTo(expected);
            File.Exists(result + ".partial").Should().BeFalse();
        }

        [Test]
        public void should_keep_comic_info_when_repacking()
        {
            var path = GivenFixture("ArchiveFormatSpecific/Legacy/T01.cbr");
            var expected = Mocker.Resolve<IComicArchiveService>().ExtractComicInfo(path);

            var result = Subject.ConvertToCbz(path);

            expected.Should().NotBeNull();
            Mocker.Resolve<IComicArchiveService>().ExtractComicInfo(result).Should().BeEquivalentTo(expected);
        }

        [Test]
        public void should_repack_folder()
        {
            var path = GivenFixture("ArchiveFormats/format_folder");
            var expected = Directory.GetFiles(path, "*", SearchOption.AllDirectories)
                .Where(f => ComicArchiveService.IsImageEntry(f))
                .ToDictionary(f => Path.GetRelativePath(path, f).Replace('\\', '/'), f => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))));

            var result = Subject.ConvertToCbz(path);

            result.Should().Be(path + ".cbz");
            ArchiveHashes(result).Should().BeEquivalentTo(expected);
        }

        [Test]
        public void should_not_convert_zip_archives()
        {
            var path = GivenFixture("ArchiveFormats/format_cbz.cbz");

            Subject.ConvertToCbz(path).Should().BeNull();
        }

        [Test]
        public void should_leave_encrypted_archive_untouched()
        {
            var path = GivenFixture("ArchiveFormatSpecific/RAR/rar5_encrypted_data.cbr");

            Subject.ConvertToCbz(path).Should().BeNull();

            File.Exists(path).Should().BeTrue();
            Directory.GetFiles(_work).Should().HaveCount(1);
        }

        [Test]
        public void should_not_overwrite_existing_cbz()
        {
            var path = GivenFixture("ArchiveFormats/format_cbr.cbr");
            File.WriteAllText(Path.ChangeExtension(path, ".cbz"), "existing");

            Subject.ConvertToCbz(path).Should().BeNull();

            File.ReadAllText(Path.ChangeExtension(path, ".cbz")).Should().Be("existing");
            ExceptionVerification.ExpectedWarns(1);
        }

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
            ZipPageHashes(result).Should().Equal(pages.Select(p => Convert.ToHexString(SHA256.HashData(p))));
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
            Mocker.Resolve<IComicArchiveService>().ExtractComicInfo(result).Title.Should().Be("Ocularr Diagnostic EPUB");

            using var epub = ZipFile.OpenRead(path);
            var expected = new[] { "OEBPS/i2.png", "OEBPS/i0.png", "OEBPS/i1.png" }.Select(n =>
            {
                using var stream = epub.GetEntry(n).Open();
                return Convert.ToHexString(SHA256.HashData(stream));
            });
            ZipPageHashes(result).Should().Equal(expected);
        }

        [Test]
        public void should_move_original_to_recycle_bin_and_update_file()
        {
            Mocker.GetMock<IUpdateComicInfo>().Setup(u => u.Update(It.IsAny<WorkFile>(), It.IsAny<Series>())).Returns(true);
            Mocker.GetMock<IConfigService>().SetupGet(c => c.ConvertToCbz).Returns(true);
            var path = GivenFixture("ArchiveFormats/format_cbr.cbr");
            var series = new Series { Path = _work };
            var workFile = new WorkFile { RelativePath = "format_cbr.cbr" };

            Subject.ConvertImported(workFile, series);

            workFile.RelativePath.Should().Be("format_cbr.cbz");
            workFile.Size.Should().Be(new FileInfo(Path.Combine(_work, "format_cbr.cbz")).Length);
            Mocker.GetMock<IRecycleBinProvider>().Verify(r => r.DeleteMedia(path, It.IsAny<string>()), Times.Once());
            Mocker.GetMock<IUpdateComicInfo>().Verify(u => u.Update(workFile, series), Times.Once());
        }

        [Test]
        public void should_not_convert_on_import_when_disabled()
        {
            GivenFixture("ArchiveFormats/format_cbr.cbr");
            var workFile = new WorkFile { RelativePath = "format_cbr.cbr" };

            Subject.ConvertImported(workFile, new Series { Path = _work });

            workFile.RelativePath.Should().Be("format_cbr.cbr");
            File.Exists(Path.Combine(_work, "format_cbr.cbz")).Should().BeFalse();
        }

        private string GivenTar(string name, params (string Key, byte[] Data)[] entries)
        {
            var path = Path.Combine(_work, name);

            using (var archive = SharpCompress.Archives.Tar.TarArchive.CreateArchive())
            {
                foreach (var (key, data) in entries)
                {
                    archive.AddEntry(key, new MemoryStream(data), true, data.Length);
                }

                archive.SaveTo(path, new SharpCompress.Writers.Tar.TarWriterOptions(SharpCompress.Common.CompressionType.None, true));
            }

            return path;
        }

        [Test]
        public void should_not_convert_archive_with_other_files()
        {
            var path = GivenTar("chapter.cbt", ("001.jpg", Jpeg(10, 10, 1)), ("credits.txt", new byte[] { 65 }));

            Subject.ConvertToCbz(path).Should().BeNull();
            Directory.GetFiles(_work).Should().HaveCount(1);
        }

        [Test]
        public void should_not_convert_archive_with_ambiguous_names()
        {
            var path = GivenTar("chapter.cbt", ("./001.jpg", Jpeg(10, 10, 1)), ("001.jpg", Jpeg(10, 10, 2)));

            Subject.ConvertToCbz(path).Should().BeNull();
        }

        [Test]
        public void should_keep_metadata_under_standard_name()
        {
            var path = GivenTar("chapter.cbt", ("001.jpg", Jpeg(10, 10, 1)), ("comicinfo.xml", System.Text.Encoding.UTF8.GetBytes("<ComicInfo><Title>Kept</Title></ComicInfo>")));

            var result = Subject.ConvertToCbz(path);

            using var zip = ZipFile.OpenRead(result);
            zip.Entries.Select(e => e.FullName).Should().BeEquivalentTo("001.jpg", "ComicInfo.xml");
        }

        [Test]
        public void should_append_extension_to_folder_without_comic_folder_extension()
        {
            var path = Path.Combine(_work, "Ch. 2.5");
            Directory.CreateDirectory(path);
            File.WriteAllBytes(Path.Combine(path, "001.jpg"), Jpeg(10, 10, 1));

            Subject.ConvertToCbz(path).Should().Be(path + ".cbz");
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

            Mocker.Resolve<IComicArchiveService>().ExtractComicInfo(result).Title.Should().Be("Chapter Title");
        }

        [Test]
        public void should_keep_original_when_recycling_fails()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.ConvertToCbz).Returns(true);
            Mocker.GetMock<IRecycleBinProvider>().Setup(r => r.DeleteMedia(It.IsAny<string>(), It.IsAny<string>())).Throws(new IOException("locked"));
            var path = GivenFixture("ArchiveFormats/format_cbr.cbr");
            var workFile = new WorkFile { RelativePath = "format_cbr.cbr" };

            Subject.ConvertImported(workFile, new Series { Path = _work });

            workFile.RelativePath.Should().Be("format_cbr.cbr");
            File.Exists(path).Should().BeTrue();
            File.Exists(Path.ChangeExtension(path, ".cbz")).Should().BeFalse();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_cbz_when_folder_was_partly_recycled()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.ConvertToCbz).Returns(true);
            var path = GivenFixture("ArchiveFormats/format_folder");
            Mocker.GetMock<IRecycleBinProvider>()
                  .Setup(r => r.DeleteMedia(path, It.IsAny<string>()))
                  .Callback((string p, string s) => File.Delete(Directory.GetFiles(p, "*.*", SearchOption.AllDirectories).First(ComicArchiveService.IsImageEntry)))
                  .Throws(new IOException("disk full"));
            var workFile = new WorkFile { RelativePath = "format_folder" };

            Subject.ConvertImported(workFile, new Series { Path = _work });

            workFile.RelativePath.Should().Be("format_folder.cbz");
            File.Exists(path + ".cbz").Should().BeTrue();
            ExceptionVerification.ExpectedWarns(1);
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

        private string GivenEpub(string body)
        {
            var path = Path.Combine(_work, "book.epub");

            using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                void Add(string name, string text)
                {
                    using var writer = new StreamWriter(zip.CreateEntry(name).Open());
                    writer.Write(text);
                }

                Add("mimetype", "application/epub+zip");
                Add("META-INF/container.xml", "<?xml version=\"1.0\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"OEBPS/content.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>");
                Add("OEBPS/content.opf", "<package xmlns=\"http://www.idpf.org/2007/opf\" version=\"2.0\" unique-identifier=\"uid\"><metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:identifier id=\"uid\">x</dc:identifier><dc:title>Book</dc:title><dc:language>en</dc:language></metadata><manifest><item id=\"p0\" href=\"p0.xhtml\" media-type=\"application/xhtml+xml\"/><item id=\"i0\" href=\"i0.jpg\" media-type=\"image/jpeg\"/><item id=\"ncx\" href=\"toc.ncx\" media-type=\"application/x-dtbncx+xml\"/></manifest><spine toc=\"ncx\"><itemref idref=\"p0\"/></spine></package>");
                Add("OEBPS/toc.ncx", "<ncx xmlns=\"http://www.daisy.org/z3986/2005/ncx/\" version=\"2005-1\"><head/><docTitle><text>Book</text></docTitle><navMap><navPoint id=\"n0\" playOrder=\"1\"><navLabel><text>p</text></navLabel><content src=\"p0.xhtml\"/></navPoint></navMap></ncx>");
                Add("OEBPS/p0.xhtml", "<html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:xlink=\"http://www.w3.org/1999/xlink\"><head><title>p</title></head><body>" + body + "</body></html>");

                using var image = zip.CreateEntry("OEBPS/i0.jpg").Open();
                image.Write(Jpeg(100, 150, 1));
            }

            return path;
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
        public void should_not_convert_when_output_would_exceed_free_space()
        {
            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetAvailableSpace(It.IsAny<string>())).Returns((100L * 1024 * 1024) + 10);
            var path = GivenTar("chapter.cbt", ("001.jpg", Jpeg(100, 100, 1)));

            Subject.ConvertToCbz(path).Should().BeNull();
            Directory.GetFiles(_work).Should().HaveCount(1);
        }

        [Test]
        [Platform(Exclude = "Win")]
        public void should_not_follow_symlinks_in_folders()
        {
            var outside = Path.Combine(TempFolder, "outside.jpg");
            File.WriteAllBytes(outside, Jpeg(10, 10, 1));
            var path = Path.Combine(_work, "Ch. 3");
            Directory.CreateDirectory(path);
            File.WriteAllBytes(Path.Combine(path, "001.jpg"), Jpeg(10, 10, 2));
            File.CreateSymbolicLink(Path.Combine(path, "002.jpg"), outside);

            Subject.ConvertToCbz(path).Should().BeNull();
            File.Exists(path + ".cbz").Should().BeFalse();
        }

        [Test]
        public void should_not_convert_epub_with_oversized_page()
        {
            var path = GivenEpub("<div><img src=\"i0.jpg\"/></div><!--" + new string('x', 3 * 1024 * 1024) + "-->");

            Subject.ConvertToCbz(path).Should().BeNull();
        }
    }
}
