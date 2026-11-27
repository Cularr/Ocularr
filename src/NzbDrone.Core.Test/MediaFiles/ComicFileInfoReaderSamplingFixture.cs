using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderSamplingFixture : ComicFileInfoReaderFixtureBase
    {
        [Test]
        public void should_detect_grayscale_when_majority_of_samples_are_grayscale()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            // Set up 7 image entries
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["page1.jpg", "page2.jpg", "page3.jpg", "page4.jpg", "page5.jpg", "page6.jpg", "page7.jpg"]);

            // Create mock streams for images
            var grayBytes = CreateGrayscaleJpegBytes();
            var colorBytes = CreateColorJpegBytes();

            // Pages 2-6 are sampled: 4 grayscale, 1 color - majority grayscale
            GivenEntry("page1.jpg", () => new MemoryStream(grayBytes));
            GivenEntry("page2.jpg", () => new MemoryStream(grayBytes));
            GivenEntry("page3.jpg", () => new MemoryStream(grayBytes));
            GivenEntry("page4.jpg", () => new MemoryStream(colorBytes));
            GivenEntry("page5.jpg", () => new MemoryStream(grayBytes));
            GivenEntry("page6.jpg", () => new MemoryStream(grayBytes));
            GivenEntry("page7.jpg", () => new MemoryStream(grayBytes));

            var result = Subject.GetComicInfo(ArchivePath);

            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        public void should_detect_color_when_majority_of_samples_are_color()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            // Set up 7 image entries
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["page1.jpg", "page2.jpg", "page3.jpg", "page4.jpg", "page5.jpg", "page6.jpg", "page7.jpg"]);

            var grayBytes = CreateGrayscaleJpegBytes();
            var colorBytes = CreateColorJpegBytes();

            // Pages 2-6 are sampled: 4 color, 1 grayscale - majority color
            GivenEntry("page1.jpg", () => new MemoryStream(colorBytes));
            GivenEntry("page2.jpg", () => new MemoryStream(colorBytes));
            GivenEntry("page3.jpg", () => new MemoryStream(colorBytes));
            GivenEntry("page4.jpg", () => new MemoryStream(grayBytes));
            GivenEntry("page5.jpg", () => new MemoryStream(colorBytes));
            GivenEntry("page6.jpg", () => new MemoryStream(colorBytes));
            GivenEntry("page7.jpg", () => new MemoryStream(colorBytes));

            var result = Subject.GetComicInfo(ArchivePath);

            result.ColorProfile.Should().Be(ComicColorProfile.StandardRGB);
        }

        [Test]
        public void should_use_dimensions_from_the_majority_quality_tier()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            // Set up 3 image entries (will sample first, middle, last)
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["cover.jpg", "page1.jpg", "page2.jpg"]);

            // First image is cover (different size: 600x900)
            var coverBytes = CreateColorJpegBytes(600, 900);

            // Second image is typical content page (800x1200)
            var pageBytes = CreateColorJpegBytes(800, 1200);

            GivenEntry("cover.jpg", () => new MemoryStream(coverBytes));
            GivenEntry("page1.jpg", () => new MemoryStream(pageBytes));
            GivenEntry("page2.jpg", () => new MemoryStream(pageBytes));

            var result = Subject.GetComicInfo(ArchivePath);

            // The two content pages outvote the differently sized cover.
            result.ImageWidth.Should().Be(800);
            result.ImageHeight.Should().Be(1200);
        }

        [Test]
        public void should_select_most_common_image_format()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            // All three entries are sampled; two JPEGs form the majority.
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["page1.png", "page2.jpg", "page3.jpg"]);

            var pngBytes = CreateColorPngBytes();
            var jpgBytes = CreateColorJpegBytes();

            // 2 JPG, 1 PNG - majority JPG
            GivenEntry("page1.png", () => new MemoryStream(pngBytes));
            GivenEntry("page2.jpg", () => new MemoryStream(jpgBytes));
            GivenEntry("page3.jpg", () => new MemoryStream(jpgBytes));
            var result = Subject.GetComicInfo(ArchivePath);

            result.ImageFormat.Should().BeEquivalentTo("Jpeg");
        }

        [Test]
        public void should_use_first_valid_sample_dimensions_when_only_one_sample_is_readable()
        {
            var comicInfo = new ComicInfoModel { Series = "Test" };

            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo });

            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.GetImageEntries(ArchivePath))
                .Returns(["page1.jpg", "page2.jpg", "page3.jpg"]);

            var pageBytes = CreateColorJpegBytes(640, 960);

            GivenEntry("page1.jpg", () => new MemoryStream(pageBytes));
            GivenEntry("page2.jpg", () => throw new InvalidOperationException("bad image stream"));
            GivenEntry("page3.jpg", () => new MemoryStream([1, 2, 3, 4]));

            var result = Subject.GetComicInfo(ArchivePath);

            result.ImageWidth.Should().Be(640);
            result.ImageHeight.Should().Be(960);
            result.ImageFormat.Should().BeEquivalentTo("Jpeg");
        }

        [Test]
        public void should_detect_webtoon_when_art_continues_across_pages()
        {
            GivenArchivePages(SliceStrip(800, 1500, 1650, 1800, 2000, 1450, 1700, 2100, 1550, 1900, 1600, 1750, 1500));

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsWebtoon.Should().BeTrue();
            ComicPageLayout.GetTier(result.ImageHeight, result.ImageWidth, result.IsWebtoon).Should().Be(ResolutionTier.LQ);
        }

        [Test]
        public void should_detect_webtoon_when_first_and_last_pages_differ()
        {
            var pages = SliceStrip(800, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200);
            pages[0] = CreateColorJpegBytes(1600, 2400);
            pages[^1] = CreateColorJpegBytes(1000, 600);
            GivenArchivePages(pages);

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsWebtoon.Should().BeTrue();
            result.ImageWidth.Should().Be(800);
        }

        [Test]
        public void should_detect_webtoon_when_pages_are_long_strips()
        {
            GivenArchivePages(SliceStrip(720, 9000, 9000, 9000));

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsWebtoon.Should().BeTrue();
        }

        [Test]
        public void should_not_detect_webtoon_for_separate_manga_pages()
        {
            GivenArchivePages(Enumerable.Range(0, 40).Select(i => CreatePageBytes(1500, 2250, i % 2 == 0)).ToArray());

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsWebtoon.Should().BeFalse();
            ComicPageLayout.GetTier(result.ImageHeight, result.ImageWidth, result.IsWebtoon).Should().Be(ResolutionTier.HQ);
        }

        [Test]
        public void should_not_detect_webtoon_for_manga_with_spreads()
        {
            GivenArchivePages(Enumerable.Range(0, 40).Select(i => CreatePageBytes(i % 5 == 0 ? 3000 : 1500, 2250, i % 2 == 0)).ToArray());

            var result = Subject.GetComicInfo(ArchivePath);

            result.IsWebtoon.Should().BeFalse();
        }

        [Test]
        public void should_sample_epub_images_in_reading_order()
        {
            var pages = SliceStrip(800, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200, 1200);
            var path = Path.Combine(TempFolder, "strip.epub");

            using (var epub = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                var spine = string.Concat(pages.Select((_, i) => $"<itemref idref=\"p{i}\"/>"));
                var manifest = string.Concat(pages.Select((_, i) => $"<item id=\"p{i}\" href=\"text/p{i}.xhtml\" media-type=\"application/xhtml+xml\"/>")) +
                               string.Concat(pages.Select((_, i) => $"<item id=\"i{i}\" href=\"images/i{i}.png\" media-type=\"image/png\"/>").Reverse());

                WriteEntry(epub, "mimetype", "application/epub+zip", CompressionLevel.NoCompression);
                WriteEntry(epub, "META-INF/container.xml", "<?xml version=\"1.0\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"OEBPS/content.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>");
                WriteEntry(epub, "OEBPS/content.opf", $"<?xml version=\"1.0\"?><package xmlns=\"http://www.idpf.org/2007/opf\" version=\"3.0\" unique-identifier=\"id\"><metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:identifier id=\"id\">strip</dc:identifier><dc:title>Strip</dc:title><dc:language>en</dc:language></metadata><manifest><item id=\"nav\" href=\"nav.xhtml\" media-type=\"application/xhtml+xml\" properties=\"nav\"/>{manifest}</manifest><spine>{spine}</spine></package>");

                WriteEntry(epub, "OEBPS/nav.xhtml", "<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:epub=\"http://www.idpf.org/2007/ops\"><head><title>Nav</title></head><body><nav epub:type=\"toc\"><ol><li><a href=\"text/p0.xhtml\">Start</a></li></ol></nav></body></html>");

                for (var i = 0; i < pages.Length; i++)
                {
                    WriteEntry(epub, $"OEBPS/text/p{i}.xhtml", $"<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\"><head><title>{i}</title></head><body><img src=\"../images/i{i}.png\"/></body></html>");
                    using var stream = epub.CreateEntry($"OEBPS/images/i{i}.png").Open();
                    stream.Write(pages[i]);
                }
            }

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.OpenReadStream(path)).Returns(() => File.OpenRead(path));
            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetFileSize(path)).Returns(new FileInfo(path).Length);

            var result = Subject.GetComicInfo(path);

            result.IsWebtoon.Should().BeTrue();
        }

        [Test]
        public void should_count_epub_pages_by_images_when_one_document_holds_several_pages()
        {
            var pages = Enumerable.Range(0, 4).Select(_ => CreatePageBytes(1500, 2250, false)).ToArray();
            var path = Path.Combine(TempFolder, "multi.epub");

            using (var epub = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                var manifest = "<item id=\"p0\" href=\"text/p0.xhtml\" media-type=\"application/xhtml+xml\"/>" +
                               string.Concat(pages.Select((_, i) => $"<item id=\"i{i}\" href=\"images/i{i}.png\" media-type=\"image/png\"/>"));

                WriteEntry(epub, "mimetype", "application/epub+zip", CompressionLevel.NoCompression);
                WriteEntry(epub, "META-INF/container.xml", "<?xml version=\"1.0\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"OEBPS/content.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>");
                WriteEntry(epub, "OEBPS/content.opf", $"<?xml version=\"1.0\"?><package xmlns=\"http://www.idpf.org/2007/opf\" version=\"3.0\" unique-identifier=\"id\"><metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:identifier id=\"id\">multi</dc:identifier><dc:title>Multi</dc:title><dc:language>en</dc:language></metadata><manifest><item id=\"nav\" href=\"nav.xhtml\" media-type=\"application/xhtml+xml\" properties=\"nav\"/>{manifest}</manifest><spine><itemref idref=\"p0\"/></spine></package>");
                WriteEntry(epub, "OEBPS/nav.xhtml", "<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:epub=\"http://www.idpf.org/2007/ops\"><head><title>Nav</title></head><body><nav epub:type=\"toc\"><ol><li><a href=\"text/p0.xhtml\">Start</a></li></ol></nav></body></html>");
                WriteEntry(epub, "OEBPS/text/p0.xhtml", "<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\"><head><title>0</title></head><body>" + string.Concat(pages.Select((_, i) => $"<img src=\"../images/i{i}.png\"/>")) + "</body></html>");

                for (var i = 0; i < pages.Length; i++)
                {
                    using var stream = epub.CreateEntry($"OEBPS/images/i{i}.png").Open();
                    stream.Write(pages[i]);
                }
            }

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.OpenReadStream(path)).Returns(() => File.OpenRead(path));
            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetFileSize(path)).Returns(new FileInfo(path).Length);

            Subject.GetComicInfo(path).PageCount.Should().Be(4);
        }

        [Test]
        public void should_count_epub_pages_that_repeat_the_same_image()
        {
            var page = CreatePageBytes(1500, 2250, false);
            var path = Path.Combine(TempFolder, "repeat.epub");

            using (var epub = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                var spine = string.Concat(Enumerable.Range(0, 3).Select(i => $"<itemref idref=\"p{i}\"/>"));
                var manifest = string.Concat(Enumerable.Range(0, 3).Select(i => $"<item id=\"p{i}\" href=\"text/p{i}.xhtml\" media-type=\"application/xhtml+xml\"/>")) +
                               "<item id=\"i0\" href=\"images/page.png\" media-type=\"image/png\"/><item id=\"i1\" href=\"images/blank.png\" media-type=\"image/png\"/>";

                WriteEntry(epub, "mimetype", "application/epub+zip", CompressionLevel.NoCompression);
                WriteEntry(epub, "META-INF/container.xml", "<?xml version=\"1.0\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"OEBPS/content.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>");
                WriteEntry(epub, "OEBPS/content.opf", $"<?xml version=\"1.0\"?><package xmlns=\"http://www.idpf.org/2007/opf\" version=\"3.0\" unique-identifier=\"id\"><metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:identifier id=\"id\">repeat</dc:identifier><dc:title>Repeat</dc:title><dc:language>en</dc:language></metadata><manifest><item id=\"nav\" href=\"nav.xhtml\" media-type=\"application/xhtml+xml\" properties=\"nav\"/>{manifest}</manifest><spine>{spine}</spine></package>");
                WriteEntry(epub, "OEBPS/nav.xhtml", "<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:epub=\"http://www.idpf.org/2007/ops\"><head><title>Nav</title></head><body><nav epub:type=\"toc\"><ol><li><a href=\"text/p0.xhtml\">Start</a></li></ol></nav></body></html>");

                foreach (var (index, image) in new[] { (0, "page"), (1, "blank"), (2, "blank") })
                {
                    WriteEntry(epub, $"OEBPS/text/p{index}.xhtml", $"<?xml version=\"1.0\"?><html xmlns=\"http://www.w3.org/1999/xhtml\"><head><title>{index}</title></head><body><img src=\"../images/{image}.png\"/></body></html>");
                }

                foreach (var image in new[] { "page", "blank" })
                {
                    using var stream = epub.CreateEntry($"OEBPS/images/{image}.png").Open();
                    stream.Write(page);
                }
            }

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.OpenReadStream(path)).Returns(() => File.OpenRead(path));
            Mocker.GetMock<IDiskProvider>().Setup(d => d.GetFileSize(path)).Returns(new FileInfo(path).Length);

            Subject.GetComicInfo(path).PageCount.Should().Be(3);
        }
    }
}
