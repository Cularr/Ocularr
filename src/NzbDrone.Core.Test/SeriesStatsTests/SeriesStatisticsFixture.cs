using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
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
    public class SeriesStatisticsFixture : DbTest<SeriesStatisticsRepository, Series>
    {
        private Series _series;
        private Work _chapter;
        private WorkFile _workFile;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                        .With(s => s.PagesPerChapter = 30)
                                        .BuildNew();

            _series.Id = Db.Insert(_series).Id;

            _chapter = Builder<Work>.CreateNew()
                                    .With(e => e.Kind = WorkKind.Chapter)
                                    .With(e => e.FileState = WorkFileState.Missing)
                                    .With(e => e.Monitored = false)
                                    .With(e => e.SeriesId = _series.Id)
                                    .With(e => e.ReleaseDateUtc = DateTime.Today.AddDays(5))
                                    .BuildNew();

            _workFile = Builder<WorkFile>.CreateNew()
                                         .With(e => e.SeriesId = _series.Id)
                                         .With(e => e.Quality = new QualityModel(Quality.ScanMQ))
                                         .With(e => e.Languages = new List<Language> { Language.English })
                                         .BuildNew();
        }

        private void GivenChapterWithFile()
        {
            _chapter.FileState = WorkFileState.Direct;
        }

        private void GivenOldChapter()
        {
            _chapter.ReleaseDateUtc = DateTime.Now.AddSeconds(-10);
        }

        private void GivenMonitoredChapter()
        {
            _chapter.Monitored = true;
        }

        private void GivenChapter()
        {
            Db.Insert(_chapter);
        }

        private void GivenWorkFile()
        {
            Db.Insert(_workFile);
        }

        [Test]
        public void should_get_stats_for_series()
        {
            GivenMonitoredChapter();
            GivenChapter();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextReleasing.Should().BeCloseTo(_chapter.ReleaseDateUtc.Value, TimeSpan.FromMilliseconds(1000));
            stats.First().PreviousReleasing.Should().NotHaveValue();
        }

        [Test]
        public void should_not_count_partial_chapters_as_chapters()
        {
            GivenOldChapter();
            GivenChapter();

            var partial = Builder<Work>.CreateNew()
                                       .With(e => e.Kind = WorkKind.PartialChapter)
                                       .With(e => e.ForeignWorkId = Guid.NewGuid())
                                       .With(e => e.SeriesId = _series.Id)
                                       .With(e => e.InEdition = _chapter.InEdition)
                                       .With(e => e.ReleaseDateUtc = _chapter.ReleaseDateUtc)
                                       .BuildNew();

            Db.Insert(partial);

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().TotalChapterCount.Should().Be(1);
        }

        [Test]
        public void should_not_have_next_release_for_chapter_with_file()
        {
            GivenChapterWithFile();
            GivenChapter();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextReleasing.Should().NotHaveValue();
        }

        [Test]
        public void should_have_previous_release_for_old_chapter_without_file_monitored()
        {
            GivenMonitoredChapter();
            GivenOldChapter();
            GivenChapter();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextReleasing.Should().NotHaveValue();
            stats.First().PreviousReleasing.Should().BeCloseTo(_chapter.ReleaseDateUtc.Value, TimeSpan.FromMilliseconds(1000));
        }

        [Test]
        public void should_not_have_previous_release_for_old_chapter_without_file_unmonitored()
        {
            GivenOldChapter();
            GivenChapter();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextReleasing.Should().NotHaveValue();
            stats.First().PreviousReleasing.Should().NotHaveValue();
        }

        [Test]
        public void should_not_include_unmonitored_chapter_in_chapter_count()
        {
            GivenChapter();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().ChapterCount.Should().Be(0);
        }

        [Test]
        public void should_count_undated_monitored_chapter_as_released()
        {
            GivenMonitoredChapter();
            _chapter.ReleaseDateUtc = null;
            GivenChapter();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().ChapterCount.Should().Be(1);
            stats.First().AvailableChapterCount.Should().Be(1);
        }

        [Test]
        public void should_include_unmonitored_chapter_with_file_in_chapter_count()
        {
            GivenChapterWithFile();
            GivenChapter();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().ChapterCount.Should().Be(1);
        }

        [Test]
        public void should_use_edition_volumes_when_chapters_are_outside_edition()
        {
            GivenChapterWithFile();
            _chapter.InEdition = false;
            GivenChapter();

            var volume = Builder<Work>.CreateNew()
                                      .With(e => e.Kind = WorkKind.Volume)
                                      .With(e => e.FileState = WorkFileState.Missing)
                                      .With(e => e.Monitored = false)
                                      .With(e => e.InEdition = true)
                                      .With(e => e.ForeignWorkId = Guid.NewGuid())
                                      .With(e => e.SeriesId = _series.Id)
                                      .BuildNew();
            Db.Insert(volume);

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().ChapterCount.Should().Be(0);
        }

        [Test]
        public void should_count_magazine_works_of_magazine_edition()
        {
            var magazine = Builder<Work>.CreateNew()
                                        .With(e => e.Kind = WorkKind.Magazine)
                                        .With(e => e.FileState = WorkFileState.Direct)
                                        .With(e => e.Monitored = true)
                                        .With(e => e.InEdition = true)
                                        .With(e => e.ForeignWorkId = Guid.NewGuid())
                                        .With(e => e.SeriesId = _series.Id)
                                        .With(e => e.ReleaseDateUtc = DateTime.Today.AddDays(-5))
                                        .BuildNew();
            Db.Insert(magazine);

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().ChapterCount.Should().Be(1);
            stats.First().WorkFileCount.Should().Be(1);
        }

        [Test]
        public void should_count_magazine_works_next_to_chapters()
        {
            GivenChapterWithFile();
            GivenChapter();

            var magazine = Builder<Work>.CreateNew()
                                        .With(e => e.Kind = WorkKind.Magazine)
                                        .With(e => e.FileState = WorkFileState.Missing)
                                        .With(e => e.Monitored = true)
                                        .With(e => e.InEdition = true)
                                        .With(e => e.ForeignWorkId = Guid.NewGuid())
                                        .With(e => e.SeriesId = _series.Id)
                                        .With(e => e.ReleaseDateUtc = DateTime.Today.AddDays(-5))
                                        .BuildNew();
            Db.Insert(magazine);

            var stats = Subject.SeriesStatistics();

            stats.Sum(s => s.ChapterCount).Should().Be(2);
            stats.Sum(s => s.WorkFileCount).Should().Be(1);
        }

        [Test]
        public void should_have_size_on_disk_of_zero_when_no_chapter_file()
        {
            GivenChapter();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(0);
        }

        [Test]
        public void should_have_size_on_disk_when_chapter_file_exists()
        {
            GivenChapterWithFile();
            GivenChapter();
            GivenWorkFile();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(_workFile.Size);
        }

        [Test]
        public void should_not_duplicate_size_for_multi_chapter_files()
        {
            GivenChapterWithFile();
            GivenChapter();
            GivenWorkFile();

            var chapter2 = _chapter.JsonClone();

            chapter2.Id = 0;
            chapter2.ForeignWorkId = Guid.NewGuid();
            chapter2.Number += 1;

            Db.Insert(chapter2);

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(_workFile.Size);
        }

        [Test]
        public void should_count_file_covering_several_chapters_once()
        {
            GivenChapterWithFile();
            GivenChapter();
            GivenWorkFile();

            foreach (var number in new[] { 2, 3 })
            {
                var chapter = _chapter.JsonClone();
                chapter.Id = 0;
                chapter.ForeignWorkId = Guid.NewGuid();
                chapter.Number = number;
                Db.Insert(chapter);
            }

            var stats = Subject.SeriesStatistics(_series.Id);

            stats.Sum(s => s.WorkFileCount).Should().Be(3);
            stats.Sum(s => s.FileCount).Should().Be(1);
        }

        [Test]
        public void should_keep_files_outside_edition_volumes()
        {
            _chapter.VolumeNumber = 1;
            GivenChapter();

            _workFile.VolumeNumber = 5;
            _workFile.ReleaseGroup = "Outside";
            GivenWorkFile();

            var stats = Subject.SeriesStatistics(_series.Id);

            stats.Sum(s => s.SizeOnDisk).Should().Be(_workFile.Size);
            stats.Sum(s => s.FileCount).Should().Be(1);
            stats.SelectMany(s => s.ReleaseGroups).Should().Contain("Outside");
            stats.Sum(s => s.TotalChapterCount).Should().Be(1);
        }

        [Test]
        public void should_count_chapters_without_volume_as_volume_zero()
        {
            _chapter.VolumeNumber = 0;
            GivenChapter();

            var unbound = Builder<Work>.CreateNew()
                                       .With(e => e.Kind = WorkKind.Chapter)
                                       .With(e => e.SeriesId = _series.Id)
                                       .With(e => e.VolumeNumber = null)
                                       .With(e => e.ForeignWorkId = Guid.NewGuid())
                                       .BuildNew();
            Db.Insert(unbound);

            _workFile.VolumeNumber = 0;
            GivenWorkFile();

            var unboundFile = Builder<WorkFile>.CreateNew()
                                               .With(e => e.SeriesId = _series.Id)
                                               .With(e => e.VolumeNumber = null)
                                               .With(e => e.RelativePath = "Unbound.cbz")
                                               .With(e => e.Quality = new QualityModel(Quality.ScanMQ))
                                               .With(e => e.Languages = new List<Language> { Language.English })
                                               .BuildNew();
            Db.Insert(unboundFile);

            var stats = Subject.SeriesStatistics(_series.Id);

            stats.Should().ContainSingle();
            stats.Single().VolumeNumber.Should().Be(0);
            stats.Single().TotalChapterCount.Should().Be(2);
            stats.Single().SizeOnDisk.Should().Be(_workFile.Size + unboundFile.Size);
        }

        [Test]
        public void should_join_files_of_chapters_without_volume()
        {
            _chapter.VolumeNumber = null;
            GivenChapter();

            _workFile.VolumeNumber = 0;
            GivenWorkFile();

            Subject.SeriesStatistics(_series.Id).Single().SizeOnDisk.Should().Be(_workFile.Size);
        }
    }
}
