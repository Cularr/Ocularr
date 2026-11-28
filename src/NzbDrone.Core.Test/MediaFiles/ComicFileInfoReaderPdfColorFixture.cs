using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.MediaFiles.MediaInfo;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderPdfColorFixture : CoreTest<ComicFileInfoReader>
    {
        [SetUp]
        public void SetupPdfReader()
        {
            Mocker.GivenComicInfoReaders();

            Mocker.GivenPdfReader();
        }

        private static readonly PdfRectangle A4 = new(0, 0, 595, 842);

        private string _pdfPath;

        private void GivenPdf(Action<PdfPageBuilder> buildPage)
        {
            var builder = new PdfDocumentBuilder();
            builder.AddStandard14Font(Standard14Font.Helvetica);

            for (var i = 0; i < 4; i++)
            {
                buildPage(builder.AddPage(595, 842));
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

        [TestCase("/ColorSpace/DeviceGray/BitsPerComponent 8/Filter/JPXDecode")]
        [TestCase("/ColorSpace/DeviceGray/BitsPerComponent 1/Filter/JBIG2Decode")]
        [TestCase("/ColorSpace/DeviceGray/BitsPerComponent 1/Filter/CCITTFaxDecode")]
        [TestCase("/ImageMask true/BitsPerComponent 1/Filter/CCITTFaxDecode")]
        [TestCase("/ColorSpace[/CalGray<</WhitePoint[0.9505 1 1.089]>>]/BitsPerComponent 8/Filter/JPXDecode")]
        [TestCase("/ColorSpace[/ICCBased 6 0 R]/BitsPerComponent 8/Filter/JPXDecode")]
        public void should_read_gray_page_image_as_grayscale_without_decoding(string image)
        {
            GivenSingleImagePdf(image, "junk");

            Subject.GetComicInfo(_pdfPath).ColorProfile.Should().Be(ComicColorProfile.Grayscale);
        }

        [TestCase("/ColorSpace/DeviceRGB/BitsPerComponent 8/Filter/JPXDecode")]
        [TestCase("/ColorSpace[/Separation/Red/DeviceRGB<</FunctionType 2/Domain[0 1]/C0[1 1 1]/C1[1 0 0]/N 1>>]/BitsPerComponent 8/Filter/JPXDecode")]
        [TestCase("/ColorSpace[/DeviceN[/Red]/DeviceRGB<</FunctionType 2/Domain[0 1]/C0[1 1 1]/C1[1 0 0]/N 1>>]/BitsPerComponent 8/Filter/JPXDecode")]
        [TestCase("/ColorSpace/DeviceCMYK/BitsPerComponent 8/Filter/DCTDecode")]
        [TestCase("/ColorSpace/DeviceRGB/BitsPerComponent 8/Filter[/FlateDecode/DCTDecode]")]
        public void should_read_undecodable_color_page_image_as_unknown(string image)
        {
            GivenSingleImagePdf(image, "junk");

            Subject.GetComicInfo(_pdfPath).ColorProfile.Should().Be(ComicColorProfile.Unknown);
        }

        [Test]
        public void should_not_classify_page_by_one_of_several_large_tiles()
        {
            var gray = RgbJpeg(128, 128, 128);
            var color = RgbJpeg(200, 120, 40);
            GivenPdf(p =>
            {
                p.AddJpeg(gray, new PdfRectangle(0, 421, 595, 842));
                p.AddJpeg(color, new PdfRectangle(0, 0, 595, 421));
            });

            Subject.GetComicInfo(_pdfPath).ColorProfile.Should().Be(ComicColorProfile.Unknown);
        }

        [Test]
        public void should_classify_page_by_main_image_beside_small_logo()
        {
            var gray = RgbJpeg(128, 128, 128);
            var logo = RgbJpeg(200, 120, 40);
            GivenPdf(p =>
            {
                p.AddJpeg(gray, A4);
                p.AddJpeg(logo, new PdfRectangle(500, 760, 580, 830));
            });

            Subject.GetComicInfo(_pdfPath).ColorProfile.Should().Be(ComicColorProfile.Grayscale);
        }

        [TestCase(128, 128, 128, ComicColorProfile.Grayscale)]
        [TestCase(200, 120, 40, ComicColorProfile.StandardRGB)]
        public void should_classify_rgb_jpeg_page_by_pixels(byte red, byte green, byte blue, ComicColorProfile expected)
        {
            var jpeg = RgbJpeg(red, green, blue);
            GivenPdf(p => p.AddJpeg(jpeg, A4));

            Subject.GetComicInfo(_pdfPath).ColorProfile.Should().Be(expected);
        }

        [TestCase("A", "A", "A", ComicColorProfile.Grayscale)]
        [TestCase("~", "!", "!", ComicColorProfile.StandardRGB)]
        public void should_classify_plain_rgb_page_by_pixels(string red, string green, string blue, ComicColorProfile expected)
        {
            GivenSingleImagePdf("/ColorSpace/DeviceRGB/BitsPerComponent 8", Pixels(64, 96, _ => red + green + blue));

            Subject.GetComicInfo(_pdfPath).ColorProfile.Should().Be(expected);
        }

        private static byte[] RgbJpeg(byte red, byte green, byte blue)
        {
            using var image = new Image<Rgb24>(600, 900, new Rgb24(red, green, blue));
            using var stream = new MemoryStream();
            image.SaveAsJpeg(stream);

            return stream.ToArray();
        }

        private void GivenSingleImagePdf(string image, string data)
        {
            GivenPdfFile(ComicPdfSafetyFixture.BuildPdf(
                "q 595 0 0 842 0 0 cm /Im Do Q",
                "<</XObject<</Im 5 0 R>>>>",
                new[] { Image(64, 96, image, data), "<</N 1/Alternate/DeviceGray/Length 4>>\nstream\njunk\nendstream" },
                "0 0 595 842"));
        }

        private static string Image(int width, int height, string image, string data)
        {
            return $"<</Type/XObject/Subtype/Image/Width {width}/Height {height}{image}/Length {data.Length}>>\nstream\n{data}\nendstream";
        }

        private static string Pixels(int width, int height, Func<int, string> pixel)
        {
            return string.Concat(Enumerable.Range(0, width * height).Select(i => pixel(i % width)));
        }
    }
}
