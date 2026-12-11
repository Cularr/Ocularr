using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.WorkTests;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SharedWorkUpgradeSpecificationFixture : CoreTest
    {
        private Series _magazine;
        private Work _chapter;
        private List<WorkFile> _files;

        [SetUp]
        public void Setup()
        {
            CustomFormatsTestHelpers.GivenCustomFormats();

            _magazine = new Series
            {
                Id = 2,
                QualityProfile = new QualityProfile
                {
                    UpgradeAllowed = true,
                    Cutoff = Quality.HybridHQ.Id,
                    Items = Qualities.QualityFixture.GetDefaultQualities(),
                    FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("None"),
                    MinFormatScore = 0
                }
            };

            _files = new List<WorkFile>();
            _chapter = new Work { Id = 10, SeriesId = 2, Kind = WorkKind.Chapter, FileState = WorkFileState.Direct, WorkFiles = _files };
            var seriesWorks = new SeriesWorks { Works = new List<Work> { _chapter } };

            Mocker.GivenCoverage(works => WorkCoverage.Build(works, seriesWorks, f => new List<Work> { _chapter }));

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<WorkFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.PreferAndUpgrade);

            Mocker.Resolve<UpgradableSpecification>();
            Mocker.Resolve<PartialChapterUpgradableSpecification>();
        }

        private WorkFile GivenFile(int id, int seriesId, Quality quality, string group = null, DateTime? added = null)
        {
            var file = new WorkFile { Id = id, SeriesId = seriesId, Quality = new QualityModel(quality), Languages = new List<Language> { Language.English }, ReleaseGroup = group, DateAdded = added ?? DateTime.UtcNow };
            _files.Add(file);

            return file;
        }

        private RemoteWork Release(Revision revision = null, string group = null)
        {
            return new RemoteWork
            {
                Series = _magazine,
                ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.RetailLQ, revision), Languages = new List<Language> { Language.English }, ReleaseGroup = group },
                Works = new List<Work> { _chapter },
                CustomFormats = new List<CustomFormat>()
            };
        }

        [Test]
        public void should_upgrade_own_file_when_another_series_holds_a_better_one()
        {
            GivenFile(1, 1, Quality.HybridHQ);
            GivenFile(2, 2, Quality.ScanLQ);

            Mocker.Resolve<UpgradeDiskSpecification>().IsSatisfiedBy(Release(), new()).Accepted.Should().BeTrue();
            Mocker.Resolve<UpgradeAllowedSpecification>().IsSatisfiedBy(Release(), new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_judge_the_shared_file_when_the_series_has_none()
        {
            GivenFile(1, 1, Quality.HybridHQ);

            Mocker.Resolve<UpgradeDiskSpecification>().IsSatisfiedBy(Release(), new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_import_over_own_file_when_another_series_holds_a_better_one()
        {
            GivenFile(1, 1, Quality.HybridHQ);
            GivenFile(2, 2, Quality.ScanLQ);

            var localWork = new LocalWork
            {
                Series = _magazine,
                Works = new List<Work> { _chapter },
                Quality = new QualityModel(Quality.RetailLQ),
                Languages = new List<Language> { Language.English },
                CustomFormats = new List<CustomFormat>(),
                FileChapterInfo = new ParsedWorkInfo()
            };

            Mocker.Resolve<UpgradeSpecification>().IsSatisfiedBy(localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_block_an_unwanted_upgrade_by_another_series_worse_file()
        {
            _magazine.QualityProfile.Value.UpgradeAllowed = false;
            GivenFile(1, 1, Quality.ScanLQ);
            GivenFile(2, 2, Quality.RetailLQ);

            Mocker.Resolve<UpgradeAllowedSpecification>().IsSatisfiedBy(Release(), new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_drop_another_series_part_file_when_the_series_holds_the_chapter()
        {
            var own = new WorkFile { Id = 1, SeriesId = 2 };
            var foreign = new WorkFile { Id = 2, SeriesId = 1 };

            var coverage = new WorkCoverage
            {
                Units = new List<CoveredWork> { new() { Work = _chapter, Files = new List<WorkFile> { own, foreign }, PartFiles = new List<WorkFile> { foreign } } },
                Files = new List<WorkFile> { own, foreign }
            };

            coverage.ForSeries(2).AllFiles.Should().ContainSingle().Which.Should().BeSameAs(own);
        }

        [Test]
        public void should_keep_a_shared_file_another_unit_still_needs()
        {
            var own = new WorkFile { Id = 1, SeriesId = 2 };
            var shared = new WorkFile { Id = 5, SeriesId = 1 };
            var other = new Work { Id = 11, SeriesId = 2, Kind = WorkKind.Chapter };

            var coverage = new WorkCoverage
            {
                Units = new List<CoveredWork>
                {
                    new() { Work = _chapter, Files = new List<WorkFile> { own, shared } },
                    new() { Work = other, Files = new List<WorkFile> { new() { Id = 5, SeriesId = 1 } } }
                },
                Files = new List<WorkFile> { own, shared }
            };

            coverage.ForSeries(2).AllFiles.Should().Contain(f => f.Id == 5);
        }

        [Test]
        public void should_complete_own_partial_chapter_when_another_series_holds_the_chapter()
        {
            var part = new WorkFile { Id = 1, SeriesId = 2, Quality = new QualityModel(Quality.RetailLQ), Languages = new List<Language> { Language.English } };
            var full = new WorkFile { Id = 2, SeriesId = 1, Quality = new QualityModel(Quality.RetailLQ), Languages = new List<Language> { Language.English } };
            _files.Add(full);

            Mocker.GivenCoverage(_ => new WorkCoverage
            {
                Units = new List<CoveredWork> { new() { Work = _chapter, Files = new List<WorkFile> { full, part }, PartFiles = new List<WorkFile> { part }, Parts = new List<Work> { Part(11, part), Part(12) } } },
                Files = new List<WorkFile> { full, part }
            });

            Mocker.Resolve<UpgradeDiskSpecification>().IsSatisfiedBy(Release(), new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_take_a_complete_part_set_as_partial()
        {
            var first = new WorkFile { Id = 1, SeriesId = 2, Quality = new QualityModel(Quality.RetailLQ), Languages = new List<Language> { Language.English } };
            var second = new WorkFile { Id = 2, SeriesId = 2, Quality = new QualityModel(Quality.RetailLQ), Languages = new List<Language> { Language.English } };
            _chapter.FileState = WorkFileState.Indirect;

            Mocker.GivenCoverage(_ => new WorkCoverage
            {
                Units = new List<CoveredWork> { new() { Work = _chapter, Files = new List<WorkFile> { first, second }, PartFiles = new List<WorkFile> { first, second }, Parts = new List<Work> { Part(11, first), Part(12, second) } } },
                Files = new List<WorkFile> { first, second }
            });

            Mocker.Resolve<UpgradeDiskSpecification>().IsSatisfiedBy(Release(), new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_complete_own_partial_chapter_when_a_part_holds_only_some_chapter_parts()
        {
            var chapterPartFile = new WorkFile { Id = 1, SeriesId = 2, IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2, Quality = new QualityModel(Quality.RetailLQ), Languages = new List<Language> { Language.English } };
            var part = new WorkFile { Id = 3, SeriesId = 2, Quality = new QualityModel(Quality.RetailLQ), Languages = new List<Language> { Language.English } };
            var full = new WorkFile { Id = 2, SeriesId = 1, Quality = new QualityModel(Quality.RetailLQ), Languages = new List<Language> { Language.English } };
            _files.Add(full);

            Mocker.GivenCoverage(_ => new WorkCoverage
            {
                Units = new List<CoveredWork> { new() { Work = _chapter, Files = new List<WorkFile> { full, chapterPartFile, part }, PartFiles = new List<WorkFile> { chapterPartFile, part }, Parts = new List<Work> { Part(11, chapterPartFile), Part(12, part) } } },
                Files = new List<WorkFile> { full, chapterPartFile, part }
            });

            Mocker.Resolve<UpgradeDiskSpecification>().IsSatisfiedBy(Release(), new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_take_held_chapter_parts_as_missing_for_a_chapter_part_release()
        {
            WorkFile Held(int id, int? chapterPart) => new() { Id = id, SeriesId = 1, IsChapterPart = chapterPart.HasValue, ChapterPart = chapterPart, ChapterPartTotal = chapterPart.HasValue ? 2 : null, Quality = new QualityModel(Quality.RetailLQ), Languages = new List<Language> { Language.English } };

            var whole = Held(1, null);
            var first = Held(2, 1);
            var second = Held(3, 2);
            _chapter.FileState = WorkFileState.Indirect;

            Mocker.GivenCoverage(_ => new WorkCoverage
            {
                Units = new List<CoveredWork> { new() { Work = _chapter, Files = new List<WorkFile> { whole, first, second }, PartFiles = new List<WorkFile> { whole, first, second }, Parts = new List<Work> { Part(11, whole), Part(12, first, second) } } },
                Files = new List<WorkFile> { whole, first, second }
            });

            var release = Release();
            release.ParsedWorkInfo.IsChapterPart = true;
            release.ParsedWorkInfo.ChapterPart = 1;

            Mocker.Resolve<UpgradeDiskSpecification>().IsSatisfiedBy(release, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_cover_own_files_of_parts_held_through_another_series_chapter()
        {
            var full = new WorkFile { Id = 1, SeriesId = 1 };
            var chapterPartFile = new WorkFile { Id = 2, SeriesId = 2, IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2 };
            var whole = new WorkFile { Id = 3, SeriesId = 2 };
            var chapter = new Work { Id = 10, Kind = WorkKind.Chapter, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { full } };
            var first = new Work { Id = 11, Kind = WorkKind.PartialChapter, FileState = WorkFileState.Indirect, WorkFiles = new List<WorkFile> { chapterPartFile } };
            var second = new Work { Id = 12, Kind = WorkKind.PartialChapter, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { whole } };
            var seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { chapter, first, second },
                Bindings = new List<WorkBinding> { new() { ParentWorkId = 10, ChildWorkId = 11 }, new() { ParentWorkId = 10, ChildWorkId = 12 } }
            };

            var coverage = WorkCoverage.Build(new List<Work> { chapter }, seriesWorks, f => new List<Work> { chapter });

            coverage.ForSeries(2).AllFiles.Should().Contain(f => f.Id == 2);
        }

        private static Work Part(int id, params WorkFile[] files)
        {
            var held = files.ToList();

            return new Work { Id = id, Kind = WorkKind.PartialChapter, FileState = held.Any() ? WorkFileState.Direct : WorkFileState.Missing, WorkFiles = held };
        }

        [Test]
        public void should_judge_revisions_by_own_files_only()
        {
            GivenFile(1, 1, Quality.RetailLQ, "B", DateTime.UtcNow.AddDays(-30));
            GivenFile(2, 2, Quality.RetailLQ, "A");
            _magazine.Ordering = Order.Sequential;

            var repack = Release(new Revision(2, isRepack: true), "A");

            Mocker.Resolve<RepackSpecification>().IsSatisfiedBy(repack, new()).Accepted.Should().BeTrue();
            Mocker.Resolve<SequentialVersionUpgradeSpecification>().IsSatisfiedBy(repack, new()).Accepted.Should().BeTrue();
            Mocker.Resolve<ProperSpecification>().IsSatisfiedBy(repack, new()).Accepted.Should().BeTrue();
        }
    }
}
