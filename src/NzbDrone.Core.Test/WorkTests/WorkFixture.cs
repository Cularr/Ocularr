using System;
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

        [TestCase("2002-05-14", true)]
        [TestCase(null, true)]
        [TestCase("2002-05", false)]
        [TestCase("2002", false)]
        public void should_only_have_exact_release_date_for_full_dates(string releaseDate, bool expected)
        {
            new Work { ReleaseDate = releaseDate, ReleaseDateUtc = new DateTime(2002, 12, 31, 0, 0, 0, DateTimeKind.Utc) }.HasExactReleaseDate.Should().Be(expected);
        }

        [Test]
        public void should_not_have_exact_release_date_without_date()
        {
            new Work { ReleaseDate = "2002-05-14" }.HasExactReleaseDate.Should().BeFalse();
        }

        [TestCase("2002", true)]
        [TestCase("2002-05", true)]
        [TestCase("2002-05-14", false)]
        [TestCase(null, false)]
        public void should_detect_partial_release_date(string releaseDate, bool expected)
        {
            new Work { ReleaseDate = releaseDate }.HasPartialReleaseDate.Should().Be(expected);
        }
    }
}
