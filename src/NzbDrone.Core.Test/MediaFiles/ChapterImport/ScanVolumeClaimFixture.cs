using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class ScanVolumeClaimFixture : CoreTest<ScanImportDecisionMaker>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private Work _english;
        private Work _japanese;
        private List<ImportDecision> _decisions;
        private List<WorkFileWork> _stored;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                .With(s => s.Id = 1)
                .With(s => s.AddOptions = null)
                .With(s => s.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                .Build();

            _english = new Work { Id = 1, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 };
            _japanese = new Work { Id = 2, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 };

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { _english, _japanese },
                Collections = new List<WorkCollection>
                {
                    new() { Id = 1, Kind = WorkKind.Volume, Language = "en", Monitored = true },
                    new() { Id = 2, Kind = WorkKind.Volume, Language = "ja" }
                },
                Members = new List<WorkCollectionMember>
                {
                    new() { CollectionId = 1, WorkId = _english.Id },
                    new() { CollectionId = 2, WorkId = _japanese.Id }
                }
            };

            _decisions = new List<ImportDecision>();
            _stored = new List<WorkFileWork>();

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), _series, false))
                  .Returns(() => _decisions);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Setup(s => s.GetByWorkIds(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _stored.Where(l => ids.Contains(l.WorkId)).ToList());

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => new ImportDecision(l));
        }

        private LocalWork GivenFile(string name, Language language, Quality quality, long size = 100)
        {
            var localWork = new LocalWork
            {
                Path = name,
                Series = _series,
                Works = new List<Work> { _english },
                Languages = new List<Language> { language },
                LanguageDetected = true,
                Quality = new QualityModel(quality),
                Size = size
            };

            _decisions.Add(new ImportDecision(localWork));

            return localWork;
        }

        private List<ImportDecision> Decide()
        {
            return Subject.GetImportDecisions(_decisions.Select(d => d.LocalWork.Path).ToList(), _series);
        }

        [Test]
        public void should_move_worse_file_of_same_volume_to_its_own_free_edition()
        {
            var english = GivenFile("Series Title v01 (English).cbz", Language.English, Quality.DigitalHQ);
            var japanese = GivenFile("Series Title v01 (Japanese).cbz", Language.Japanese, Quality.DigitalMQ);

            var decisions = Decide();

            decisions.Should().OnlyContain(d => d.Approved);
            english.Works.Should().Equal(_english);
            japanese.Works.Should().Equal(_japanese);
        }

        [Test]
        public void should_let_larger_file_keep_the_volume_at_equal_quality()
        {
            var small = GivenFile("Series Title v01 (Japanese).cbz", Language.Japanese, Quality.DigitalHQ, 100);
            var large = GivenFile("Series Title v01 (English).cbz", Language.English, Quality.DigitalHQ, 200);

            Decide();

            large.Works.Should().Equal(_english);
            small.Works.Should().Equal(_japanese);
        }

        [Test]
        public void should_reject_worse_file_when_its_own_edition_is_taken()
        {
            _stored.Add(new WorkFileWork { WorkFileId = 50, WorkId = _japanese.Id });
            GivenFile("Series Title v01 (English).cbz", Language.English, Quality.DigitalHQ);
            var japanese = GivenFile("Series Title v01 (Japanese).cbz", Language.Japanese, Quality.DigitalMQ);

            var decisions = Decide();

            decisions.Single(d => d.LocalWork == japanese).Approved.Should().BeFalse();
            decisions.Single(d => d.LocalWork == japanese).Rejections.Single().Reason.Should().Be(ImportRejectionReason.VolumeAlreadyHasFile);
        }

        [Test]
        public void should_reject_file_when_volume_and_its_own_edition_already_have_a_file()
        {
            _stored.Add(new WorkFileWork { WorkFileId = 50, WorkId = _english.Id });
            var english = GivenFile("Series Title v01 (English).cbz", Language.English, Quality.DigitalHQ);

            Decide().Single().Approved.Should().BeFalse();
            english.Works.Should().Equal(_english);
        }

        [Test]
        public void should_move_new_file_to_own_free_edition_when_volume_already_has_a_file()
        {
            _stored.Add(new WorkFileWork { WorkFileId = 50, WorkId = _english.Id });
            var japanese = GivenFile("Series Title v01 (Japanese).cbz", Language.Japanese, Quality.DigitalHQ);

            Decide().Single().Approved.Should().BeTrue();
            japanese.Works.Should().Equal(_japanese);
        }

        [TestCase(false, true, ImportRejectionReason.NotQualityUpgrade)]
        [TestCase(true, false, ImportRejectionReason.NotQualityUpgrade)]
        [TestCase(false, true, ImportRejectionReason.ExistingFileHasMoreChapters)]
        [TestCase(false, true, ImportRejectionReason.FewerPages)]
        public void should_try_own_free_edition_for_file_that_is_not_an_upgrade(bool ownEditionTaken, bool approved, ImportRejectionReason reason)
        {
            _stored.Add(new WorkFileWork { WorkFileId = 50, WorkId = _english.Id });

            if (ownEditionTaken)
            {
                _stored.Add(new WorkFileWork { WorkFileId = 51, WorkId = _japanese.Id });
            }

            var japanese = GivenFile("Series Title v01 (Japanese).cbz", Language.Japanese, Quality.DigitalMQ);
            _decisions[0] = new ImportDecision(japanese, new ImportRejection(reason, "Not an upgrade"));

            var decision = Decide().Single();

            decision.Approved.Should().Be(approved);
            japanese.Works.Should().Equal(approved ? _japanese : _english);
        }

        [Test]
        public void should_check_moved_file_again_against_its_new_volume()
        {
            _stored.Add(new WorkFileWork { WorkFileId = 50, WorkId = _english.Id });
            GivenFile("Series Title v01 (Japanese).cbz", Language.Japanese, Quality.DigitalHQ);

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => new ImportDecision(l, new ImportRejection(ImportRejectionReason.FewerPages, "Fewer pages")));

            Decide().Single().Rejections.Single().Reason.Should().Be(ImportRejectionReason.FewerPages);
        }

        [Test]
        public void should_drop_chapter_covered_by_new_volume_of_moved_file()
        {
            var chapter = new Work { Id = 3, SeriesId = 1, Kind = WorkKind.Chapter, Number = 5 };
            _seriesWorks.Works.Add(chapter);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = _japanese.Id, ChildWorkId = chapter.Id });
            _stored.Add(new WorkFileWork { WorkFileId = 50, WorkId = _english.Id });
            var moved = GivenFile("Series Title v01 + 005 (Japanese).cbz", Language.Japanese, Quality.DigitalHQ);
            moved.Works.Add(chapter);

            Decide();

            moved.Works.Should().Equal(_japanese);
        }

        [Test]
        public void should_recalculate_custom_formats_of_moved_file()
        {
            _stored.Add(new WorkFileWork { WorkFileId = 50, WorkId = _english.Id });
            var moved = GivenFile("Series Title v01 (Japanese).cbz", Language.Japanese, Quality.DigitalHQ);

            Decide();

            Mocker.GetMock<ILocalWorkCustomFormatCalculationService>()
                  .Verify(v => v.UpdateChapterCustomFormats(It.Is<LocalWork>(l => l == moved && l.Works.Single() == _japanese)), Times.Once());
        }

        [Test]
        public void should_move_untagged_file_to_shown_edition_and_take_its_language()
        {
            _series.OriginalLanguage = Language.English;
            _series.SelectedCollectionId = 2;
            _stored.Add(new WorkFileWork { WorkFileId = 50, WorkId = _english.Id });
            var untagged = GivenFile("Series Title v01.cbz", Language.English, Quality.DigitalHQ);
            untagged.LanguageDetected = false;

            Decide();

            untagged.Works.Should().Equal(_japanese);
            untagged.Languages.Should().Equal(Language.Japanese);
        }

        [Test]
        public void should_reject_untagged_file_when_shown_edition_already_has_the_volume()
        {
            _series.OriginalLanguage = Language.Japanese;
            _series.SelectedCollectionId = 1;
            _stored.Add(new WorkFileWork { WorkFileId = 50, WorkId = _english.Id });
            var untagged = GivenFile("Series Title v01.cbz", Language.English, Quality.DigitalHQ);
            untagged.LanguageDetected = false;

            var decisions = Decide();

            decisions.Single(d => d.LocalWork == untagged).Rejections.Single().Reason.Should().Be(ImportRejectionReason.VolumeAlreadyHasFile);
        }

        [Test]
        public void should_reject_worse_file_instead_of_moving_it_to_edition_of_other_language()
        {
            var englishVolume = new Work { Id = 3, SeriesId = 1, Kind = WorkKind.Volume, Number = 8 };
            var frenchVolume = new Work { Id = 4, SeriesId = 1, Kind = WorkKind.Volume, Number = 8 };

            _seriesWorks.Works.AddRange(new[] { englishVolume, frenchVolume });
            _seriesWorks.Collections.Add(new WorkCollection { Id = 3, Kind = WorkKind.Volume, Language = "fr" });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 1, WorkId = englishVolume.Id });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 3, WorkId = frenchVolume.Id });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 3, WorkId = 5 });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 3, WorkId = 6 });

            var better = GivenFile("Series Title v08 (Spanish) (HQ).cbz", Language.Spanish, Quality.DigitalHQ);
            var worse = GivenFile("Series Title v08 (Spanish).cbz", Language.Spanish, Quality.DigitalMQ);
            better.Works = new List<Work> { englishVolume };
            worse.Works = new List<Work> { englishVolume };

            var decisions = Decide();

            decisions.Single(d => d.LocalWork == better).Approved.Should().BeTrue();
            decisions.Single(d => d.LocalWork == worse).Rejections.Single().Reason.Should().Be(ImportRejectionReason.VolumeAlreadyHasFile);
            worse.Works.Should().Equal(englishVolume);
        }
    }
}
