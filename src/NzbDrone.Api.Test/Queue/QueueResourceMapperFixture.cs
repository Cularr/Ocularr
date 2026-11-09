using System.Collections.Generic;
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
