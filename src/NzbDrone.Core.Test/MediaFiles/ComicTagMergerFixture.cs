using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagMergerFixture : CoreTest<ComicTagMerger>
    {
        [Test]
        public void should_drop_month_and_day_of_existing_date_when_year_changes()
        {
            var existing = new ComicTag { Year = 2025, Month = 10, Day = 29 };
            var server = new ComicTag { Year = 2020 };

            var result = Subject.MergeTag(existing, server, false);

            result.Year.Should().Be(2020);
            result.Month.Should().BeNull();
            result.Day.Should().BeNull();
        }

        [Test]
        public void should_keep_month_and_day_of_existing_date_in_same_year()
        {
            var existing = new ComicTag { Year = 2020, Month = 10, Day = 29 };
            var server = new ComicTag { Year = 2020 };

            var result = Subject.MergeTag(existing, server, false);

            result.Month.Should().Be(10);
            result.Day.Should().Be(29);
        }

        [Test]
        public void should_keep_existing_date_without_server_date()
        {
            var existing = new ComicTag { Year = 2025, Month = 10, Day = 29 };

            var result = Subject.MergeTag(existing, new ComicTag(), false);

            result.Year.Should().Be(2025);
            result.Month.Should().Be(10);
            result.Day.Should().Be(29);
        }

        [Test]
        public void should_drop_existing_day_when_server_month_differs()
        {
            var existing = new ComicTag { Year = 2020, Month = 10, Day = 29 };
            var server = new ComicTag { Year = 2020, Month = 3 };

            var result = Subject.MergeTag(existing, server, false);

            result.Month.Should().Be(3);
            result.Day.Should().BeNull();
        }
    }
}
