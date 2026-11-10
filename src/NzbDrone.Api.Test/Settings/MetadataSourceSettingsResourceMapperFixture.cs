using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using Ocularr.Api.V1.Settings;

namespace NzbDrone.Api.Test.Settings
{
    [TestFixture]
    public class MetadataSourceSettingsResourceMapperFixture
    {
        [Test]
        public void should_map_comic_tag_settings()
        {
            var config = new Mock<IConfigService>();
            config.SetupGet(c => c.PreferredMetadataLanguage).Returns(1);
            config.SetupGet(c => c.WriteComicTags).Returns(WriteComicTagsType.Sync);
            config.SetupGet(c => c.WriteComicTagsFormat).Returns(WriteComicTagsFormat.Both);
            config.SetupGet(c => c.ScrubComicTags).Returns(true);
            config.SetupGet(c => c.MaxContentRating).Returns(ContentRatingLevel.Erotica);

            var resource = MetadataSourceSettingsResourceMapper.ToResource(config.Object);

            resource.PreferredMetadataLanguage.Should().Be(1);
            resource.WriteComicTags.Should().Be(WriteComicTagsType.Sync);
            resource.WriteComicTagsFormat.Should().Be(WriteComicTagsFormat.Both);
            resource.ScrubComicTags.Should().BeTrue();
            resource.MaxContentRating.Should().Be(ContentRatingLevel.Erotica);
        }
    }
}
