using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkFixture : CoreTest
    {
        [Test]
        public void should_sort_by_volume_then_number()
        {
            var works = new List<Work>
            {
                new Work { Id = 1, VolumeNumber = 2, Number = 1 },
                new Work { Id = 2, VolumeNumber = 1, Number = 3 },
                new Work { Id = 3, Number = 5 },
                new Work { Id = 4, VolumeNumber = 1, Number = 2.5m }
            };

            works.OrderBy(w => w).Select(w => w.Id).Should().Equal(3, 4, 2, 1);
        }
    }
}
