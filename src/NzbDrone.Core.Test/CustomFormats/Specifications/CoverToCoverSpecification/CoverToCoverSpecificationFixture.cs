using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats.Specifications.CoverToCoverSpecification
{
    [TestFixture]
    public class CoverToCoverSpecificationFixture : CoreTest<Core.CustomFormats.CoverToCoverSpecification>
    {
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, false)]
        public void should_match_cover_to_cover(bool file, bool title, bool expected)
        {
            var input = new CustomFormatInput { ChapterInfo = new ParsedWorkInfo { CoverToCover = title }, IsCoverToCover = file };

            Subject.IsSatisfiedBy(input).Should().Be(expected);
        }

        [Test]
        public void should_negate()
        {
            Subject.Negate = true;

            Subject.IsSatisfiedBy(new CustomFormatInput { ChapterInfo = new ParsedWorkInfo() }).Should().BeTrue();
            Subject.IsSatisfiedBy(new CustomFormatInput { ChapterInfo = new ParsedWorkInfo(), IsCoverToCover = true }).Should().BeFalse();
        }
    }
}
