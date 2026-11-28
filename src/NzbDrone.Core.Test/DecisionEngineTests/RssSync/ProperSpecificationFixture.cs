using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.WorkTests;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]

    public class ProperSpecificationFixture : CoreTest<ProperSpecification>
    {
        private RemoteWork _parseResultMulti;
        private RemoteWork _parseResultSingle;
        private WorkFile _firstFile;
        private WorkFile _secondFile;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenOwnFileCoverage();

            Mocker.Resolve<UpgradableSpecification>();

            _firstFile = new WorkFile { Quality = new QualityModel(Quality.HybridHQ, new Revision(version: 1)), DateAdded = DateTime.Now };
            _secondFile = new WorkFile { Quality = new QualityModel(Quality.HybridHQ, new Revision(version: 1)), DateAdded = DateTime.Now };

            var singleChapterList = new List<Work> { new Work { WorkFiles = new List<WorkFile> { _firstFile }, FileState = WorkFileState.Direct }, new Work { WorkFiles = new List<WorkFile>() } };
            var doubleChapterList = new List<Work> { new Work { WorkFiles = new List<WorkFile> { _firstFile }, FileState = WorkFileState.Direct }, new Work { WorkFiles = new List<WorkFile> { _secondFile }, FileState = WorkFileState.Direct }, new Work { WorkFiles = new List<WorkFile>() } };

            var fakeSeries = Builder<Series>.CreateNew()
                                            .With(c => c.QualityProfile = new QualityProfile { Cutoff = Quality.HybridHQ.Id })
                                            .Build();

            _parseResultMulti = new RemoteWork
            {
                Series = fakeSeries,
                ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.RetailLQ, new Revision(version: 2)) },
                Works = doubleChapterList
            };

            _parseResultSingle = new RemoteWork
            {
                Series = fakeSeries,
                ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.RetailLQ, new Revision(version: 2)) },
                Works = singleChapterList
            };
        }

        private void WithFirstFileUpgradable()
        {
            _firstFile.Quality = new QualityModel(Quality.ScanLQ);
        }

        [Test]
        public void should_return_false_when_workFile_was_added_more_than_7_days_ago()
        {
            _firstFile.Quality.Quality = Quality.RetailLQ;

            _firstFile.DateAdded = DateTime.Today.AddDays(-30);
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_first_workFile_was_added_more_than_7_days_ago()
        {
            _firstFile.Quality.Quality = Quality.RetailLQ;
            _secondFile.Quality.Quality = Quality.RetailLQ;

            _firstFile.DateAdded = DateTime.Today.AddDays(-30);
            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_second_workFile_was_added_more_than_7_days_ago()
        {
            _firstFile.Quality.Quality = Quality.RetailLQ;
            _secondFile.Quality.Quality = Quality.RetailLQ;

            _secondFile.DateAdded = DateTime.Today.AddDays(-30);
            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_workFile_was_added_more_than_7_days_ago_but_proper_is_for_better_quality()
        {
            WithFirstFileUpgradable();

            _firstFile.DateAdded = DateTime.Today.AddDays(-30);
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_workFile_was_added_more_than_7_days_ago_but_is_for_search()
        {
            WithFirstFileUpgradable();

            _firstFile.DateAdded = DateTime.Today.AddDays(-30);
            Subject.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleChapterSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_proper_but_auto_download_propers_is_false()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotUpgrade);

            _firstFile.Quality.Quality = Quality.RetailLQ;

            _firstFile.DateAdded = DateTime.Today;
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_workFile_was_added_today()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.PreferAndUpgrade);

            _firstFile.Quality.Quality = Quality.RetailLQ;

            _firstFile.DateAdded = DateTime.Today;
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_propers_are_not_preferred()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            _firstFile.Quality.Quality = Quality.RetailLQ;

            _firstFile.DateAdded = DateTime.Today;
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }
    }
}
