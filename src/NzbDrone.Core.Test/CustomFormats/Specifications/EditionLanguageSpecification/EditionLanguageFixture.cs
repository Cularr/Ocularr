using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats.Specifications.EditionLanguageSpecification
{
    [TestFixture]
    public class EditionLanguageFixture : CoreTest<Core.CustomFormats.EditionLanguageSpecification>
    {
        private static CustomFormatInput GivenRelease(Language editionLanguage, params Language[] languages)
        {
            return new CustomFormatInput
            {
                Languages = new List<Language>(languages),
                EditionLanguage = new Lazy<Language>(() => editionLanguage)
            };
        }

        [Test]
        public void should_match_release_in_edition_language()
        {
            Subject.IsSatisfiedBy(GivenRelease(Language.German, Language.German)).Should().BeTrue();
        }

        [Test]
        public void should_match_multi_language_release_with_edition_language()
        {
            Subject.IsSatisfiedBy(GivenRelease(Language.German, Language.English, Language.German)).Should().BeTrue();
        }

        [Test]
        public void should_not_match_release_in_other_language()
        {
            Subject.IsSatisfiedBy(GivenRelease(Language.German, Language.English)).Should().BeFalse();
        }

        [Test]
        public void should_not_match_edition_with_unknown_language()
        {
            Subject.IsSatisfiedBy(GivenRelease(Language.Unknown, Language.Unknown)).Should().BeFalse();
        }

        [Test]
        public void should_not_match_without_edition()
        {
            Subject.IsSatisfiedBy(GivenRelease(null, Language.German)).Should().BeFalse();
        }

        [Test]
        public void should_not_match_release_without_language()
        {
            Subject.IsSatisfiedBy(GivenRelease(Language.German)).Should().BeFalse();
        }

        [Test]
        public void should_negate_match()
        {
            Subject.Negate = true;

            Subject.IsSatisfiedBy(GivenRelease(Language.German, Language.English)).Should().BeTrue();
        }
    }
}
