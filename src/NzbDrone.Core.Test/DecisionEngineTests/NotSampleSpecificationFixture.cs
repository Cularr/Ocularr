using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class NotSampleSpecificationFixture : CoreTest<NotSampleSpecification>
    {
        [TestCase("Series Title 005 Preview")]
        [TestCase("Series Title 005 (Preview)")]
        public void should_reject_small_preview(string title)
        {
            var result = Subject.IsSatisfiedBy(Release(title), new ReleaseDecisionInformation());

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(DownloadRejectionReason.Sample);
        }

        [TestCase("Series Title 005")]
        [TestCase("Series Preview 011 (1977) (Digital) (Group)")]
        [TestCase("Series Title 030 (2014) (includes Preview) (Digital-Group)")]
        public void should_accept_small_release_without_preview(string title)
        {
            Subject.IsSatisfiedBy(Release(title), new ReleaseDecisionInformation()).Accepted.Should().BeTrue();
        }

        private static RemoteWork Release(string title)
        {
            return new RemoteWork { Release = new ReleaseInfo { Title = title, Size = 10.Megabytes() } };
        }
    }
}
