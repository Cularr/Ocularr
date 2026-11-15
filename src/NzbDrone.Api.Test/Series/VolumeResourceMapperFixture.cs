using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Works;
using Ocularr.Api.V1.Series;

namespace NzbDrone.Api.Test.Series
{
    [TestFixture]
    public class VolumeResourceMapperFixture
    {
        [Test]
        public void should_use_label_number_of_renumbered_volume()
        {
            new Work { Kind = WorkKind.Volume, Number = 4, NumberLabel = "3" }.ToResource().VolumeNumber.Should().Be(3);
        }

        [Test]
        public void should_send_label_of_non_numeric_volume()
        {
            var resource = new Work { Id = 7, Kind = WorkKind.Volume, Number = 4, NumberLabel = "Special" }.ToResource();

            resource.VolumeNumber.Should().Be(0);
            resource.NumberLabel.Should().Be("Special");
            resource.WorkId.Should().Be(7);
        }

        [Test]
        public void should_send_label_of_renumbered_volume()
        {
            new Work { Kind = WorkKind.Volume, Number = 4, NumberLabel = "3" }.ToResource().NumberLabel.Should().Be("3");
        }

        [Test]
        public void should_only_map_volumes_of_selected_edition()
        {
            var works = new[]
            {
                new Work { Id = 1, Kind = WorkKind.Volume, Number = 1, InEdition = true },
                new Work { Id = 2, Kind = WorkKind.Volume, Number = 1, InEdition = false },
                new Work { Id = 3, Kind = WorkKind.Chapter, Number = 1, InEdition = true }
            };

            works.ToEditionVolumeResource().Select(v => v.WorkId).Should().Equal(1);
        }
    }
}
