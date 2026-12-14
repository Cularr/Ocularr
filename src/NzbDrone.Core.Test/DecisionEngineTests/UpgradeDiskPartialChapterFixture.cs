using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.WorkTests;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class UpgradeDiskPartialChapterFixture : CoreTest<UpgradeDiskSpecification>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private Dictionary<int, Work> _fileWorks;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<UpgradableSpecification>();
            Mocker.Resolve<PartialChapterUpgradableSpecification>();

            CustomFormatsTestHelpers.GivenCustomFormats();

            _series = Builder<Series>.CreateNew()
                .With(c => c.QualityProfile = new QualityProfile
                {
                    UpgradeAllowed = true,
                    Cutoff = Quality.HybridHQ.Id,
                    Items = Qualities.QualityFixture.GetDefaultQualities(),
                    FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("None"),
                    MinFormatScore = 0,
                })
                .Build();

            _seriesWorks = new SeriesWorks { Works = new List<Work>() };
            _fileWorks = new Dictionary<int, Work>();

            Mocker.GivenCoverage(works => WorkCoverage.Build(works, _seriesWorks, f => new List<Work> { _fileWorks[f.Id] }));

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<WorkFile>()))
                  .Returns(new List<CustomFormat>());
        }

        private Work GivenChapterWithOnePart(int id, QualityModel held)
        {
            var file = new WorkFile { Id = id * 100, Quality = held, Languages = new List<Language> { Language.English } };
            var chapter = new Work { Id = id, Kind = WorkKind.Chapter, FileState = WorkFileState.Partial, WorkFiles = new List<WorkFile>() };
            var part1 = new Work { Id = id + 1, Kind = WorkKind.PartialChapter, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { file } };
            var part2 = new Work { Id = id + 2, Kind = WorkKind.PartialChapter, FileState = WorkFileState.Missing, WorkFiles = new List<WorkFile>() };

            _seriesWorks.Works.AddRange(new[] { chapter, part1, part2 });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part1.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = part2.Id });
            _fileWorks[file.Id] = part1;

            return chapter;
        }

        private RemoteWork GivenRelease(QualityModel quality, params Work[] works)
        {
            return new RemoteWork
            {
                Series = _series,
                ParsedWorkInfo = new ParsedWorkInfo { Quality = quality, Languages = new List<Language> { Language.English } },
                Works = new List<Work>(works),
                CustomFormats = new List<CustomFormat>()
            };
        }

        private void GivenHeldCustomFormatScore()
        {
            var customFormat = new CustomFormat("My Format", new ResolutionSpecification { Value = (int)ResolutionTier.HQ }) { Id = 1 };

            _series.QualityProfile.Value.FormatItems = new List<ProfileFormatItem> { new ProfileFormatItem { Format = customFormat, Score = 50 } };

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<WorkFile>()))
                  .Returns(new List<CustomFormat> { customFormat });
        }

        [Test]
        public void should_accept_equal_chapter_release_that_completes_partial_chapter()
        {
            var chapter = GivenChapterWithOnePart(1, new QualityModel(Quality.HybridHQ));

            Subject.IsSatisfiedBy(GivenRelease(new QualityModel(Quality.HybridHQ), chapter), new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_worse_chapter_release_over_partial_chapter()
        {
            var chapter = GivenChapterWithOnePart(1, new QualityModel(Quality.RetailLQ));

            Subject.IsSatisfiedBy(GivenRelease(new QualityModel(Quality.ScanLQ), chapter), new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_chapter_release_with_lower_custom_format_score_than_part()
        {
            var chapter = GivenChapterWithOnePart(1, new QualityModel(Quality.HybridHQ));
            GivenHeldCustomFormatScore();

            Subject.IsSatisfiedBy(GivenRelease(new QualityModel(Quality.HybridHQ), chapter), new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_lower_revision_over_part_when_propers_are_preferred()
        {
            var chapter = GivenChapterWithOnePart(1, new QualityModel(Quality.HybridHQ, new Revision(version: 2)));

            Subject.IsSatisfiedBy(GivenRelease(new QualityModel(Quality.HybridHQ), chapter), new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_lower_revision_over_part_when_propers_are_not_preferred()
        {
            var chapter = GivenChapterWithOnePart(1, new QualityModel(Quality.HybridHQ, new Revision(version: 2)));

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Subject.IsSatisfiedBy(GivenRelease(new QualityModel(Quality.HybridHQ), chapter), new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_equal_chapter_release_that_completes_imported_chapter_part()
        {
            var file = new WorkFile { Id = 100, Quality = new QualityModel(Quality.HybridHQ), Languages = new List<Language> { Language.English }, IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2 };
            var chapter = new Work { Id = 1, Kind = WorkKind.Chapter, FileState = WorkFileState.Partial, WorkFiles = new List<WorkFile> { file } };

            _seriesWorks.Works.Add(chapter);
            _fileWorks[file.Id] = chapter;

            Subject.IsSatisfiedBy(GivenRelease(new QualityModel(Quality.HybridHQ), chapter), new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_equal_volume_pack_that_completes_partial_chapters()
        {
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, FileState = WorkFileState.Partial, WorkFiles = new List<WorkFile>() };
            var first = GivenChapterWithOnePart(10, new QualityModel(Quality.HybridHQ));
            var second = GivenChapterWithOnePart(20, new QualityModel(Quality.HybridHQ));

            _seriesWorks.Works.Add(volume);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = first.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = second.Id });

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.VolumePackUpgrade)
                  .Returns(VolumePackUpgradeType.Any);

            var release = GivenRelease(new QualityModel(Quality.HybridHQ), volume);
            release.ParsedWorkInfo.FullVolume = true;

            Subject.IsSatisfiedBy(release, new()).Accepted.Should().BeTrue();
        }
    }
}
