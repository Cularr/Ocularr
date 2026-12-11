using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class RefreshWorkBindingPositionFixture : RefreshWorkDbTestBase
    {
        private Guid _volume;
        private Guid _chapter;

        [SetUp]
        public void Setup()
        {
            _volume = Guid.NewGuid();
            _chapter = Guid.NewGuid();
        }

        private SeriesInfo GivenInfo(int? position)
        {
            return new SeriesInfo
            {
                Series = _series,
                Works = new List<Work>
                {
                    new() { ForeignWorkId = _volume, Kind = WorkKind.Volume, Number = 1, Title = "Volume 1" },
                    new() { ForeignWorkId = _chapter, Kind = WorkKind.Chapter, Number = 5, Title = "Chapter 5" }
                },
                Bindings = new List<ForeignWorkBinding> { new(_volume, _chapter, position) },
                Collections = new List<ForeignWorkCollection>()
            };
        }

        [TestCase(3)]
        [TestCase(null)]
        public void should_store_position_of_binding(int? position)
        {
            Subject.RefreshWorks(_series, GivenInfo(position));

            Mocker.Resolve<IWorkBindingRepository>().GetBySeriesId(_series.Id).Single().Position.Should().Be(position);
        }

        [TestCase(null, 2)]
        [TestCase(2, 4)]
        [TestCase(4, null)]
        public void should_update_changed_position_of_binding(int? before, int? after)
        {
            Subject.RefreshWorks(_series, GivenInfo(before));
            Subject.RefreshWorks(_series, GivenInfo(after));

            Mocker.Resolve<IWorkBindingRepository>().GetBySeriesId(_series.Id).Single().Position.Should().Be(after);
        }
    }
}
