using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicInfoFormatterFixture : TestBase
    {
        [TestCase(ComicColorProfile.StandardRGB, "Color")]
        [TestCase(ComicColorProfile.Grayscale, "B&W")]
        [TestCase(ComicColorProfile.PartialColor, "Partial Color")]
        [TestCase(ComicColorProfile.Unknown, "Unknown")]
        public void should_format_color_profile(ComicColorProfile profile, string expected)
        {
            ComicInfoFormatter.FormatColorProfile(new ComicMediaInfoModel { ColorProfile = profile }).Should().Be(expected);
        }

        [TestCase(ComicColorProfile.StandardRGB, "Color")]
        [TestCase(ComicColorProfile.Grayscale, "Grayscale")]
        [TestCase(ComicColorProfile.PartialColor, "Partial Color")]
        [TestCase(ComicColorProfile.Unknown, "Unknown")]
        public void should_format_color_space(ComicColorProfile profile, string expected)
        {
            ComicInfoFormatter.FormatColorSpace(new ComicMediaInfoModel { ColorProfile = profile }).Should().Be(expected);
        }
    }
}
