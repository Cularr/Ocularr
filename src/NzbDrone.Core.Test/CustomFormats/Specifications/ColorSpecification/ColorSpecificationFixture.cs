using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats.Specifications.ColorSpecification
{
    [TestFixture]
    public class ColorSpecificationFixture : CoreTest<Core.CustomFormats.ColorSpecification>
    {
        private static CustomFormatInput Input(ComicColorProfile profile, bool coloredEdition)
        {
            return new CustomFormatInput
            {
                ChapterInfo = new ParsedWorkInfo { ColoredEdition = coloredEdition },
                ColorProfile = profile
            };
        }

        [TestCase(ComicColorProfile.StandardRGB, false, true)]
        [TestCase(ComicColorProfile.AdobeRGB, false, true)]
        [TestCase(ComicColorProfile.WideGamut, false, true)]
        [TestCase(ComicColorProfile.CMYK, false, true)]
        [TestCase(ComicColorProfile.PartialColor, false, false)]
        [TestCase(ComicColorProfile.PartialColor, true, false)]
        [TestCase(ComicColorProfile.Grayscale, false, false)]
        [TestCase(ComicColorProfile.Grayscale, true, false)]
        [TestCase(ComicColorProfile.Unknown, true, true)]
        [TestCase(ComicColorProfile.Unknown, false, false)]
        public void should_match_color(ComicColorProfile profile, bool coloredEdition, bool expected)
        {
            Subject.Value = (int)ComicColor.Color;

            Subject.IsSatisfiedBy(Input(profile, coloredEdition)).Should().Be(expected);
        }

        [TestCase(ComicColorProfile.Grayscale, false, true)]
        [TestCase(ComicColorProfile.Grayscale, true, true)]
        [TestCase(ComicColorProfile.StandardRGB, false, false)]
        [TestCase(ComicColorProfile.AdobeRGB, false, false)]
        [TestCase(ComicColorProfile.WideGamut, false, false)]
        [TestCase(ComicColorProfile.CMYK, false, false)]
        [TestCase(ComicColorProfile.PartialColor, false, false)]
        [TestCase(ComicColorProfile.Unknown, false, false)]
        [TestCase(ComicColorProfile.Unknown, true, false)]
        public void should_match_grayscale(ComicColorProfile profile, bool coloredEdition, bool expected)
        {
            Subject.Value = (int)ComicColor.Grayscale;

            Subject.IsSatisfiedBy(Input(profile, coloredEdition)).Should().Be(expected);
        }

        [TestCase(ComicColorProfile.PartialColor, false, true)]
        [TestCase(ComicColorProfile.PartialColor, true, true)]
        [TestCase(ComicColorProfile.StandardRGB, false, false)]
        [TestCase(ComicColorProfile.AdobeRGB, false, false)]
        [TestCase(ComicColorProfile.WideGamut, false, false)]
        [TestCase(ComicColorProfile.CMYK, false, false)]
        [TestCase(ComicColorProfile.Grayscale, false, false)]
        [TestCase(ComicColorProfile.Unknown, false, false)]
        [TestCase(ComicColorProfile.Unknown, true, false)]
        public void should_match_partial_color(ComicColorProfile profile, bool coloredEdition, bool expected)
        {
            Subject.Value = (int)ComicColor.PartialColor;

            Subject.IsSatisfiedBy(Input(profile, coloredEdition)).Should().Be(expected);
        }

        [Test]
        public void should_validate_partial_color()
        {
            Subject.Value = (int)ComicColor.PartialColor;

            Subject.Validate().IsValid.Should().BeTrue();
        }

        [Test]
        public void should_negate()
        {
            Subject.Value = (int)ComicColor.Color;
            Subject.Negate = true;

            Subject.IsSatisfiedBy(Input(ComicColorProfile.Grayscale, false)).Should().BeTrue();
            Subject.IsSatisfiedBy(Input(ComicColorProfile.StandardRGB, false)).Should().BeFalse();
        }

        [Test]
        public void should_not_match_without_chapter_info()
        {
            Subject.Value = (int)ComicColor.Color;

            Subject.IsSatisfiedBy(new CustomFormatInput()).Should().BeFalse();
        }
    }
}
