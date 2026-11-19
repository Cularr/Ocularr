using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats.Specifications.TranslationSpecification
{
    [TestFixture]
    public class TranslationSpecificationFixture : CoreTest<Core.CustomFormats.TranslationSpecification>
    {
        private static CustomFormatInput Input(TranslationType file, TranslationType title)
        {
            return new CustomFormatInput
            {
                ChapterInfo = new ParsedWorkInfo { TranslationType = title },
                TranslationType = file
            };
        }

        [TestCase(TranslationType.Fan, TranslationType.Unknown, true)]
        [TestCase(TranslationType.Fan, TranslationType.Machine, true)]
        [TestCase(TranslationType.Machine, TranslationType.Fan, false)]
        [TestCase(TranslationType.Unknown, TranslationType.Fan, true)]
        [TestCase(TranslationType.Unknown, TranslationType.Machine, false)]
        [TestCase(TranslationType.Unknown, TranslationType.Unknown, false)]
        public void should_match_fan_translation(TranslationType file, TranslationType title, bool expected)
        {
            Subject.Value = (int)ComicTranslation.Fan;

            Subject.IsSatisfiedBy(Input(file, title)).Should().Be(expected);
        }

        [TestCase(TranslationType.Machine, TranslationType.Unknown, true)]
        [TestCase(TranslationType.Fan, TranslationType.Machine, false)]
        [TestCase(TranslationType.Unknown, TranslationType.Machine, true)]
        [TestCase(TranslationType.Unknown, TranslationType.Unknown, false)]
        public void should_match_machine_translation(TranslationType file, TranslationType title, bool expected)
        {
            Subject.Value = (int)ComicTranslation.Machine;

            Subject.IsSatisfiedBy(Input(file, title)).Should().Be(expected);
        }

        [Test]
        public void should_negate()
        {
            Subject.Value = (int)ComicTranslation.Fan;
            Subject.Negate = true;

            Subject.IsSatisfiedBy(Input(TranslationType.Unknown, TranslationType.Unknown)).Should().BeTrue();
            Subject.IsSatisfiedBy(Input(TranslationType.Fan, TranslationType.Unknown)).Should().BeFalse();
        }

        [Test]
        public void should_not_match_without_chapter_info()
        {
            Subject.Value = (int)ComicTranslation.Fan;

            Subject.IsSatisfiedBy(new CustomFormatInput()).Should().BeFalse();
        }
    }
}
