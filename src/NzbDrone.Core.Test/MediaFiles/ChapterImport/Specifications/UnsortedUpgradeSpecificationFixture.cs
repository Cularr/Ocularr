using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.WorkTests;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class UnsortedUpgradeSpecificationFixture : CoreTest<UnsortedUpgradeSpecification>
    {
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenOwnFileCoverage();
            Mocker.SetConstant<IUpgradableSpecification>(Mocker.Resolve<UpgradableSpecification>());
            Mocker.GetMock<IConfigService>().SetupGet(s => s.DownloadPropersAndRepacks).Returns(ProperDownloadTypes.PreferAndUpgrade);
            Mocker.GetMock<ICustomFormatCalculationService>().Setup(s => s.ParseCustomFormat(It.IsAny<WorkFile>(), It.IsAny<Series>())).Returns(new List<CustomFormat>());

            var series = new Series
            {
                Id = 1,
                QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities(), Cutoff = Quality.HybridUHQ.Id, UpgradeAllowed = true }
            };

            _localWork = new LocalWork
            {
                Path = @"C:\Comics\.unsorted\Series Title 001.cbz".AsOsAgnostic(),
                Quality = new QualityModel(Quality.ScanMQ),
                CustomFormats = new List<CustomFormat>(),
                Series = series,
                Works = new List<Work>
                {
                    new Work
                    {
                        SeriesId = 1,
                        FileState = WorkFileState.Direct,
                        WorkFiles = new List<WorkFile> { new WorkFile { SeriesId = 1, Quality = new QualityModel(Quality.ScanMQ) } }
                    }
                }
            };
        }

        [Test]
        public void should_reject_equal_file_from_unsorted()
        {
            Subject.IsSatisfiedBy(_localWork).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_better_file_from_unsorted()
        {
            _localWork.Quality = new QualityModel(Quality.HybridHQ);

            Subject.IsSatisfiedBy(_localWork).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_better_file_for_disallowed_quality_when_upgrades_are_disabled()
        {
            var profile = _localWork.Series.QualityProfile.Value;
            profile.UpgradeAllowed = false;
            profile.Items = Qualities.QualityFixture.GetDefaultQualities(Quality.HybridHQ);
            profile.Cutoff = Quality.HybridHQ.Id;
            _localWork.Quality = new QualityModel(Quality.HybridHQ);

            Subject.IsSatisfiedBy(_localWork).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_score_held_file_for_target_series()
        {
            _localWork.Quality = new QualityModel(Quality.HybridHQ);

            Subject.IsSatisfiedBy(_localWork);

            Mocker.GetMock<ICustomFormatCalculationService>().Verify(s => s.ParseCustomFormat(It.IsAny<WorkFile>(), _localWork.Series), Times.Once());
        }
    }
}
