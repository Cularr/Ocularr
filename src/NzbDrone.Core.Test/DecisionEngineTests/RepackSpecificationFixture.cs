using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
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
    public class RepackSpecificationFixture : CoreTest<RepackSpecification>
    {
        private ParsedWorkInfo _parsedWorkInfo;
        private List<Work> _chapters;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenOwnFileCoverage();

            Mocker.Resolve<UpgradableSpecification>();

            _parsedWorkInfo = Builder<ParsedWorkInfo>.CreateNew()
                                                     .With(p => p.Quality = new QualityModel(Quality.ScanLQ,
                                                         new Revision(2, 0, false)))
                                                     .With(p => p.ReleaseGroup = "Ocularr")
                                                     .Build();

            _chapters = Builder<Work>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.FileState = WorkFileState.Missing)
                                        .BuildList();
        }

        [Test]
        public void should_return_true_if_it_is_not_a_repack()
        {
            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(e => e.ParsedWorkInfo = _parsedWorkInfo)
                                                .With(e => e.Series = new Comic.Series())
                                                .With(e => e.Works = _chapters)
                                                .Build();

            Subject.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_there_are_is_no_chapter_file()
        {
            _parsedWorkInfo.Quality.Revision.IsRepack = true;

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(e => e.ParsedWorkInfo = _parsedWorkInfo)
                                                .With(e => e.Series = new Comic.Series())
                                                .With(e => e.Works = _chapters)
                                                .Build();

            Subject.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_is_a_repack_for_a_different_quality()
        {
            _parsedWorkInfo.Quality.Revision.IsRepack = true;
            _chapters.First().FileState = WorkFileState.Direct;
            _chapters.First().WorkFiles = new List<WorkFile>
            {
                Builder<WorkFile>.CreateNew()
                    .With(e => e.Quality = new QualityModel(Quality.RetailLQ))
                    .With(e => e.ReleaseGroup = "Ocularr")
                    .Build()
            };

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(e => e.ParsedWorkInfo = _parsedWorkInfo)
                                                .With(e => e.Series = new Comic.Series())
                                                .With(e => e.Works = _chapters)
                                                .Build();

            Subject.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_is_a_repack_for_existing_file()
        {
            _parsedWorkInfo.Quality.Revision.IsRepack = true;
            _chapters.First().FileState = WorkFileState.Direct;
            _chapters.First().WorkFiles = new List<WorkFile>
            {
                Builder<WorkFile>.CreateNew()
                    .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                    .With(e => e.ReleaseGroup = "Ocularr")
                    .Build()
            };

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(e => e.ParsedWorkInfo = _parsedWorkInfo)
                                                .With(e => e.Series = new Comic.Series())
                                                .With(e => e.Works = _chapters)
                                                .Build();

            Subject.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_is_a_repack_for_a_different_file()
        {
            _parsedWorkInfo.Quality.Revision.IsRepack = true;
            _chapters.First().FileState = WorkFileState.Direct;
            _chapters.First().WorkFiles = new List<WorkFile>
            {
                Builder<WorkFile>.CreateNew()
                    .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                    .With(e => e.ReleaseGroup = "NotOcularr")
                    .Build()
            };

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(e => e.ParsedWorkInfo = _parsedWorkInfo)
                                                .With(e => e.Series = new Comic.Series())
                                                .With(e => e.Works = _chapters)
                                                .Build();

            Subject.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_release_group_for_existing_file_is_unknown()
        {
            _parsedWorkInfo.Quality.Revision.IsRepack = true;
            _chapters.First().FileState = WorkFileState.Direct;
            _chapters.First().WorkFiles = new List<WorkFile>
            {
                Builder<WorkFile>.CreateNew()
                    .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                    .With(e => e.ReleaseGroup = "")
                    .Build()
            };

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(e => e.ParsedWorkInfo = _parsedWorkInfo)
                                                .With(e => e.Series = new Comic.Series())
                                                .With(e => e.Works = _chapters)
                                                .Build();

            Subject.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_release_group_for_release_is_unknown()
        {
            _parsedWorkInfo.Quality.Revision.IsRepack = true;
            _parsedWorkInfo.ReleaseGroup = null;

            _chapters.First().FileState = WorkFileState.Direct;
            _chapters.First().WorkFiles = new List<WorkFile>
            {
                Builder<WorkFile>.CreateNew()
                    .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                    .With(e => e.ReleaseGroup = "Ocularr")
                    .Build()
            };

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(e => e.ParsedWorkInfo = _parsedWorkInfo)
                                                .With(e => e.Series = new Comic.Series())
                                                .With(e => e.Works = _chapters)
                                                .Build();

            Subject.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_repacks_are_not_preferred()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.DoNotPrefer);

            _parsedWorkInfo.Quality.Revision.IsRepack = true;
            _chapters.First().FileState = WorkFileState.Direct;
            _chapters.First().WorkFiles = new List<WorkFile>
            {
                Builder<WorkFile>.CreateNew()
                    .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                    .With(e => e.ReleaseGroup = "Ocularr")
                    .Build()
            };

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(e => e.ParsedWorkInfo = _parsedWorkInfo)
                                                .With(e => e.Series = new Comic.Series())
                                                .With(e => e.Works = _chapters)
                                                .Build();

            Subject.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_repack_but_auto_download_repacks_is_true()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.PreferAndUpgrade);

            _parsedWorkInfo.Quality.Revision.IsRepack = true;
            _chapters.First().FileState = WorkFileState.Direct;
            _chapters.First().WorkFiles = new List<WorkFile>
            {
                Builder<WorkFile>.CreateNew()
                    .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                    .With(e => e.ReleaseGroup = "Ocularr")
                    .Build()
            };

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(e => e.ParsedWorkInfo = _parsedWorkInfo)
                                                .With(e => e.Series = new Comic.Series())
                                                .With(e => e.Works = _chapters)
                                                .Build();

            Subject.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_repack_but_auto_download_repacks_is_false()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.DoNotUpgrade);

            _parsedWorkInfo.Quality.Revision.IsRepack = true;
            _chapters.First().FileState = WorkFileState.Direct;
            _chapters.First().WorkFiles = new List<WorkFile>
            {
                Builder<WorkFile>.CreateNew()
                    .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                    .With(e => e.ReleaseGroup = "Ocularr")
                    .Build()
            };

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(e => e.ParsedWorkInfo = _parsedWorkInfo)
                                                .With(e => e.Series = new Comic.Series())
                                                .With(e => e.Works = _chapters)
                                                .Build();

            Subject.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeFalse();
        }
    }
}
