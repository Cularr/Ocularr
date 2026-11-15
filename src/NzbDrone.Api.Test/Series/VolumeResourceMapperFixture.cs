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
        public void should_not_give_non_numeric_volume_a_statistics_key()
        {
            var resource = new Work { Kind = WorkKind.Volume, Number = 4, NumberLabel = "Special" }.ToResource();

            resource.VolumeNumber.Should().Be(0);
            resource.StatisticsVolumeNumber.Should().BeNull();
        }

        [Test]
        public void should_give_numeric_volume_its_statistics_key()
        {
            new Work { Kind = WorkKind.Volume, Number = 4, NumberLabel = "3" }.ToResource().StatisticsVolumeNumber.Should().Be(3);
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
