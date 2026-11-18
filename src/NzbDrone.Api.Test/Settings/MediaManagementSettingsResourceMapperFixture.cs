using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using Ocularr.Api.V1.Settings;

namespace NzbDrone.Api.Test.Settings
{
    [TestFixture]
    public class MediaManagementSettingsResourceMapperFixture
    {
        [Test]
        public void should_map_shared_work_files()
        {
            var config = new Mock<IConfigService>();
            config.SetupGet(c => c.SharedWorkFiles).Returns(SharedWorkFileMode.HardLinkOrCopy);

            MediaManagementConfigResourceMapper.ToResource(config.Object).SharedWorkFiles.Should().Be(SharedWorkFileMode.HardLinkOrCopy);
        }
    }
}
