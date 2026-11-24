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
        public void should_map_metadata_source_settings()
        {
            var config = new Mock<IConfigService>();
            config.SetupGet(c => c.PreferredMetadataLanguage).Returns(1);
            config.SetupGet(c => c.MaxContentRating).Returns(ContentRatingLevel.Erotica);

            var resource = MetadataSourceSettingsResourceMapper.ToResource(config.Object);

            resource.PreferredMetadataLanguage.Should().Be(1);
            resource.MaxContentRating.Should().Be(ContentRatingLevel.Erotica);
        }
    }
}
