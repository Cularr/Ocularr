using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats.Specifications.ReleaseTypeSpecification
{
    [TestFixture]
    public class ReleaseTypeFixture : CoreTest<Core.CustomFormats.ReleaseTypeSpecification>
    {
        private static CustomFormatInput GivenRelease(string title)
        {
            var parsedWorkInfo = Parser.Parser.ParseTitle(title);

            return new CustomFormatInput
            {
                ChapterInfo = parsedWorkInfo,
                ReleaseType = parsedWorkInfo.ReleaseType
            };
        }

        [Test]
        public void should_match_multi_volume_pack()
        {
            Subject.Value = (int)ReleaseType.MultiVolumePack;

            Subject.IsSatisfiedBy(GivenRelease("Series Title v01-03 (Digital) (Group)")).Should().BeTrue();
        }

        [Test]
        public void should_not_match_single_volume_pack_as_multi_volume_pack()
        {
            Subject.Value = (int)ReleaseType.MultiVolumePack;

            Subject.IsSatisfiedBy(GivenRelease("Series Title v01 (Digital) (Group)")).Should().BeFalse();
        }

        [Test]
        public void should_not_match_multi_volume_pack_as_volume_pack()
        {
            Subject.Value = (int)ReleaseType.VolumePack;

            Subject.IsSatisfiedBy(GivenRelease("Series Title v01-03 (Digital) (Group)")).Should().BeFalse();
        }

        [Test]
        public void should_match_single_volume_pack_as_volume_pack()
        {
            Subject.Value = (int)ReleaseType.VolumePack;

            Subject.IsSatisfiedBy(GivenRelease("Series Title v01 (Digital) (Group)")).Should().BeTrue();
        }

        [Test]
        public void should_be_valid_for_multi_volume_pack()
        {
            Subject.Value = (int)ReleaseType.MultiVolumePack;

            Subject.Validate().IsValid.Should().BeTrue();
        }
    }
}
