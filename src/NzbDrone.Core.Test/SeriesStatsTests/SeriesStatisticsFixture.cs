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

namespace NzbDrone.Core.Test.SeriesStatsTests
{
    [TestFixture]
    public class SeriesStatisticsFixture : DbTest<SeriesStatisticsRepository, Series>
    {
        private Series _series;
        private Chapter _chapter;
        private ChapterFile _chapterFile;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                        .With(s => s.PageCount = 30)
                                        .BuildNew();

            _series.Id = Db.Insert(_series).Id;

            _chapter = Builder<Chapter>.CreateNew()
                                          .With(e => e.ChapterFileId = 0)
                                          .With(e => e.Monitored = false)
                                          .With(e => e.SeriesId = _series.Id)
                                          .With(e => e.ReleaseDateUtc = DateTime.Today.AddDays(5))
                                          .BuildNew();

            _chapterFile = Builder<ChapterFile>.CreateNew()
                                           .With(e => e.SeriesId = _series.Id)
                                           .With(e => e.Quality = new QualityModel(Quality.HDTV720p))
                                           .With(e => e.Languages = new List<Language> { Language.English })
                                           .BuildNew();
        }

        private void GivenChapterWithFile()
        {
            _chapter.ChapterFileId = 1;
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

        private void GivenChapterFile()
        {
            Db.Insert(_chapterFile);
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
        public void should_not_have_next_releasing_for_chapter_with_file()
        {
            GivenChapterWithFile();
            GivenChapter();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().NextReleasing.Should().NotHaveValue();
        }

        [Test]
        public void should_have_previous_releasing_for_old_chapter_without_file_monitored()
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
        public void should_not_have_previous_releasing_for_old_chapter_without_file_unmonitored()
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
        public void should_include_unmonitored_chapter_with_file_in_chapter_count()
        {
            GivenChapterWithFile();
            GivenChapter();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().ChapterCount.Should().Be(1);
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
            GivenChapterFile();

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(_chapterFile.Size);
        }

        [Test]
        public void should_not_duplicate_size_for_multi_chapter_files()
        {
            GivenChapterWithFile();
            GivenChapter();
            GivenChapterFile();

            var chapter2 = _chapter.JsonClone();

            chapter2.Id = 0;
            chapter2.ChapterNumber += 1;

            Db.Insert(chapter2);

            var stats = Subject.SeriesStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(_chapterFile.Size);
        }
    }
}
