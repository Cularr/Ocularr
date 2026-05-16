using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkCollectionRepositoryFixture : DbTest<WorkCollectionRepository, WorkCollection>
    {
        [Test]
        public void should_round_trip_synthetic_collection()
        {
            var collection = new WorkCollection { SeriesId = 1, Kind = WorkKind.Chapter };

            Subject.Insert(collection);

            var stored = Subject.Get(collection.Id);

            stored.ForeignCollectionId.Should().BeNull();
            stored.Synthetic.Should().BeTrue();
        }

        [Test]
        public void should_round_trip_foreign_ids()
        {
            var collection = new WorkCollection
            {
                SeriesId = 1,
                Kind = WorkKind.Volume,
                ForeignCollectionId = Guid.NewGuid(),
                ForeignEditionId = Guid.NewGuid(),
                EditionName = "Omnibus",
                Language = "en"
            };

            Subject.Insert(collection);

            var stored = Subject.Get(collection.Id);

            stored.ForeignCollectionId.Should().Be(collection.ForeignCollectionId);
            stored.ForeignEditionId.Should().Be(collection.ForeignEditionId);
            stored.Synthetic.Should().BeFalse();
        }
    }
}
