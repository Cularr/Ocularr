using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.SeriesStats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.SeriesStatsTests
{
    [TestFixture]
    public class VolumeStatisticsFixture : DbTest<SeriesStatisticsRepository, Series>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());

            _series = Builder<Series>.CreateNew().BuildNew();
            _series.Id = Db.Insert(_series).Id;
        }

        private Work GivenWork(WorkKind kind, decimal? number, string label = null, bool inEdition = true, WorkFileState fileState = WorkFileState.Missing, int? volumeNumber = null)
        {
            var work = Builder<Work>.CreateNew()
                                    .With(w => w.SeriesId = _series.Id)
                                    .With(w => w.ForeignWorkId = Guid.NewGuid())
                                    .With(w => w.Kind = kind)
                                    .With(w => w.Number = number)
                                    .With(w => w.NumberLabel = label)
                                    .With(w => w.VolumeNumber = volumeNumber)
                                    .With(w => w.InEdition = inEdition)
                                    .With(w => w.FileState = fileState)
                                    .With(w => w.Monitored = true)
                                    .With(w => w.ReleaseDateUtc = DateTime.UtcNow.AddDays(-1))
                                    .BuildNew();

            return Db.Insert(work);
        }

        private List<Work> GivenChapters(Work volume, params WorkFileState[] states)
        {
            return states.Select(state =>
            {
                var chapter = GivenWork(WorkKind.Chapter, null, null, true, state, (int?)volume.EffectiveNumber);
                Db.Insert(new WorkBinding { SeriesId = _series.Id, ParentWorkId = volume.Id, ChildWorkId = chapter.Id });

                return chapter;
            }).ToList();
        }

        private void GivenFile(long size, params Work[] works)
        {
            var file = Builder<WorkFile>.CreateNew()
                                        .With(f => f.SeriesId = _series.Id)
                                        .With(f => f.Size = size)
                                        .With(f => f.Quality = new QualityModel(Quality.ScanMQ))
                                        .With(f => f.Languages = new List<Language> { Language.English })
                                        .BuildNew();

            file = Db.Insert(file);

            foreach (var work in works)
            {
                Db.Insert(new WorkFileWork { WorkFileId = file.Id, WorkId = work.Id });
            }
        }

        [Test]
        public void should_give_labeled_volume_its_own_statistics()
        {
            var volume = GivenWork(WorkKind.Volume, 1);
            var special = GivenWork(WorkKind.Volume, 2, "Special", fileState: WorkFileState.Partial);
            GivenChapters(volume, WorkFileState.Missing);
            var specialChapters = GivenChapters(special, WorkFileState.Direct, WorkFileState.Missing);
            GivenFile(100, specialChapters[0]);

            var stats = Subject.VolumeStatistics(_series.Id).Single(s => s.WorkId == special.Id);

            stats.TotalChapterCount.Should().Be(2);
            stats.WorkFileCount.Should().Be(1);
            stats.FileCount.Should().Be(1);
            stats.SizeOnDisk.Should().Be(100);
        }

        [Test]
        public void should_keep_statistics_of_duplicate_volume_numbers_apart()
        {
            var first = GivenWork(WorkKind.Volume, 1);
            var second = GivenWork(WorkKind.Volume, 1, fileState: WorkFileState.Indirect);
            GivenChapters(first, WorkFileState.Direct, WorkFileState.Missing, WorkFileState.Missing);
            var secondChapters = GivenChapters(second, WorkFileState.Direct);
            GivenFile(300, secondChapters[0]);

            var stats = Subject.VolumeStatistics(_series.Id);

            stats.Single(s => s.WorkId == first.Id).TotalChapterCount.Should().Be(3);
            stats.Single(s => s.WorkId == first.Id).FileCount.Should().Be(0);
            stats.Single(s => s.WorkId == second.Id).TotalChapterCount.Should().Be(1);
            stats.Single(s => s.WorkId == second.Id).SizeOnDisk.Should().Be(300);
        }

        [Test]
        public void should_not_give_volume_outside_selected_edition_statistics()
        {
            var selected = GivenWork(WorkKind.Volume, 1);
            GivenWork(WorkKind.Volume, 1, null, false);
            GivenChapters(selected, WorkFileState.Missing);

            Subject.VolumeStatistics(_series.Id).Select(s => s.WorkId).Should().Equal(selected.Id);
        }

        [Test]
        public void should_count_volume_without_chapters_by_its_own_file()
        {
            var volume = GivenWork(WorkKind.Volume, null, "Special", true, WorkFileState.Direct);
            GivenFile(50, volume);

            var stats = Subject.VolumeStatistics(_series.Id).Single();

            stats.WorkId.Should().Be(volume.Id);
            stats.TotalChapterCount.Should().Be(1);
            stats.WorkFileCount.Should().Be(1);
            stats.SizeOnDisk.Should().Be(50);
        }

        [Test]
        public void should_count_volume_file_and_chapter_files_once()
        {
            var volume = GivenWork(WorkKind.Volume, 1, null, true, WorkFileState.Direct);
            var chapters = GivenChapters(volume, WorkFileState.Indirect, WorkFileState.Indirect);
            GivenFile(10, volume, chapters[0], chapters[1]);
            GivenFile(20, chapters[1]);

            var stats = Subject.VolumeStatistics(_series.Id).Single();

            stats.TotalChapterCount.Should().Be(2);
            stats.WorkFileCount.Should().Be(2);
            stats.FileCount.Should().Be(2);
            stats.SizeOnDisk.Should().Be(30);
        }

        [Test]
        public void should_count_partial_chapter_files_in_volume_but_not_as_chapters()
        {
            var volume = GivenWork(WorkKind.Volume, 1, fileState: WorkFileState.Indirect);
            var chapter = GivenChapters(volume, WorkFileState.Indirect).Single();
            var partials = new[] { 1.1m, 1.2m }.Select(n =>
            {
                var partial = GivenWork(WorkKind.PartialChapter, n, null, true, WorkFileState.Direct, 1);
                Db.Insert(new WorkBinding { SeriesId = _series.Id, ParentWorkId = chapter.Id, ChildWorkId = partial.Id });

                return partial;
            }).ToList();
            GivenFile(10, partials[0]);
            GivenFile(20, partials[1]);

            var stats = Subject.VolumeStatistics(_series.Id).Single();

            stats.TotalChapterCount.Should().Be(1);
            stats.FileCount.Should().Be(2);
            stats.SizeOnDisk.Should().Be(30);
        }

        [Test]
        public void should_count_shared_volume_by_its_own_file_when_chapters_are_bound_in_another_series()
        {
            var volume = GivenWork(WorkKind.Volume, 1, null, true, WorkFileState.Direct);
            GivenChapters(volume, WorkFileState.Indirect);
            GivenFile(50, volume);
            Mocker.Resolve<WorkRepository>().InsertLinks(new[] { new Work { Id = volume.Id, SeriesId = _series.Id + 1, Monitored = true } });

            var stats = Subject.VolumeStatistics(_series.Id + 1).Single();

            stats.WorkId.Should().Be(volume.Id);
            stats.TotalChapterCount.Should().Be(1);
        }

        [Test]
        public void should_get_volume_statistics_for_all_series()
        {
            var volume = GivenWork(WorkKind.Volume, 1);
            GivenChapters(volume, WorkFileState.Missing);

            Subject.VolumeStatistics().Should().ContainSingle(s => s.WorkId == volume.Id && s.SeriesId == _series.Id);
        }

        [Test]
        public void should_not_count_chapters_held_by_another_edition_for_missing_volume()
        {
            var volume = GivenWork(WorkKind.Volume, 1);
            GivenChapters(volume, WorkFileState.Indirect, WorkFileState.Indirect);

            var stats = Subject.VolumeStatistics(_series.Id).Single(s => s.WorkId == volume.Id);

            stats.WorkFileCount.Should().Be(0);
        }

        [Test]
        public void should_count_chapters_of_held_volume()
        {
            var volume = GivenWork(WorkKind.Volume, 1, fileState: WorkFileState.Direct);
            GivenChapters(volume, WorkFileState.Indirect, WorkFileState.Indirect);

            var stats = Subject.VolumeStatistics(_series.Id).Single(s => s.WorkId == volume.Id);

            stats.WorkFileCount.Should().Be(2);
        }

        [Test]
        public void should_not_show_size_of_files_held_through_chapters_for_missing_volume()
        {
            var volume = GivenWork(WorkKind.Volume, 1);
            var chapters = GivenChapters(volume, WorkFileState.Indirect, WorkFileState.Indirect);
            GivenFile(100, chapters.ToArray());

            var stats = Subject.VolumeStatistics(_series.Id).Single(s => s.WorkId == volume.Id);

            stats.SizeOnDisk.Should().Be(0);
        }

        [Test]
        public void should_not_show_size_of_other_volume_file_held_through_chapters_for_volume_with_own_file()
        {
            var volume = GivenWork(WorkKind.Volume, 2, fileState: WorkFileState.Direct);
            var chapters = GivenChapters(volume, WorkFileState.Direct, WorkFileState.Direct);
            var otherVolume = GivenWork(WorkKind.Volume, 1, inEdition: false, fileState: WorkFileState.Direct);
            GivenFile(10, volume);
            GivenFile(100, otherVolume, chapters[0], chapters[1]);

            var stats = Subject.VolumeStatistics(_series.Id).Single(s => s.WorkId == volume.Id);

            stats.SizeOnDisk.Should().Be(10);
        }

        [Test]
        public void should_not_show_size_of_monitored_edition_file_held_through_chapters_for_indirect_volume()
        {
            var volume = GivenWork(WorkKind.Volume, 2, fileState: WorkFileState.Indirect);
            var chapters = GivenChapters(volume, WorkFileState.Direct, WorkFileState.Direct);
            var otherVolume = GivenWork(WorkKind.Volume, 1, inEdition: false, fileState: WorkFileState.Direct);
            var monitored = Db.Insert(new WorkCollection { SeriesId = _series.Id, Kind = WorkKind.Volume, Monitored = true, ForeignCollectionId = Guid.NewGuid() });
            Db.Insert(new WorkCollectionMember { CollectionId = monitored.Id, WorkId = otherVolume.Id });
            GivenFile(100, otherVolume, chapters[0], chapters[1]);

            var stats = Subject.VolumeStatistics(_series.Id).Single(s => s.WorkId == volume.Id);

            stats.SizeOnDisk.Should().Be(0);
        }
    }
}
