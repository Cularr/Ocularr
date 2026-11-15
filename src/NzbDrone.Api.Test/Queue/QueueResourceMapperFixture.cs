using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;
using Ocularr.Api.V1.Queue;

namespace NzbDrone.Api.Test.Queue
{
    [TestFixture]
    public class QueueResourceMapperFixture
    {
        [Test]
        public void should_map_volume_work_ids()
        {
            var queue = new NzbDrone.Core.Queue.Queue { VolumeWorkIds = [40, 70], Works = new List<Work>() };

            queue.ToResource(false, false).VolumeWorkIds.Should().Equal(40, 70);
        }

        [Test]
        public void should_map_volumes_of_works()
        {
            var queue = new NzbDrone.Core.Queue.Queue
            {
                Works = new List<Work>
                {
                    new Work { Id = 1, Kind = WorkKind.Magazine, VolumeNumber = 2025 },
                    new Work { Id = 2, Kind = WorkKind.Magazine, VolumeNumber = 2025 },
                    new Work { Id = 3, Kind = WorkKind.Magazine, VolumeNumber = 2026 },
                    new Work { Id = 4, Kind = WorkKind.Chapter }
                }
            };

            var volumes = queue.ToResource(false, false).Volumes;

            volumes.Select(v => v.VolumeNumber).Should().Equal(2025, 2026);
            volumes.Select(v => v.WorkCount).Should().Equal(2, 1);
        }

        [Test]
        public void should_map_split_part()
        {
            var queue = new NzbDrone.Core.Queue.Queue
            {
                Works = new List<Work>(),
                RemoteWork = new RemoteWork { ParsedWorkInfo = new ParsedWorkInfo { IsSplitChapter = true, SplitPart = 1, SplitTotal = 2 } }
            };

            var resource = queue.ToResource(false, false);

            resource.IsSplitPart.Should().BeTrue();
            resource.SplitPart.Should().Be(1);
            resource.SplitTotal.Should().Be(2);
        }

        [Test]
        public void should_not_map_split_part_for_whole_chapter()
        {
            var queue = new NzbDrone.Core.Queue.Queue
            {
                Works = new List<Work>(),
                RemoteWork = new RemoteWork { ParsedWorkInfo = new ParsedWorkInfo() }
            };

            var resource = queue.ToResource(false, false);

            resource.IsSplitPart.Should().BeFalse();
            resource.SplitPart.Should().BeNull();
            resource.SplitTotal.Should().BeNull();
        }
    }
}
