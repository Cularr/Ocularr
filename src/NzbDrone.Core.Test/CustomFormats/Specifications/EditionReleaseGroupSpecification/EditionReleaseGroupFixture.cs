using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats.Specifications.EditionReleaseGroupSpecification
{
    [TestFixture]
    public class EditionReleaseGroupFixture : CoreTest<Core.CustomFormats.EditionReleaseGroupSpecification>
    {
        private static CustomFormatInput GivenRelease(string releaseGroup, string editionReleaseGroup, EditionReleaseGroupMode expectedMode = EditionReleaseGroupMode.MostUsed)
        {
            return new CustomFormatInput
            {
                ChapterInfo = new ParsedWorkInfo { ReleaseGroup = releaseGroup },
                EditionReleaseGroup = mode => mode == expectedMode ? editionReleaseGroup : null
            };
        }

        [TestCase("MangaRead", "MangaRead")]
        [TestCase("mangaread", "MangaRead")]
        public void should_match_release_group_of_edition(string releaseGroup, string editionReleaseGroup)
        {
            Subject.IsSatisfiedBy(GivenRelease(releaseGroup, editionReleaseGroup)).Should().BeTrue();
        }

        [TestCase("1r0n", "MangaRead")]
        [TestCase("MangaRead", null)]
        [TestCase(null, "MangaRead")]
        [TestCase(null, null)]
        public void should_not_match_other_or_missing_release_group(string releaseGroup, string editionReleaseGroup)
        {
            Subject.IsSatisfiedBy(GivenRelease(releaseGroup, editionReleaseGroup)).Should().BeFalse();
        }

        [Test]
        public void should_use_selected_mode()
        {
            Subject.Value = (int)EditionReleaseGroupMode.LastUsed;

            Subject.IsSatisfiedBy(GivenRelease("MangaRead", "MangaRead", EditionReleaseGroupMode.LastUsed)).Should().BeTrue();
        }

        [Test]
        public void should_not_match_without_edition_release_group()
        {
            Subject.IsSatisfiedBy(new CustomFormatInput { ChapterInfo = new ParsedWorkInfo { ReleaseGroup = "MangaRead" } }).Should().BeFalse();
        }

        [Test]
        public void should_negate_match()
        {
            Subject.Negate = true;

            Subject.IsSatisfiedBy(GivenRelease("1r0n", "MangaRead")).Should().BeTrue();
        }
    }
}
