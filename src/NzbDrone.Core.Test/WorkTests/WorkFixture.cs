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

        [TestCase(5, null, 5)]
        [TestCase(24, "23", 23)]
        [TestCase(1, "-1", -1)]
        [TestCase(7, "7.5", 7.5)]
        [TestCase(23, "1.MU", null)]
        [TestCase(5.5, "Bonus", null)]
        [TestCase(null, "Alpha", null)]
        public void should_prefer_label_as_effective_number(double? number, string label, double? expected)
        {
            var work = new Work { Number = (decimal?)number, NumberLabel = label };

            work.EffectiveNumber.Should().Be((decimal?)expected);
        }

        [Test]
        public void should_match_number_through_label()
        {
            var work = new Work { Number = 24, NumberLabel = "23" };

            work.MatchesNumber(23).Should().BeTrue();
            work.MatchesNumber(24).Should().BeFalse();
        }

        [TestCase("½", 0.5)]
        [TestCase("1½", 1.5)]
        public void should_read_fraction_label_as_number(string label, double expected)
        {
            new Work { NumberLabel = label }.EffectiveNumber.Should().Be((decimal)expected);
        }
    }
}
