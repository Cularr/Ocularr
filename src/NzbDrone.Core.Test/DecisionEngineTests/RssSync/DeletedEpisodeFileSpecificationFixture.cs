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
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class DeletedChapterFileSpecificationFixture : CoreTest<DeletedChapterFileSpecification>
    {
        private RemoteChapter _parseResultMulti;
        private RemoteChapter _parseResultSingle;
        private ChapterFile _firstFile;
        private ChapterFile _secondFile;

        [SetUp]
        public void Setup()
        {
            _firstFile = new ChapterFile
            {
                Id = 1,
                RelativePath = "My.Series.V01C01.mkv",
                Quality = new QualityModel(Quality.HybridFHD, new Revision(version: 1)),
                DateAdded = DateTime.Now
            };
            _secondFile = new ChapterFile
            {
                Id = 2,
                RelativePath = "My.Series.V01C02.mkv",
                Quality = new QualityModel(Quality.HybridFHD, new Revision(version: 1)),
                DateAdded = DateTime.Now
            };

            var singleChapterList = new List<Chapter> { new Chapter { ChapterFile = _firstFile, ChapterFileId = 1 } };
            var doubleChapterList = new List<Chapter>
            {
                new Chapter { ChapterFile = _firstFile, ChapterFileId = 1 },
                new Chapter { ChapterFile = _secondFile, ChapterFileId = 2 }
            };

            var fakeSeries = Builder<Series>.CreateNew()
                         .With(c => c.QualityProfile = new QualityProfile { Cutoff = Quality.HybridFHD.Id })
                         .With(c => c.Path = @"C:\Series\My.Series".AsOsAgnostic())
                         .Build();

            _parseResultMulti = new RemoteChapter
            {
                Series = fakeSeries,
                ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.RetailSD, new Revision(version: 2)) },
                Chapters = doubleChapterList
            };

            _parseResultSingle = new RemoteChapter
            {
                Series = fakeSeries,
                ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.RetailSD, new Revision(version: 2)) },
                Chapters = singleChapterList
            };

            GivenUnmonitorDeletedChapters(true);
        }

        private void GivenUnmonitorDeletedChapters(bool enabled)
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(v => v.AutoUnmonitorPreviouslyDownloadedChapters)
                  .Returns(enabled);
        }

        private void WithExistingFile(ChapterFile chapterFile)
        {
            var path = Path.Combine(@"C:\Series\My.Series".AsOsAgnostic(), chapterFile.RelativePath);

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
        public void should_return_false_if_one_of_multiple_chapter_is_missing()
        {
            WithExistingFile(_firstFile);

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }
    }
}
