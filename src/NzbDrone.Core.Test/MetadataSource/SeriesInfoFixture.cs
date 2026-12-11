using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class SeriesInfoFixture : CoreTest
    {
        private SeriesInfo _info;
        private ForeignWorkCollection _issues;
        private ForeignWorkCollection _years;
        private ForeignWorkCollection _volumes;

        [SetUp]
        public void Setup()
        {
            var yearVolume = Guid.NewGuid();
            var issue = Guid.NewGuid();
            var volume = Guid.NewGuid();
            var chapter = Guid.NewGuid();

            _issues = new ForeignWorkCollection(new WorkCollection { ForeignCollectionId = Guid.NewGuid(), Kind = WorkKind.Magazine }, new List<Guid> { issue });
            _years = new ForeignWorkCollection(new WorkCollection { ForeignCollectionId = Guid.NewGuid(), Kind = WorkKind.Volume }, new List<Guid> { yearVolume });
            _volumes = new ForeignWorkCollection(new WorkCollection { ForeignCollectionId = Guid.NewGuid(), Kind = WorkKind.Volume }, new List<Guid> { volume });

            _info = new SeriesInfo
            {
                Works = new List<Work>
                {
                    new() { ForeignWorkId = yearVolume, Kind = WorkKind.Volume, Number = 2026 },
                    new() { ForeignWorkId = issue, Kind = WorkKind.Magazine, Number = 1 },
                    new() { ForeignWorkId = volume, Kind = WorkKind.Volume, Number = 1 },
                    new() { ForeignWorkId = chapter, Kind = WorkKind.Chapter, Number = 1 }
                },
                Bindings = new List<ForeignWorkBinding> { new(yearVolume, issue), new(volume, chapter) },
                Collections = new List<ForeignWorkCollection> { _issues, _years, _volumes }
            };
        }

        [Test]
        public void should_leave_out_collection_of_year_volumes()
        {
            _info.GetEditionCollections().Should().Equal(_issues, _volumes);
        }

        [Test]
        public void should_not_offer_collection_of_year_volumes_in_temporary_works()
        {
            _info.ToTemporarySeriesWorks().Collections.Should().Equal(_issues.Collection, _volumes.Collection);
        }
    }
}
