using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats.Specifications.SeriesReleaseGroupSpecification
{
    [TestFixture]
    public class SeriesReleaseGroupFixture : CoreTest<Core.CustomFormats.SeriesReleaseGroupSpecification>
    {
        private static CustomFormatInput GivenRelease(string releaseGroup, string seriesReleaseGroup)
        {
            return new CustomFormatInput
            {
                ChapterInfo = new ParsedWorkInfo { ReleaseGroup = releaseGroup },
                SeriesReleaseGroup = seriesReleaseGroup
            };
        }

        [TestCase("MangaRead", "MangaRead")]
        [TestCase("mangaread", "MangaRead")]
        public void should_match_release_group_of_series(string releaseGroup, string seriesReleaseGroup)
        {
            Subject.IsSatisfiedBy(GivenRelease(releaseGroup, seriesReleaseGroup)).Should().BeTrue();
        }

        [TestCase("1r0n", "MangaRead")]
        [TestCase("MangaRead", null)]
        [TestCase(null, "MangaRead")]
        [TestCase(null, null)]
        public void should_not_match_other_or_missing_release_group(string releaseGroup, string seriesReleaseGroup)
        {
            Subject.IsSatisfiedBy(GivenRelease(releaseGroup, seriesReleaseGroup)).Should().BeFalse();
        }

        [Test]
        public void should_negate_match()
        {
            Subject.Negate = true;

            Subject.IsSatisfiedBy(GivenRelease("1r0n", "MangaRead")).Should().BeTrue();
        }
    }
}
