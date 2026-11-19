using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats.Specifications.UpscaleSpecification
{
    [TestFixture]
    public class UpscaleSpecificationFixture : CoreTest<Core.CustomFormats.UpscaleSpecification>
    {
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, true, true)]
        [TestCase(false, false, false)]
        public void should_match_upscaled(bool file, bool title, bool expected)
        {
            var input = new CustomFormatInput { ChapterInfo = new ParsedWorkInfo { Upscaled = title }, IsUpscaled = file };

            Subject.IsSatisfiedBy(input).Should().Be(expected);
        }

        [Test]
        public void should_negate()
        {
            Subject.Negate = true;

            Subject.IsSatisfiedBy(new CustomFormatInput { ChapterInfo = new ParsedWorkInfo() }).Should().BeTrue();
            Subject.IsSatisfiedBy(new CustomFormatInput { ChapterInfo = new ParsedWorkInfo(), IsUpscaled = true }).Should().BeFalse();
        }
    }
}
