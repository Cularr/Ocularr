using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SameChaptersGrabSpecificationFixture : CoreTest<SameChaptersGrabSpecification>
    {
        private RemoteWork _remoteWork;

        [SetUp]
        public void Setup()
        {
            _remoteWork = new RemoteWork
            {
                Series = new Series { QualityProfile = new LazyLoaded<QualityProfile>(new QualityProfile()) },
                Works = new List<Work> { new Work { Id = 1, Kind = WorkKind.Chapter } },
                ParsedWorkInfo = new ParsedWorkInfo()
            };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns(new WorkCoverage { BlockingFiles = new List<WorkFile> { new WorkFile { Id = 10 } } });
        }

        [Test]
        public void should_reject_when_held_file_covers_more()
        {
            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_when_partial_upgrade_is_allowed()
        {
            _remoteWork.Series.QualityProfile.Value.PartialUpgradeAllowed = true;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }
    }
}
