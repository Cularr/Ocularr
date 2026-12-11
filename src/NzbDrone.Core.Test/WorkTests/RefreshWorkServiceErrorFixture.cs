using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.WorkTests
{
    public partial class RefreshWorkServiceFixture
    {
        [Test]
        public void should_keep_refreshing_other_works_when_one_work_fails()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            var info = GivenInfo();
            info.Works[1].Titles = null;
            info.Works[2].Title = "Renamed";

            Subject.RefreshWorks(_series, info);

            StoredWork(_chapter2).Title.Should().Be("Renamed");
            ExceptionVerification.ExpectedFatals(1);
        }
    }
}
