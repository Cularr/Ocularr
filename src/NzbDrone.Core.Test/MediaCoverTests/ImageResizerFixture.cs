using System;
using System.IO;
using FluentAssertions;
using Moq;
using NLog;
using NLog.Targets;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.MediaFiles;

namespace NzbDrone.Core.Test.MediaCoverTests
{
    [TestFixture]
    public class ImageResizerFixture : CoreTest<MediaCover.ImageResizer>
    {
        [SetUp]
        public void SetUp()
        {
            if (PlatformInfo.GetVersion() < new Version(5, 8))
            {
                Assert.Inconclusive("Not supported on Mono < 5.8");
            }

            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.FileExists(It.IsAny<string>()))
                  .Returns<string>(s => File.Exists(s));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.DeleteFile(It.IsAny<string>()))
                  .Callback<string>(s => File.Delete(s));

            Mocker.SetConstant<IPlatformInfo>(Mocker.Resolve<PlatformInfo>());
            Mocker.GivenVipsImageService();
        }

        [Test]
        public void should_resize_image()
        {
            var mainFile = Path.Combine(TempFolder, "logo.png");
            var resizedFile = Path.Combine(TempFolder, "logo-170.png");

            File.Copy(GetTestPath("Files/1024.png"), mainFile);

            Subject.Resize(mainFile, resizedFile, 170);

            var fileInfo = new FileInfo(resizedFile);
            fileInfo.Exists.Should().BeTrue();
            fileInfo.Length.Should().BeInRange(1000, 30000);

            using (var image = NetVips.Image.NewFromFile(resizedFile))
            {
                image.Height.Should().Be(170);
                image.Width.Should().Be(170);
            }
        }

        [Test]
        public void should_resize_jpeg_cover_to_height_at_quality_92()
        {
            var mainFile = Path.Combine(TempFolder, "poster.jpg");
            var resizedFile = Path.Combine(TempFolder, "poster-250.jpg");

            File.WriteAllBytes(mainFile, new byte[] { 200, 120, 40 }.Repeat(300, 450).ToJpeg(300, 450, quality: 75));

            Subject.Resize(mainFile, resizedFile, 250);

            var resized = File.ReadAllBytes(resizedFile);

            using (var image = NetVips.Image.NewFromBuffer(resized))
            {
                image.Height.Should().Be(250);
                image.Width.Should().Be(167);
            }

            ComicJpegQuality.Read(resized).Should().Be(92);
        }

        [Test]
        public void should_not_keep_metadata_of_cover()
        {
            var mainFile = Path.Combine(TempFolder, "poster.png");
            var resizedFile = Path.Combine(TempFolder, "poster-250.png");

            using (var source = NetVips.Image.NewFromMemory(new byte[] { 200, 120, 40 }.Repeat(300, 450), 300, 450, 3, NetVips.Enums.BandFormat.Uchar).Mutate(m => m.Set(NetVips.GValue.GStrType, "png-comment-0-Title", "cover")))
            {
                source.WriteToFile(mainFile);
            }

            using (var loaded = NetVips.Image.NewFromFile(mainFile))
            {
                loaded.Contains("png-comment-0-Title").Should().BeTrue();
            }

            Subject.Resize(mainFile, resizedFile, 250);

            using var image = NetVips.Image.NewFromFile(resizedFile);

            image.Height.Should().Be(250);
            image.Contains("png-comment-0-Title").Should().BeFalse();
        }

        [Test]
        public void should_not_read_embedded_profile_of_cmyk_cover()
        {
            var mainFile = Path.Combine(TempFolder, "poster.jpg");
            var resizedFile = Path.Combine(TempFolder, "poster-250.jpg");

            using (var cmyk = NetVips.Image.NewFromMemory(new byte[] { 0, 200, 200, 0 }.Repeat(300, 450), 300, 450, 4, NetVips.Enums.BandFormat.Uchar).Copy(interpretation: NetVips.Enums.Interpretation.Cmyk))
            {
                File.WriteAllBytes(mainFile, cmyk.JpegsaveBuffer().WithIccSegment());
            }

            var target = new MemoryTarget("libvips-cover-test") { Layout = "${message}" };
            var configuration = LogManager.Configuration;
            configuration.AddRule(LogLevel.Trace, LogLevel.Fatal, target, "*");
            LogManager.ReconfigExistingLoggers();

            try
            {
                Subject.Resize(mainFile, resizedFile, 250);
            }
            finally
            {
                configuration.RemoveTarget(target.Name);
                LogManager.ReconfigExistingLoggers();
            }

            target.Logs.Should().NotContain(l => l.Contains("profile", StringComparison.OrdinalIgnoreCase));

            using var image = NetVips.Image.NewFromFile(resizedFile);

            image.Height.Should().Be(250);
            image.Interpretation.Should().Be(NetVips.Enums.Interpretation.Srgb);
        }

        [Test]
        public void should_not_resize_svg_cover()
        {
            var mainFile = Path.Combine(TempFolder, "poster.svg");
            var resizedFile = Path.Combine(TempFolder, "poster-250.png");

            File.WriteAllText(mainFile, "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"300\" height=\"450\"><rect width=\"300\" height=\"450\" fill=\"red\"/></svg>");

            Assert.Throws<NotSupportedException>(() => Subject.Resize(mainFile, resizedFile, 250));

            File.Exists(resizedFile).Should().BeFalse();
        }

        [Test]
        public void should_resize_through_vips_image_service()
        {
            var service = new Mock<IVipsImageService>();
            Mocker.SetConstant(service.Object);

            Subject.Resize("poster.jpg", "poster-250.jpg", 250);

            service.Verify(v => v.Resize("poster.jpg", "poster-250.jpg", 250), Times.Once());
        }

        [Test]
        public void should_delete_file_if_failed()
        {
            var mainFile = Path.Combine(TempFolder, "junk.png");
            var resizedFile = Path.Combine(TempFolder, "junk-170.png");

            File.WriteAllText(mainFile, "Just some junk data that should make it throw an Exception.");

            Assert.Throws(Is.InstanceOf<Exception>(), () => Subject.Resize(mainFile, resizedFile, 170));

            File.Exists(resizedFile).Should().BeFalse();
        }
    }
}
