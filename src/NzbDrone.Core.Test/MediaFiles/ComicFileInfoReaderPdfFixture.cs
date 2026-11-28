using System;
using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Quality;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.MediaFiles.MediaInfo;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderPdfFixture : CoreTest<ComicFileInfoReader>
    {
        [SetUp]
        public void SetupPdfReader()
        {
            Mocker.GivenComicInfoReaders();

            Mocker.GivenPdfReader();
        }

        private static readonly PdfRectangle A4 = new(0, 0, 595, 842);

        private string _pdfPath;

        private void GivenPdf(Action<PdfPageBuilder, PdfDocumentBuilder.AddedFont> buildPage)
        {
            var builder = new PdfDocumentBuilder();
            var font = builder.AddStandard14Font(Standard14Font.Helvetica);

            for (var i = 0; i < 4; i++)
            {
                buildPage(builder.AddPage(595, 842), font);
            }

            GivenPdfFile(builder.Build());
        }

        private void GivenPdfFile(byte[] pdf)
        {
            _pdfPath = GetTempFilePath() + ".pdf";
            File.WriteAllBytes(_pdfPath, pdf);

            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.FileExists(_pdfPath))
                .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.OpenReadStream(_pdfPath))
                .Returns(() => new FileStream(_pdfPath, FileMode.Open, FileAccess.Read));
        }

        private static byte[] Jpeg(int width, int height)
        {
            using var image = new Image<Rgb24>(width, height, new Rgb24(200, 120, 40));
            using var stream = new MemoryStream();
            image.SaveAsJpeg(stream);

            return stream.ToArray();
        }

        private static void Tiled(PdfPageBuilder page, int width, int height, int columns, int rows)
        {
            var tile = Jpeg(width / columns, height / rows);

            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    page.AddJpeg(tile, new PdfRectangle(595.0 * x / columns, 842.0 * (rows - y - 1) / rows, 595.0 * (x + 1) / columns, 842.0 * (rows - y) / rows));
                }
            }
        }

        [Test]
        public void should_read_full_page_image_size()
        {
            var jpeg = Jpeg(1654, 2339);
            GivenPdf((p, font) => p.AddJpeg(jpeg, A4));

            var result = Subject.GetComicInfo(_pdfPath);

            result.ImageWidth.Should().Be(1654);
            result.ImageHeight.Should().Be(2339);
            result.IsVector.Should().BeFalse();
        }

        [Test]
        public void should_combine_tiles_into_page_size()
        {
            GivenPdf((p, font) => Tiled(p, 1656, 2340, 4, 4));

            var result = Subject.GetComicInfo(_pdfPath);

            result.ImageWidth.Should().Be(1656);
            result.ImageHeight.Should().Be(2340);
        }

        [Test]
        public void should_combine_strips_into_page_size()
        {
            GivenPdf((p, font) => Tiled(p, 1654, 2336, 1, 8));

            var result = Subject.GetComicInfo(_pdfPath);

            result.ImageWidth.Should().Be(1654);
            result.ImageHeight.Should().Be(2336);
            result.IsWebtoon.Should().BeFalse();
        }

        [Test]
        public void should_ignore_large_logo_on_page()
        {
            var page = Jpeg(1654, 2339);
            var logo = Jpeg(2000, 2000);
            GivenPdf((p, font) =>
            {
                p.AddJpeg(page, A4);
                p.AddJpeg(logo, new PdfRectangle(500, 760, 580, 830));
            });

            var result = Subject.GetComicInfo(_pdfPath);

            result.ImageWidth.Should().Be(1654);
            result.ImageHeight.Should().Be(2339);
        }

        [Test]
        public void should_keep_image_size_when_page_has_margins()
        {
            var jpeg = Jpeg(1240, 1754);
            GivenPdf((p, font) => p.AddJpeg(jpeg, new PdfRectangle(60, 85, 535, 757)));

            var result = Subject.GetComicInfo(_pdfPath);

            result.ImageWidth.Should().Be(1240);
            result.ImageHeight.Should().Be(1754);
        }

        [Test]
        public void should_treat_scan_with_text_layer_as_raster()
        {
            var jpeg = Jpeg(1654, 2339);
            GivenPdf((p, font) =>
            {
                p.AddJpeg(jpeg, A4);
                p.AddText("ocr text layer", 10, new PdfPoint(40, 800), font);
            });

            var result = Subject.GetComicInfo(_pdfPath);

            result.IsVector.Should().BeFalse();
            result.ImageWidth.Should().Be(1654);
        }

        [Test]
        public void should_detect_vector_pages()
        {
            GivenPdf((p, font) =>
            {
                p.DrawRectangle(new PdfPoint(40, 40), 515, 762, 2);
                p.AddText("Panel text", 24, new PdfPoint(60, 700), font);
            });

            var result = Subject.GetComicInfo(_pdfPath);
            var quality = Mocker.Resolve<AugmentQualityFromMediaInfo>().AugmentQuality(new LocalWork { MediaInfo = result }, null);

            result.IsVector.Should().BeTrue();
            quality.Resolution.Should().Be(ResolutionTier.Vector);
        }

        [Test]
        public void should_detect_vector_page_with_small_picture()
        {
            var jpeg = Jpeg(800, 600);
            GivenPdf((p, font) =>
            {
                p.AddJpeg(jpeg, new PdfRectangle(150, 500, 450, 725));
                p.DrawRectangle(new PdfPoint(40, 40), 515, 762, 2);
            });

            var result = Subject.GetComicInfo(_pdfPath);

            result.IsVector.Should().BeTrue();
        }

        [Test]
        public void should_combine_many_small_tiles_into_page_size()
        {
            GivenPdf((p, font) => Tiled(p, 2400, 3200, 8, 8));

            var result = Subject.GetComicInfo(_pdfPath);

            result.ImageWidth.Should().Be(2400);
            result.ImageHeight.Should().Be(3200);
        }

        [Test]
        public void should_not_treat_text_only_pages_as_vector()
        {
            GivenPdf((p, font) => p.AddText("Prose text only", 12, new PdfPoint(60, 700), font));

            var result = Subject.GetComicInfo(_pdfPath);

            result.IsVector.Should().BeFalse();
        }

        [Test]
        public void should_not_treat_white_background_as_vector()
        {
            GivenPdf((p, font) =>
            {
                p.SetTextAndFillColor(255, 255, 255);
                p.SetStrokeColor(255, 255, 255);
                p.DrawRectangle(new PdfPoint(0, 0), 595, 842, 0, true);
            });

            var result = Subject.GetComicInfo(_pdfPath);

            result.IsVector.Should().BeFalse();
        }

        [Test]
        public void should_not_count_overlapping_images_twice()
        {
            var jpeg = Jpeg(800, 600);
            GivenPdf((p, font) =>
            {
                p.AddJpeg(jpeg, new PdfRectangle(0, 0, 595, 380));
                p.AddJpeg(jpeg, new PdfRectangle(0, 0, 595, 380));
                p.DrawRectangle(new PdfPoint(40, 40), 515, 762, 2);
            });

            var result = Subject.GetComicInfo(_pdfPath);

            result.IsVector.Should().BeTrue();
        }

        [Test]
        public void should_use_sharper_layer_of_two_layer_scan()
        {
            var background = Jpeg(827, 1170);
            var lineArt = Jpeg(2480, 3508);
            GivenPdf((p, font) =>
            {
                p.AddJpeg(background, A4);
                p.AddJpeg(lineArt, A4);
            });

            var result = Subject.GetComicInfo(_pdfPath);

            result.ImageWidth.Should().Be(2480);
            result.ImageHeight.Should().Be(3508);
        }

        [Test]
        public void should_measure_rotated_page_in_display_axes()
        {
            var jpeg = Jpeg(1654, 2339);
            GivenPdf((p, font) =>
            {
                p.SetRotation(new PageRotationDegrees(90));
                p.AddJpeg(jpeg, A4);
            });

            var result = Subject.GetComicInfo(_pdfPath);

            result.ImageWidth.Should().Be(2339);
            result.ImageHeight.Should().Be(1654);
        }

        [Test]
        public void should_not_treat_text_page_with_rules_as_vector()
        {
            GivenPdf((p, font) =>
            {
                p.DrawLine(new PdfPoint(40, 800), new PdfPoint(555, 800), 1);
                p.DrawLine(new PdfPoint(40, 40), new PdfPoint(555, 40), 1);
                p.AddText("Prose text only", 12, new PdfPoint(60, 700), font);
            });

            var result = Subject.GetComicInfo(_pdfPath);

            result.IsVector.Should().BeFalse();
        }

        [Test]
        public void should_read_layered_scan_with_jbig2_mask()
        {
            string Image(int width, int height, string extra) => $"<</Type/XObject/Subtype/Image/Width {width}/Height {height}{extra}/Length 4>>\nstream\njunk\nendstream";

            GivenPdfFile(ComicPdfSafetyFixture.BuildPdf(
                "q 595 0 0 842 0 0 cm /Bg Do Q q 595 0 0 842 0 0 cm /Fg Do Q",
                "<</XObject<</Bg 5 0 R/Fg 6 0 R>>>>",
                new[]
                {
                    Image(500, 750, "/ColorSpace/DeviceRGB/BitsPerComponent 8/Filter/JPXDecode"),
                    Image(1500, 2250, "/ColorSpace/DeviceRGB/BitsPerComponent 8/Filter/JPXDecode/SMask 7 0 R"),
                    Image(1500, 2250, "/ColorSpace/DeviceGray/BitsPerComponent 1/Filter/JBIG2Decode")
                },
                "0 0 595 842"));

            var result = Subject.GetComicInfo(_pdfPath);

            result.ImageWidth.Should().Be(1500);
            result.ImageHeight.Should().Be(2250);
            result.ImageFormat.Should().Be("PDF");
            result.ColorProfile.Should().Be(ComicColorProfile.Unknown);
            result.IsVector.Should().BeFalse();
        }
    }
}
