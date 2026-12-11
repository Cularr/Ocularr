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
    public class WorkLinkRepositoryFixture : DbTest<WorkLinkRepository, WorkLink>
    {
        [Test]
        public void should_get_links_of_given_works()
        {
            Db.InsertMany(new List<WorkLink>
            {
                new WorkLink { SeriesId = 1, WorkId = 10 },
                new WorkLink { SeriesId = 2, WorkId = 10 },
                new WorkLink { SeriesId = 1, WorkId = 11 },
                new WorkLink { SeriesId = 3, WorkId = 12 }
            });

            var links = Subject.GetByWorkIds(new List<int> { 10, 12 });

            links.Select(l => (l.SeriesId, l.WorkId)).Should().BeEquivalentTo(new[] { (1, 10), (2, 10), (3, 12) });
        }

        [Test]
        public void should_get_series_sharing_works_transitively()
        {
            Db.InsertMany(new List<WorkLink>
            {
                new WorkLink { SeriesId = 1, WorkId = 10 },
                new WorkLink { SeriesId = 2, WorkId = 10 },
                new WorkLink { SeriesId = 2, WorkId = 20 },
                new WorkLink { SeriesId = 3, WorkId = 20 },
                new WorkLink { SeriesId = 4, WorkId = 30 }
            });

            Subject.GetSharingSeriesIds(1).Should().BeEquivalentTo(new[] { 1, 2, 3 });
            Subject.GetSharingSeriesIds(4).Should().BeEquivalentTo(new[] { 4 });
        }

        [Test]
        public void should_insert_every_mapped_column()
        {
            var link = new WorkLink
            {
                SeriesId = 1,
                WorkId = 10,
                Monitored = true,
                VolumeNumber = 2,
                AbsoluteNumber = 7,
                InEdition = false,
                InMonitoredEdition = false,
                LastSearchTime = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                Added = new DateTime(2025, 6, 7, 8, 9, 10, DateTimeKind.Utc)
            };

            using (var connection = Db.OpenConnection())
            {
                Subject.InsertMany(connection, null, new[] { link });
            }

            Db.Single<WorkLink>().Should().BeEquivalentTo(link, o => o.Excluding(l => l.Id));
        }
    }
}
