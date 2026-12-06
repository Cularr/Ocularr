using System;
using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.WorkTests;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class DeletedWorkFileSpecificationFixture : CoreTest<DeletedWorkFileSpecification>
    {
        private RemoteWork _parseResultMulti;
        private RemoteWork _parseResultSingle;
        private WorkFile _firstFile;
        private WorkFile _secondFile;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenOwnFileCoverage();

            _firstFile = new WorkFile
            {
                Id = 1,
                SeriesId = 1,
                RelativePath = "My.Series.V01C01.mkv",
                Quality = new QualityModel(Quality.HybridHQ, new Revision(version: 1)),
                DateAdded = DateTime.Now
            };
            _secondFile = new WorkFile
            {
                Id = 2,
                SeriesId = 1,
                RelativePath = "My.Series.V01C02.mkv",
                Quality = new QualityModel(Quality.HybridHQ, new Revision(version: 1)),
                DateAdded = DateTime.Now
            };

            var singleChapterList = new List<Work> { new Work { WorkFiles = new List<WorkFile> { _firstFile }, FileState = WorkFileState.Direct } };
            var doubleChapterList = new List<Work>
            {
                new Work { WorkFiles = new List<WorkFile> { _firstFile }, FileState = WorkFileState.Direct },
                new Work { WorkFiles = new List<WorkFile> { _secondFile }, FileState = WorkFileState.Direct }
            };

            var fakeSeries = Builder<Series>.CreateNew()
                                            .With(c => c.QualityProfile = new QualityProfile { Cutoff = Quality.HybridHQ.Id })
                                            .With(c => c.Id = 1)
                                            .With(c => c.Path = @"C:\Series\My.Series".AsOsAgnostic())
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

            GivenUnmonitorDeletedChapters(true);
        }

        private void GivenUnmonitorDeletedChapters(bool enabled)
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(v => v.AutoUnmonitorPreviouslyDownloadedChapters)
                  .Returns(enabled);
        }

        private void WithExistingFile(WorkFile workFile)
        {
            var path = Path.Combine(@"C:\Series\My.Series".AsOsAgnostic(), workFile.RelativePath);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.FileExists(path))
                  .Returns(true);
        }

        [Test]
        public void should_return_true_when_unmonitor_deleted_episdes_is_off()
        {
            GivenUnmonitorDeletedChapters(false);

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_searching()
        {
            Subject.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new VolumeSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_file_exists()
        {
            WithExistingFile(_firstFile);

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_file_is_missing()
        {
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_both_of_multiple_chapter_exist()
        {
            WithExistingFile(_firstFile);
            WithExistingFile(_secondFile);

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_check_file_of_other_series_in_its_own_folder()
        {
            _firstFile.SeriesId = 2;

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(2))
                  .Returns(new Series { Id = 2, Path = @"C:\Magazines\Series Title Magazine".AsOsAgnostic() });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.FileExists(Path.Combine(@"C:\Magazines\Series Title Magazine".AsOsAgnostic(), _firstFile.RelativePath)))
                  .Returns(true);

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_one_of_multiple_chapter_is_missing()
        {
            WithExistingFile(_firstFile);

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }
    }
}
