using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.DataAugmentation.Xem;
using NzbDrone.Core.DataAugmentation.Xem.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DataAugmentation.SceneNumbering
{
    [TestFixture]
    public class XemServiceFixture : CoreTest<XemService>
    {
        private Series _series;
        private List<int> _theXemSeriesIds;
        private List<XemSceneTvdbMapping> _theXemTvdbMappings;
        private List<Chapter> _chapters;

        [SetUp]
        public void SetUp()
        {
            _series = Builder<Series>.CreateNew()
                .With(v => v.TvdbId = 10)
                .With(v => v.UseSceneNumbering = false)
                .BuildNew();

            _theXemSeriesIds = new List<int> { 120 };
            Mocker.GetMock<IXemProxy>()
                  .Setup(v => v.GetXemSeriesIds())
                  .Returns(_theXemSeriesIds);

            _theXemTvdbMappings = new List<XemSceneTvdbMapping>();
            Mocker.GetMock<IXemProxy>()
                  .Setup(v => v.GetSceneTvdbMappings(10))
                  .Returns(_theXemTvdbMappings);

            _chapters = new List<Chapter>();
            _chapters.Add(new Chapter { VolumeNumber = 1, ChapterNumber = 1 });
            _chapters.Add(new Chapter { VolumeNumber = 1, ChapterNumber = 2 });
            _chapters.Add(new Chapter { VolumeNumber = 2, ChapterNumber = 1 });
            _chapters.Add(new Chapter { VolumeNumber = 2, ChapterNumber = 2 });
            _chapters.Add(new Chapter { VolumeNumber = 2, ChapterNumber = 3 });
            _chapters.Add(new Chapter { VolumeNumber = 2, ChapterNumber = 4 });
            _chapters.Add(new Chapter { VolumeNumber = 2, ChapterNumber = 5 });
            _chapters.Add(new Chapter { VolumeNumber = 3, ChapterNumber = 1 });
            _chapters.Add(new Chapter { VolumeNumber = 3, ChapterNumber = 2 });

            Mocker.GetMock<IChapterService>()
                  .Setup(v => v.GetChapterBySeries(It.IsAny<int>()))
                  .Returns(_chapters);
        }

        private void GivenTvdbMappings()
        {
            _theXemSeriesIds.Add(10);

            AddTvdbMapping(1, 1, 1, 1, 1, 1); // 1x01 -> 1x01
            AddTvdbMapping(2, 1, 2, 2, 1, 2); // 1x02 -> 1x02
            AddTvdbMapping(3, 2, 1, 3, 2, 1); // 2x01 -> 2x01
            AddTvdbMapping(4, 2, 2, 4, 2, 2); // 2x02 -> 2x02
            AddTvdbMapping(5, 2, 3, 5, 2, 3); // 2x03 -> 2x03
            AddTvdbMapping(6, 3, 1, 6, 2, 4); // 3x01 -> 2x04
            AddTvdbMapping(7, 3, 2, 7, 2, 5); // 3x02 -> 2x05
        }

        private void GivenExistingMapping()
        {
            _series.UseSceneNumbering = true;

            _chapters[0].SceneVolumeNumber = 1;
            _chapters[0].SceneChapterNumber = 1;
            _chapters[1].SceneVolumeNumber = 1;
            _chapters[1].SceneChapterNumber = 2;
            _chapters[2].SceneVolumeNumber = 2;
            _chapters[2].SceneChapterNumber = 1;
            _chapters[3].SceneVolumeNumber = 2;
            _chapters[3].SceneChapterNumber = 2;
            _chapters[4].SceneVolumeNumber = 2;
            _chapters[4].SceneChapterNumber = 3;
            _chapters[5].SceneVolumeNumber = 3;
            _chapters[5].SceneChapterNumber = 1;
            _chapters[6].SceneVolumeNumber = 3;
            _chapters[6].SceneChapterNumber = 1;
        }

        private void AddTvdbMapping(int sceneAbsolute, int sceneVolume, int sceneChapter, int tvdbAbsolute, int tvdbVolume, int tvdbChapter)
        {
            _theXemTvdbMappings.Add(new XemSceneTvdbMapping
            {
                Scene = new XemValues { Absolute = sceneAbsolute, Volume = sceneVolume, Chapter = sceneChapter },
                Tvdb  = new XemValues { Absolute = tvdbAbsolute, Volume = tvdbVolume, Chapter = tvdbChapter },
            });
        }

        [Test]
        public void should_not_fetch_scenenumbering_if_not_listed()
        {
            Subject.Handle(new SeriesUpdatedEvent(_series));

            Mocker.GetMock<IXemProxy>()
                  .Verify(v => v.GetSceneTvdbMappings(10), Times.Never());

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_fetch_scenenumbering()
        {
            GivenTvdbMappings();

            Subject.Handle(new SeriesUpdatedEvent(_series));

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.Is<Series>(s => s.UseSceneNumbering == true), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_clear_scenenumbering_if_removed_from_thexem()
        {
            GivenExistingMapping();

            Subject.Handle(new SeriesUpdatedEvent(_series));

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_not_clear_scenenumbering_if_no_results_at_all_from_thexem()
        {
            GivenExistingMapping();

            _theXemSeriesIds.Clear();

            Subject.Handle(new SeriesUpdatedEvent(_series));

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_clear_scenenumbering_if_thexem_throws()
        {
            GivenExistingMapping();

            Mocker.GetMock<IXemProxy>()
                  .Setup(v => v.GetXemSeriesIds())
                  .Throws(new InvalidOperationException());

            Subject.Handle(new SeriesUpdatedEvent(_series));

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_flag_unknown_future_chapters_if_existing_volume_is_mapped()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Tvdb.Volume == 2 && v.Tvdb.Chapter == 5);

            Subject.Handle(new SeriesUpdatedEvent(_series));

            var chapter = _chapters.First(v => v.VolumeNumber == 2 && v.ChapterNumber == 5);

            chapter.UnverifiedSceneNumbering.Should().BeTrue();
        }

        [Test]
        public void should_flag_unknown_future_volume_if_future_volume_is_shifted()
        {
            GivenTvdbMappings();

            Subject.Handle(new SeriesUpdatedEvent(_series));

            var chapter = _chapters.First(v => v.VolumeNumber == 3 && v.ChapterNumber == 1);

            chapter.UnverifiedSceneNumbering.Should().BeTrue();
        }

        [Test]
        public void should_not_flag_unknown_future_volume_if_future_volume_is_not_shifted()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Scene.Volume == 3);

            Subject.Handle(new SeriesUpdatedEvent(_series));

            var chapter = _chapters.First(v => v.VolumeNumber == 3 && v.ChapterNumber == 1);

            chapter.UnverifiedSceneNumbering.Should().BeFalse();
        }

        [Test]
        public void should_not_flag_past_chapters_if_not_causing_overlaps()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Scene.Volume == 2);

            Subject.Handle(new SeriesUpdatedEvent(_series));

            var chapter = _chapters.First(v => v.VolumeNumber == 2 && v.ChapterNumber == 1);

            chapter.UnverifiedSceneNumbering.Should().BeFalse();
        }

        [Test]
        public void should_flag_past_chapters_if_causing_overlap()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Scene.Volume == 2 && v.Tvdb.Chapter <= 1);
            _theXemTvdbMappings.First(v => v.Scene.Volume == 2 && v.Scene.Chapter == 2).Scene.Chapter = 1;

            Subject.Handle(new SeriesUpdatedEvent(_series));

            var chapter = _chapters.First(v => v.VolumeNumber == 2 && v.ChapterNumber == 1);

            chapter.UnverifiedSceneNumbering.Should().BeTrue();
        }

        [Test]
        public void should_not_extrapolate_volume_with_specials()
        {
            GivenTvdbMappings();
            var specialMapping = _theXemTvdbMappings.First(v => v.Tvdb.Volume == 2 && v.Tvdb.Chapter == 5);
            specialMapping.Tvdb.Volume = 0;
            specialMapping.Tvdb.Chapter = 1;

            Subject.Handle(new SeriesUpdatedEvent(_series));

            var chapter = _chapters.First(v => v.VolumeNumber == 2 && v.ChapterNumber == 5);

            chapter.UnverifiedSceneNumbering.Should().BeTrue();
            chapter.SceneVolumeNumber.Should().NotHaveValue();
            chapter.SceneChapterNumber.Should().NotHaveValue();
        }

        [Test]
        public void should_extrapolate_volume_with_future_chapters()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Tvdb.Volume == 2 && v.Tvdb.Chapter == 5);

            Subject.Handle(new SeriesUpdatedEvent(_series));

            var chapter = _chapters.First(v => v.VolumeNumber == 2 && v.ChapterNumber == 5);

            chapter.UnverifiedSceneNumbering.Should().BeTrue();
            chapter.SceneVolumeNumber.Should().Be(3);
            chapter.SceneChapterNumber.Should().Be(2);
        }

        [Test]
        public void should_extrapolate_volume_with_shifted_chapters()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Tvdb.Volume == 2 && v.Tvdb.Chapter == 5);
            var dualMapping = _theXemTvdbMappings.First(v => v.Tvdb.Volume == 2 && v.Tvdb.Chapter == 4);
            dualMapping.Scene.Volume = 2;
            dualMapping.Scene.Chapter = 3;

            Subject.Handle(new SeriesUpdatedEvent(_series));

            var chapter = _chapters.First(v => v.VolumeNumber == 2 && v.ChapterNumber == 5);

            chapter.UnverifiedSceneNumbering.Should().BeTrue();
            chapter.SceneVolumeNumber.Should().Be(2);
            chapter.SceneChapterNumber.Should().Be(4);
        }

        [Test]
        public void should_extrapolate_shifted_future_volumes()
        {
            GivenTvdbMappings();

            Subject.Handle(new SeriesUpdatedEvent(_series));

            var chapter = _chapters.First(v => v.VolumeNumber == 3 && v.ChapterNumber == 2);

            chapter.UnverifiedSceneNumbering.Should().BeTrue();
            chapter.SceneVolumeNumber.Should().Be(4);
            chapter.SceneChapterNumber.Should().Be(2);
        }

        [Test]
        public void should_not_extrapolate_matching_future_volumes()
        {
            GivenTvdbMappings();
            _theXemTvdbMappings.RemoveAll(v => v.Scene.Volume != 1);

            Subject.Handle(new SeriesUpdatedEvent(_series));

            var chapter = _chapters.First(v => v.VolumeNumber == 3 && v.ChapterNumber == 2);

            chapter.UnverifiedSceneNumbering.Should().BeFalse();
            chapter.SceneVolumeNumber.Should().NotHaveValue();
            chapter.SceneChapterNumber.Should().NotHaveValue();
        }

        [Test]
        public void should_skip_mapping_when_scene_information_is_all_zero()
        {
            GivenTvdbMappings();

            AddTvdbMapping(0, 0, 0, 8, 3, 1); // 3x01 -> 3x01
            AddTvdbMapping(0, 0, 0, 9, 3, 2); // 3x02 -> 3x02

            Subject.Handle(new SeriesUpdatedEvent(_series));

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.UpdateChapters(It.Is<List<Chapter>>(e => e.Any(c => c.SceneAbsoluteChapterNumber == 0 && c.SceneVolumeNumber == 0 && c.SceneChapterNumber == 0))), Times.Never());
        }
    }
}
