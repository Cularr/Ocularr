using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.WorkTests;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SequentialVersionUpgradeSpecificationFixture : CoreTest<SequentialVersionUpgradeSpecification>
    {
        private SequentialVersionUpgradeSpecification _subject;
        private RemoteWork _remoteWork;
        private WorkFile _workFile;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenOwnFileCoverage();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.PreferAndUpgrade);

            Mocker.Resolve<UpgradableSpecification>();
            _subject = Mocker.Resolve<SequentialVersionUpgradeSpecification>();

            _workFile = new WorkFile
            {
                Quality = new QualityModel(Quality.ScanMQ, new Revision()),
                ReleaseGroup = "DRONE2"
            };

            _remoteWork = new RemoteWork();
            _remoteWork.Series = new Series { Ordering = Order.Sequential };
            _remoteWork.ParsedWorkInfo = new ParsedWorkInfo
            {
                Quality = new QualityModel(Quality.ScanMQ, new Revision(2)),
                ReleaseGroup = "DRONE"
            };

            _remoteWork.Works = Builder<Work>.CreateListOfSize(1)
                                             .All()
                                             .With(e => e.FileState = WorkFileState.Direct)
                                             .With(e => e.WorkFiles = new List<WorkFile> { _workFile })
                                             .Build()
                                             .ToList();
        }

        private void GivenStandardSeries()
        {
            _remoteWork.Series.Ordering = Order.Hierarchical;
        }

        private void GivenNoVersionUpgrade()
        {
            _remoteWork.ParsedWorkInfo.Quality.Revision = new Revision();
        }

        [Test]
        public void should_be_true_when_no_existing_file()
        {
            _remoteWork.Works.First().FileState = WorkFileState.Missing;

            _subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_series_is_not_sequential()
        {
            GivenStandardSeries();
            _subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_is_not_a_version_upgrade_for_existing_file()
        {
            GivenNoVersionUpgrade();
            _subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_when_release_group_matches()
        {
            _workFile.ReleaseGroup = _remoteWork.ParsedWorkInfo.ReleaseGroup;

            _subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_when_existing_file_doesnt_have_a_release_group()
        {
            _workFile.ReleaseGroup = string.Empty;
            _subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_should_be_false_when_release_doesnt_have_a_release_group()
        {
            _remoteWork.ParsedWorkInfo.ReleaseGroup = string.Empty;
            _subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_when_release_group_does_not_match()
        {
            _subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_repacks_are_not_preferred()
        {
            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            _subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }
    }
}
