using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class RefreshChapterServiceFixture : CoreTest<RefreshChapterService>
    {
        private List<Chapter> _insertedChapters;
        private List<Chapter> _updatedChapters;
        private List<Chapter> _deletedChapters;
        private Tuple<Series, List<Chapter>> _onePiece;

        [OneTimeSetUp]
        public void TestFixture()
        {
            UseRealHttp();

            _onePiece = Mocker.Resolve<GutterProxy>().GetSeriesInfo(377); // One Piece

            // Remove specials.
            _onePiece.Item2.RemoveAll(v => v.VolumeNumber == 0);
        }

        private List<Chapter> GetChapters()
        {
            return _onePiece.Item2.JsonClone();
        }

        private Series GetSeries()
        {
            var series = _onePiece.Item1.JsonClone();

            return series;
        }

        private Series GetSequentialSeries()
        {
            var series = Builder<Series>.CreateNew().Build();
            series.Ordering = Order.Sequential;

            return series;
        }

        [SetUp]
        public void Setup()
        {
            _insertedChapters = new List<Chapter>();
            _updatedChapters = new List<Chapter>();
            _deletedChapters = new List<Chapter>();

            Mocker.GetMock<IChapterService>().Setup(c => c.InsertMany(It.IsAny<List<Chapter>>()))
                .Callback<List<Chapter>>(e => _insertedChapters = e);

            Mocker.GetMock<IChapterService>().Setup(c => c.UpdateMany(It.IsAny<List<Chapter>>()))
                .Callback<List<Chapter>>(e => _updatedChapters = e);

            Mocker.GetMock<IChapterService>().Setup(c => c.DeleteMany(It.IsAny<List<Chapter>>()))
                .Callback<List<Chapter>>(e => _deletedChapters = e);
        }

        [Test]
        public void should_create_all_when_no_existing_chapters()
        {
            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(new List<Chapter>());

            Subject.RefreshChapterInfo(GetSeries(), GetChapters());

            _insertedChapters.Should().HaveSameCount(GetChapters());
            _updatedChapters.Should().BeEmpty();
            _deletedChapters.Should().BeEmpty();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_update_all_when_all_existing_chapters()
        {
            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(GetChapters());

            Subject.RefreshChapterInfo(GetSeries(), GetChapters());

            _insertedChapters.Should().BeEmpty();
            _updatedChapters.Should().HaveSameCount(GetChapters());
            _deletedChapters.Should().BeEmpty();
        }

        [Test]
        public void should_preserve_existing_chapters_when_metadata_response_is_empty()
        {
            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(GetChapters());

            Subject.RefreshChapterInfo(GetSeries(), new List<Chapter>());

            _insertedChapters.Should().BeEmpty();
            _updatedChapters.Should().BeEmpty();
            _deletedChapters.Should().BeEmpty();
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        public void should_preserve_chapter_identity_and_file_when_provider_renumbers_chapter(int volumeOffset, int chapterOffset)
        {
            var series = GetSeries();
            var existing = GetChapters().First();
            var volumeNumber = existing.VolumeNumber + volumeOffset;
            var chapterNumber = existing.ChapterNumber + chapterOffset;
            existing.ChapterFileId = 42;
            existing.Monitored = false;
            existing.LastSearchTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var remote = existing.JsonClone();
            remote.Id = 0;
            remote.ChapterFileId = 0;
            remote.Monitored = true;
            remote.LastSearchTime = null;
            remote.VolumeNumber = volumeNumber;
            remote.ChapterNumber = chapterNumber;
            remote.Title = "Updated title";
            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(series.Id))
                .Returns(new List<Chapter> { existing });

            Subject.RefreshChapterInfo(series, new[] { remote });

            _deletedChapters.Should().BeEmpty();
            _insertedChapters.Should().BeEmpty();
            _updatedChapters.Should().ContainSingle();
            var updated = _updatedChapters.Single();
            updated.Id.Should().Be(existing.Id);
            updated.BakaId.Should().Be(remote.BakaId);
            updated.ChapterFileId.Should().Be(42);
            updated.Monitored.Should().BeFalse();
            updated.LastSearchTime.Should().Be(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            updated.VolumeNumber.Should().Be(volumeNumber);
            updated.ChapterNumber.Should().Be(chapterNumber);
            updated.Title.Should().Be("Updated title");
        }

        [Test]
        public void should_preserve_missing_chapters_when_metadata_response_does_not_confirm_removals()
        {
            var series = GetSeries();
            var existing = GetChapters();
            existing.Last().ChapterFileId = 42;
            var remote = existing.Take(1).ToList().JsonClone();
            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(series.Id)).Returns(existing);

            Subject.RefreshChapterInfo(series, remote);

            _deletedChapters.Should().BeEmpty();
            _insertedChapters.Should().BeEmpty();
            _updatedChapters.Should().ContainSingle();
        }

        [Test]
        public void should_delete_duplicated_chapters_based_on_volume_chapter_number()
        {
            var duplicateChapters = GetChapters().Skip(5).Take(2).ToList();

            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(GetChapters().Union(duplicateChapters).ToList());

            Subject.RefreshChapterInfo(GetSeries(), GetChapters());

            _insertedChapters.Should().BeEmpty();
            _updatedChapters.Should().HaveSameCount(GetChapters());
            _deletedChapters.Should().HaveSameCount(duplicateChapters);
        }

        [Test]
        public void should_not_change_monitored_status_for_existing_chapters()
        {
            var series = GetSeries();
            series.Volumes = new List<Volume>();
            series.Volumes.Add(new Volume { VolumeNumber = 1, Monitored = false });

            var chapters = GetChapters();

            chapters.ForEach(e => e.Monitored = true);

            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(chapters);

            Subject.RefreshChapterInfo(series, GetChapters());

            _updatedChapters.Should().HaveSameCount(GetChapters());
            _updatedChapters.Should().OnlyContain(e => e.Monitored == true);
        }

        [Test]
        public void should_not_set_monitored_status_for_old_chapters_to_false_if_chapters_existed()
        {
            var series = GetSeries();
            series.Volumes = new List<Volume>();
            series.Volumes.Add(new Volume { VolumeNumber = 1, Monitored = true });

            var chapters = GetChapters().OrderBy(v => v.VolumeNumber).ThenBy(v => v.ChapterNumber).Take(5).ToList();

            chapters[1].ReleaseDateUtc = DateTime.UtcNow.AddDays(-15);
            chapters[2].ReleaseDateUtc = DateTime.UtcNow.AddDays(-10);
            chapters[3].ReleaseDateUtc = DateTime.UtcNow.AddDays(1);

            var existingChapters = chapters.Skip(4).ToList();

            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(existingChapters);

            Subject.RefreshChapterInfo(series, chapters);

            _insertedChapters = _insertedChapters.OrderBy(v => v.ChapterNumber).ToList();

            _insertedChapters.Should().HaveCount(4);
            _insertedChapters[0].Monitored.Should().Be(true);
            _insertedChapters[1].Monitored.Should().Be(true);
            _insertedChapters[2].Monitored.Should().Be(true);
            _insertedChapters[3].Monitored.Should().Be(true);

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_remove_duplicate_remote_chapters_before_processing()
        {
            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(new List<Chapter>());

            var chapters = Builder<Chapter>.CreateListOfSize(5)
                                           .TheFirst(2)
                                           .With(e => e.VolumeNumber = 1)
                                           .With(e => e.ChapterNumber = 1)
                                           .Build()
                                           .ToList();

            Subject.RefreshChapterInfo(GetSeries(), chapters);

            _insertedChapters.Should().HaveCount(chapters.Count - 1);
            _updatedChapters.Should().BeEmpty();
            _deletedChapters.Should().BeEmpty();
        }

        [Test]
        public void should_set_absolute_chapter_number_for_sequential()
        {
            var chapters = Builder<Chapter>.CreateListOfSize(3).Build().ToList();

            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(new List<Chapter>());

            Subject.RefreshChapterInfo(GetSequentialSeries(), chapters);

            _insertedChapters.All(e => e.AbsoluteChapterNumber.HasValue).Should().BeTrue();
            _updatedChapters.Should().BeEmpty();
            _deletedChapters.Should().BeEmpty();
        }

        [Test]
        public void should_set_absolute_chapter_number_even_if_not_previously_set_for_sequential()
        {
            var chapters = Builder<Chapter>.CreateListOfSize(3).Build().ToList();

            var existingChapters = chapters.JsonClone();
            existingChapters.ForEach(e => e.AbsoluteChapterNumber = null);

            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(existingChapters);

            Subject.RefreshChapterInfo(GetSequentialSeries(), chapters);

            _insertedChapters.Should().BeEmpty();
            _updatedChapters.All(e => e.AbsoluteChapterNumber.HasValue).Should().BeTrue();
            _deletedChapters.Should().BeEmpty();
        }

        [Test]
        public void should_ignore_chapters_with_no_absolute_chapter_in_distinct_by_absolute()
        {
            var chapters = Builder<Chapter>.CreateListOfSize(10)
                                           .Build()
                                           .ToList();

            chapters[0].AbsoluteChapterNumber = null;
            chapters[1].AbsoluteChapterNumber = null;
            chapters[2].AbsoluteChapterNumber = null;
            chapters[3].AbsoluteChapterNumber = null;
            chapters[4].AbsoluteChapterNumber = null;

            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(new List<Chapter>());

            Subject.RefreshChapterInfo(GetSequentialSeries(), chapters);

            _insertedChapters.Should().HaveCount(chapters.Count);
        }

        [Test]
        public void should_override_empty_releasedate_for_direct_to_dvd()
        {
            var series = GetSeries();
            series.Status = SeriesStatusType.Completed;

            var chapters = Builder<Chapter>.CreateListOfSize(10)
                                           .All()
                                           .With(v => v.ReleaseDateUtc = null)
                                           .BuildListOfNew();

            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(new List<Chapter>());

            List<Chapter> updateChapters = null;
            Mocker.GetMock<IChapterService>().Setup(c => c.InsertMany(It.IsAny<List<Chapter>>()))
                .Callback<List<Chapter>>(c => updateChapters = c);

            Subject.RefreshChapterInfo(series, chapters);

            updateChapters.Should().NotBeNull();
            updateChapters.Should().NotBeEmpty();
            updateChapters.All(v => v.ReleaseDateUtc.HasValue).Should().BeTrue();
        }

        [Test]
        public void should_use_tba_for_chapter_title_when_null()
        {
            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(new List<Chapter>());

            var chapters = Builder<Chapter>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.Title = null)
                                           .Build()
                                           .ToList();

            Subject.RefreshChapterInfo(GetSeries(), chapters);

            _insertedChapters.First().Title.Should().Be("TBA");
        }

        [Test]
        public void should_update_release_date_when_multiple_chapters_air_on_the_same_day()
        {
            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(new List<Chapter>());

            var now = DateTime.UtcNow;
            var series = GetSeries();

            var chapters = Builder<Chapter>.CreateListOfSize(2)
                                           .All()
                                           .With(e => e.VolumeNumber = 1)
                                           .With(e => e.ReleaseDate = now.ToShortDateString())
                                           .With(e => e.ReleaseDateUtc = now)
                                           .Build()
                                           .ToList();

            Subject.RefreshChapterInfo(series, chapters);

            _insertedChapters.First().ReleaseDateUtc.Value.ToString("s").Should().Be(chapters.First().ReleaseDateUtc.Value.ToString("s"));
            _insertedChapters.Last().ReleaseDateUtc.Value.ToString("s").Should().Be(chapters.First().ReleaseDateUtc.Value.AddMinutes(series.PagesPerChapter).ToString("s"));
        }

        [Test]
        public void should_not_update_release_date_when_more_than_three_chapters_air_on_the_same_day()
        {
            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(new List<Chapter>());

            var now = DateTime.UtcNow;
            var series = GetSeries();

            var chapters = Builder<Chapter>.CreateListOfSize(4)
                                           .All()
                                           .With(e => e.VolumeNumber = 1)
                                           .With(e => e.ReleaseDate = now.ToShortDateString())
                                           .With(e => e.ReleaseDateUtc = now)
                                           .Build()
                                           .ToList();

            Subject.RefreshChapterInfo(series, chapters);

            _insertedChapters.Should().OnlyContain(e => e.ReleaseDateUtc.Value.ToString("s") == chapters.First().ReleaseDateUtc.Value.ToString("s"));
        }

        [Test]
        public void should_match_sequential_chapters_by_volume_and_chapter_numbers()
        {
            var chapters = Builder<Chapter>.CreateListOfSize(2)
                .Build()
                .ToList();

            chapters[0].AbsoluteChapterNumber = null;
            chapters[0].VolumeNumber.Should().NotBe(chapters[1].VolumeNumber);
            chapters[0].ChapterNumber.Should().NotBe(chapters[1].ChapterNumber);

            var existingChapter = new Chapter
            {
                VolumeNumber = chapters[0].VolumeNumber,
                ChapterNumber = chapters[0].ChapterNumber,
                AbsoluteChapterNumber = chapters[1].AbsoluteChapterNumber
            };

            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(new List<Chapter> { existingChapter });

            Subject.RefreshChapterInfo(GetSequentialSeries(), chapters);

            _updatedChapters.First().VolumeNumber.Should().Be(chapters[0].VolumeNumber);
            _updatedChapters.First().ChapterNumber.Should().Be(chapters[0].ChapterNumber);
            _updatedChapters.First().AbsoluteChapterNumber.Should().Be(chapters[0].AbsoluteChapterNumber);

            _insertedChapters.First().VolumeNumber.Should().Be(chapters[1].VolumeNumber);
            _insertedChapters.First().ChapterNumber.Should().Be(chapters[1].ChapterNumber);
            _insertedChapters.First().AbsoluteChapterNumber.Should().Be(chapters[1].AbsoluteChapterNumber);
        }

        [Test]
        public void should_mark_updated_chapters_that_have_newly_added_absolute_chapter_number()
        {
            var chapters = Builder<Chapter>.CreateListOfSize(3)
                .Build()
                .ToList();

            var existingChapters = new List<Chapter>
            {
                chapters[0],
                chapters[1]
            };

            existingChapters[0].AbsoluteChapterNumber = null;

            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(existingChapters);

            Subject.RefreshChapterInfo(GetSequentialSeries(), chapters);

            _updatedChapters.First().VolumeNumber.Should().Be(chapters[1].VolumeNumber);
            _updatedChapters.First().ChapterNumber.Should().Be(chapters[1].ChapterNumber);
            _updatedChapters.First().AbsoluteChapterNumber.Should().NotBeNull();
            _updatedChapters.First().AbsoluteChapterNumberAdded.Should().BeTrue();

            _insertedChapters.Any(e => e.AbsoluteChapterNumberAdded).Should().BeFalse();
        }

        [Test]
        public void should_monitor_new_chapter_if_volume_is_monitored()
        {
            var series = GetSeries();
            series.Volumes = new List<Volume>();
            series.Volumes.Add(new Volume { VolumeNumber = 1, Monitored = true });

            var chapters = Builder<Chapter>.CreateListOfSize(2)
                .All()
                .With(e => e.VolumeNumber = 1)
                .Build()
                .ToList();

            var existingChapter = new Chapter
            {
                VolumeNumber = chapters[0].VolumeNumber,
                ChapterNumber = chapters[0].ChapterNumber,
                Monitored = true
            };

            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(new List<Chapter> { existingChapter });

            Subject.RefreshChapterInfo(series, chapters);

            _updatedChapters.Should().HaveCount(1);
            _insertedChapters.Should().HaveCount(1);
            _insertedChapters.Should().OnlyContain(e => e.Monitored == true);
        }

        [Test]
        public void should_not_monitor_new_chapter_if_volume_is_not_monitored()
        {
            var series = GetSeries();
            series.Volumes = new List<Volume>();
            series.Volumes.Add(new Volume { VolumeNumber = 1, Monitored = false });

            var chapters = Builder<Chapter>.CreateListOfSize(2)
                .All()
                .With(e => e.VolumeNumber = 1)
                .Build()
                .ToList();

            var existingChapter = new Chapter
            {
                VolumeNumber = chapters[0].VolumeNumber,
                ChapterNumber = chapters[0].ChapterNumber,
                Monitored = true
            };

            Mocker.GetMock<IChapterService>().Setup(c => c.GetChapterBySeries(It.IsAny<int>()))
                .Returns(new List<Chapter> { existingChapter });

            Subject.RefreshChapterInfo(series, chapters);

            _updatedChapters.Should().HaveCount(1);
            _insertedChapters.Should().HaveCount(1);
            _insertedChapters.Should().OnlyContain(e => e.Monitored == false);
        }
    }
}
