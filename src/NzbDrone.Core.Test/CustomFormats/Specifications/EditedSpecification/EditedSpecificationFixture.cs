using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats.Specifications.EditedSpecification
{
    [TestFixture]
    public class EditedSpecificationFixture : CoreTest<Core.CustomFormats.EditedSpecification>
    {
        [TestCase(true, true)]
        [TestCase(false, false)]
        public void should_match_edited(bool edited, bool expected)
        {
            var input = new CustomFormatInput { ChapterInfo = new ParsedWorkInfo { Edited = edited } };

            Subject.IsSatisfiedBy(input).Should().Be(expected);
        }

        [Test]
        public void should_negate()
        {
            Subject.Negate = true;

            Subject.IsSatisfiedBy(new CustomFormatInput { ChapterInfo = new ParsedWorkInfo() }).Should().BeTrue();
            Subject.IsSatisfiedBy(new CustomFormatInput { ChapterInfo = new ParsedWorkInfo { Edited = true } }).Should().BeFalse();
        }
    }
}
