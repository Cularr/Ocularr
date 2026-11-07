using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Works;
using Ocularr.Api.V1.Release;

namespace NzbDrone.Api.Test.Release
{
    [TestFixture]
    public class ReleaseWorkResourceFixture
    {
        [Test]
        public void should_map_kind_and_number_label()
        {
            var resource = new ReleaseWorkResource(new Work { Id = 7, Kind = WorkKind.Chapter, VolumeNumber = 2, Number = 12.5m, NumberLabel = "12a" });

            resource.Kind.Should().Be(WorkKind.Chapter);
            resource.NumberLabel.Should().Be("12a");
        }

        [Test]
        public void should_map_volume_kind_without_label()
        {
            var resource = new ReleaseWorkResource(new Work { Id = 3, Kind = WorkKind.Volume, VolumeNumber = 3, Number = 3 });

            resource.Kind.Should().Be(WorkKind.Volume);
            resource.NumberLabel.Should().BeNull();
        }
    }
}
