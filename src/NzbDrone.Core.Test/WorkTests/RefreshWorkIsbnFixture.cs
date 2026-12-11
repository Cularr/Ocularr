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
    public class RefreshWorkIsbnFixture : RefreshWorkDbTestBase
    {
        private Guid _volume;

        [SetUp]
        public void Setup()
        {
            _volume = Guid.NewGuid();
        }

        private SeriesInfo GivenInfo(string isbn)
        {
            return new SeriesInfo
            {
                Series = _series,
                Works = new List<Work> { new() { ForeignWorkId = _volume, Kind = WorkKind.Volume, Number = 1, Title = "Volume 1", Isbn = isbn } },
                Bindings = new List<ForeignWorkBinding>(),
                Collections = new List<ForeignWorkCollection>()
            };
        }

        [Test]
        public void should_store_changed_isbn_and_report_tag_change()
        {
            Subject.RefreshWorks(_series, GivenInfo(null));

            var changed = Subject.RefreshWorks(_series, GivenInfo("9784088725093"));

            changed.Should().ContainSingle(w => w.ForeignWorkId == _volume);
            Mocker.Resolve<IWorkRepository>().GetBySeriesId(_series.Id).Single().Isbn.Should().Be("9784088725093");
        }
    }
}
