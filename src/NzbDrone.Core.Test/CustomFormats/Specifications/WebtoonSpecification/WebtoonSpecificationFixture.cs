using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats.Specifications.WebtoonSpecification
{
    [TestFixture]
    public class WebtoonSpecificationFixture : CoreTest<Core.CustomFormats.WebtoonSpecification>
    {
        [TestCase(true, false, true)]
        [TestCase(false, true, false)]
        [TestCase(null, true, true)]
        [TestCase(null, false, false)]
        public void should_match_webtoon(bool? file, bool title, bool expected)
        {
            var input = new CustomFormatInput { ChapterInfo = new ParsedWorkInfo { Webtoon = title }, IsWebtoon = file };

            Subject.IsSatisfiedBy(input).Should().Be(expected);
        }

        [Test]
        public void should_negate()
        {
            Subject.Negate = true;

            Subject.IsSatisfiedBy(new CustomFormatInput { ChapterInfo = new ParsedWorkInfo(), IsWebtoon = false }).Should().BeTrue();
            Subject.IsSatisfiedBy(new CustomFormatInput { ChapterInfo = new ParsedWorkInfo(), IsWebtoon = true }).Should().BeFalse();
        }
    }
}
