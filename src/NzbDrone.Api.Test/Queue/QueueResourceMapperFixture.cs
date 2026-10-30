using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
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
    }
}
