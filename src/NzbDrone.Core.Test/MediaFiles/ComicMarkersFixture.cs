using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicMarkersFixture : CoreTest
    {
        [Test]
        public void should_use_media_info_markers()
        {
            var markers = ComicMarkers.ForFile(new WorkFile
            {
                RelativePath = "Series Title v07.cbz",
                MediaInfo = new ComicMediaInfoModel { TranslationType = TranslationType.Fan, IsUpscaled = true, IsCoverToCover = true }
            });

            markers.TranslationType.Should().Be(TranslationType.Fan);
            markers.Upscaled.Should().BeTrue();
            markers.CoverToCover.Should().BeTrue();
        }

        [Test]
        public void should_use_name_markers_without_media_info()
        {
            var markers = ComicMarkers.ForFile(new WorkFile
            {
                SceneName = "Series Title v07 [MTL]",
                OriginalFilePath = "Series Title v01-v09 (Upscaled)/Series Title v07.cbz",
                RelativePath = "Series Title v07 (c2c).cbz"
            });

            markers.TranslationType.Should().Be(TranslationType.Machine);
            markers.Upscaled.Should().BeTrue();
            markers.CoverToCover.Should().BeTrue();
        }

        [Test]
        public void should_have_no_markers_for_plain_file()
        {
            var markers = ComicMarkers.ForFile(new WorkFile { RelativePath = "Series Title v07.cbz", MediaInfo = new ComicMediaInfoModel() });

            markers.TranslationType.Should().Be(TranslationType.Unknown);
            markers.Upscaled.Should().BeFalse();
            markers.CoverToCover.Should().BeFalse();
        }

        [TestCase("TCB Scans", TranslationType.Fan, true, true, "TCB Scans (Fan TL) (Upscaled) (c2c)")]
        [TestCase(null, TranslationType.Machine, false, false, "(MTL)")]
        [TestCase("Fan TL by TCB", TranslationType.Fan, false, false, "Fan TL by TCB")]
        [TestCase("Scanlated, waifu2x", TranslationType.Fan, true, false, "Scanlated, waifu2x")]
        [TestCase("Fan TL", TranslationType.Machine, false, false, "Fan TL (MTL)")]
        [TestCase("(MTL)", TranslationType.Fan, false, false, "(MTL) (Fan TL)")]
        [TestCase("(MTL) (Fan TL)", TranslationType.Fan, false, false, "(MTL) (Fan TL)")]
        [TestCase("300dpi scan", TranslationType.Unknown, false, false, "300dpi scan")]
        [TestCase(null, TranslationType.Unknown, false, false, null)]
        public void should_add_missing_markers_only(string text, TranslationType translation, bool upscaled, bool coverToCover, string expected)
        {
            var markers = new ComicMarkers { TranslationType = translation, Upscaled = upscaled, CoverToCover = coverToCover };

            markers.AddTo(text).Should().Be(expected);
        }
    }
}
