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

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class RepackSpecificationFixture : CoreTest<RepackSpecification>
    {
        private ParsedChapterInfo _parsedChapterInfo;
        private List<Chapter> _chapters;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<UpgradableSpecification>();

            _parsedChapterInfo = Builder<ParsedChapterInfo>.CreateNew()
                                                           .With(p => p.Quality = new QualityModel(Quality.ScanLQ,
                                                               new Revision(2, 0, false)))
                                                           .With(p => p.ReleaseGroup = "Sonarr")
                                                           .Build();

            _chapters = Builder<Chapter>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.ChapterFileId = 0)
                                        .BuildList();
        }

        [Test]
        public void should_return_true_if_it_is_not_a_repack()
        {
            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(e => e.ParsedChapterInfo = _parsedChapterInfo)
                                                      .With(e => e.Chapters = _chapters)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_there_are_is_no_chapter_file()
        {
            _parsedChapterInfo.Quality.Revision.IsRepack = true;

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(e => e.ParsedChapterInfo = _parsedChapterInfo)
                                                      .With(e => e.Chapters = _chapters)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_is_a_repack_for_a_different_quality()
        {
            _parsedChapterInfo.Quality.Revision.IsRepack = true;
            _chapters.First().ChapterFileId = 1;
            _chapters.First().ChapterFile = Builder<ChapterFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.RetailLQ))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(e => e.ParsedChapterInfo = _parsedChapterInfo)
                                                      .With(e => e.Chapters = _chapters)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_is_a_repack_for_existing_file()
        {
            _parsedChapterInfo.Quality.Revision.IsRepack = true;
            _chapters.First().ChapterFileId = 1;
            _chapters.First().ChapterFile = Builder<ChapterFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(e => e.ParsedChapterInfo = _parsedChapterInfo)
                                                      .With(e => e.Chapters = _chapters)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_is_a_repack_for_a_different_file()
        {
            _parsedChapterInfo.Quality.Revision.IsRepack = true;
            _chapters.First().ChapterFileId = 1;
            _chapters.First().ChapterFile = Builder<ChapterFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                                                                .With(e => e.ReleaseGroup = "NotSonarr")
                                                                .Build();

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(e => e.ParsedChapterInfo = _parsedChapterInfo)
                                                      .With(e => e.Chapters = _chapters)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_release_group_for_existing_file_is_unknown()
        {
            _parsedChapterInfo.Quality.Revision.IsRepack = true;
            _chapters.First().ChapterFileId = 1;
            _chapters.First().ChapterFile = Builder<ChapterFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                                                                .With(e => e.ReleaseGroup = "")
                                                                .Build();

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(e => e.ParsedChapterInfo = _parsedChapterInfo)
                                                      .With(e => e.Chapters = _chapters)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_release_group_for_release_is_unknown()
        {
            _parsedChapterInfo.Quality.Revision.IsRepack = true;
            _parsedChapterInfo.ReleaseGroup = null;

            _chapters.First().ChapterFileId = 1;
            _chapters.First().ChapterFile = Builder<ChapterFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(e => e.ParsedChapterInfo = _parsedChapterInfo)
                                                      .With(e => e.Chapters = _chapters)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_repacks_are_not_preferred()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.DoNotPrefer);

            _parsedChapterInfo.Quality.Revision.IsRepack = true;
            _chapters.First().ChapterFileId = 1;
            _chapters.First().ChapterFile = Builder<ChapterFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(e => e.ParsedChapterInfo = _parsedChapterInfo)
                                                      .With(e => e.Chapters = _chapters)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_repack_but_auto_download_repacks_is_true()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.PreferAndUpgrade);

            _parsedChapterInfo.Quality.Revision.IsRepack = true;
            _chapters.First().ChapterFileId = 1;
            _chapters.First().ChapterFile = Builder<ChapterFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(e => e.ParsedChapterInfo = _parsedChapterInfo)
                                                      .With(e => e.Chapters = _chapters)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_repack_but_auto_download_repacks_is_false()
        {
            Mocker.GetMock<IConfigService>()
            .Setup(s => s.DownloadPropersAndRepacks)
            .Returns(ProperDownloadTypes.DoNotUpgrade);

            _parsedChapterInfo.Quality.Revision.IsRepack = true;
            _chapters.First().ChapterFileId = 1;
            _chapters.First().ChapterFile = Builder<ChapterFile>.CreateNew()
                                                                .With(e => e.Quality = new QualityModel(Quality.ScanLQ))
                                                                .With(e => e.ReleaseGroup = "Sonarr")
                                                                .Build();

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(e => e.ParsedChapterInfo = _parsedChapterInfo)
                                                      .With(e => e.Chapters = _chapters)
                                                      .Build();

            Subject.IsSatisfiedBy(remoteChapter, new()).Accepted.Should().BeFalse();
        }
    }
}
