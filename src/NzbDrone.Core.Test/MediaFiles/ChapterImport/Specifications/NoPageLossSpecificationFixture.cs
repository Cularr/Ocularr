using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class NoPageLossSpecificationFixture : CoreTest<NoPageLossSpecification>
    {
        private LocalWork _localWork;
        private WorkFile _existing;

        [SetUp]
        public void Setup()
        {
            GivenOwnFileCoverage();

            _existing = new WorkFile { Id = 1, MediaInfo = new ComicMediaInfoModel { PageCount = 24 } };

            _localWork = new LocalWork
            {
                Path = "/downloads/Test Manga c001.cbz",
                Series = new Series(),
                MediaInfo = new ComicMediaInfoModel { PageCount = 24 },
                Works = new List<Work>
                {
                    new Work { Id = 1, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { _existing } }
                }
            };
        }

        [TestCase(24)]
        [TestCase(22)]
        [TestCase(30)]
        public void should_accept_when_pages_are_kept(int pages)
        {
            _localWork.MediaInfo.PageCount = pages;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_upgrade_loses_pages()
        {
            _localWork.MediaInfo.PageCount = 12;

            var decision = Subject.IsSatisfiedBy(_localWork, null);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(ImportRejectionReason.FewerPages);
        }

        [Test]
        public void should_accept_when_pages_match_upstream_count()
        {
            _existing.MediaInfo.PageCount = 30;
            _localWork.Works[0].PageCount = 24;
            _localWork.MediaInfo.PageCount = 24;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_below_upstream_count_and_existing_file()
        {
            _localWork.Works[0].PageCount = 24;
            _localWork.MediaInfo.PageCount = 12;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_when_no_existing_file()
        {
            _localWork.Works[0].FileState = WorkFileState.Missing;
            _localWork.Works[0].WorkFiles = new List<WorkFile>();
            _localWork.MediaInfo.PageCount = 12;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_page_count_is_unknown()
        {
            _existing.MediaInfo = null;
            _localWork.MediaInfo.PageCount = 12;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_webtoon_with_different_page_slicing()
        {
            _existing.MediaInfo.IsWebtoon = true;
            _localWork.MediaInfo.PageCount = 6;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_combined_release_loses_pages()
        {
            GivenCombinedRelease();
            _localWork.MediaInfo.PageCount = 24;

            var decision = Subject.IsSatisfiedBy(_localWork, null);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(ImportRejectionReason.FewerPages);
        }

        [Test]
        public void should_accept_when_combined_release_keeps_pages()
        {
            GivenCombinedRelease();
            _localWork.MediaInfo.PageCount = 44;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_compare_when_existing_file_covers_other_works()
        {
            var outside = new Work { Id = 9, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { _existing } };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(works => WorkCoverage.Build(works, null, f => works.Append(outside).Where(w => w.WorkFiles.Value.Contains(f)).ToList()));

            _localWork.MediaInfo.PageCount = 12;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_compare_when_a_work_has_several_files()
        {
            _localWork.Works[0].WorkFiles = new List<WorkFile> { _existing, new WorkFile { Id = 2, MediaInfo = new ComicMediaInfoModel { PageCount = 24 } } };
            _localWork.MediaInfo.PageCount = 12;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        private void GivenCombinedRelease()
        {
            _localWork.Works.Add(new Work { Id = 2, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { _existing } });
            _localWork.Works.Add(new Work { Id = 3, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { new WorkFile { Id = 2, MediaInfo = new ComicMediaInfoModel { PageCount = 20 } } } });
        }
    }
}
