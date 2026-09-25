using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetChaptersFixture : TestBase<ParsingService>
    {
        private Series _series;
        private List<Chapter> _chapters;
        private ParsedChapterInfo _parsedChapterInfo;
        private SingleChapterSearchCriteria _singleChapterSearchCriteria;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                .With(s => s.Title = "30 Stone")
                .With(s => s.CleanTitle = "stone")
                .Build();

            _chapters = Builder<Chapter>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.ReleaseDate = DateTime.Today.ToString(Chapter.RELEASE_DATE_FORMAT))
                                        .Build()
                                        .ToList();

            _parsedChapterInfo = new ParsedChapterInfo
            {
                SeriesTitle = _series.Title,
                VolumeNumber = 1,
                ChapterNumbers = new[] { 1 },
                AbsoluteChapterNumbers = Array.Empty<int>(),
                Languages = new List<Language> { Language.English }
            };

            _singleChapterSearchCriteria = new SingleChapterSearchCriteria
            {
                Series = _series,
                ChapterNumber = _chapters.First().ChapterNumber,
                VolumeNumber = _chapters.First().VolumeNumber,
                Chapters = _chapters
            };

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindByTitle(It.IsAny<string>()))
                  .Returns(_series);
        }

        private void GivenDailySeries()
        {
            _series.SeriesType = SeriesTypes.Daily;
        }

        private void GivenDailyParseResult()
        {
            _parsedChapterInfo.ReleaseDate = DateTime.Today.ToString(Chapter.RELEASE_DATE_FORMAT);
        }

        private void GivenSceneNumberingSeries()
        {
            _series.UseSceneNumbering = true;
        }

        private void GivenAbsoluteNumberingSeries()
        {
            _parsedChapterInfo.AbsoluteChapterNumbers = new[] { 1 };
        }

        private void GivenFullVolume()
        {
            _parsedChapterInfo.FullVolume = true;
            _parsedChapterInfo.ChapterNumbers = Array.Empty<int>();
        }

        [Test]
        public void should_get_daily_chapter_chapter_when_search_criteria_is_null()
        {
            GivenDailySeries();
            GivenDailyParseResult();

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(It.IsAny<int>(), It.IsAny<string>(), null), Times.Once());
        }

        [Test]
        public void should_use_search_criteria_chapter_when_it_matches_daily()
        {
            GivenDailySeries();
            GivenDailyParseResult();

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _singleChapterSearchCriteria);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(It.IsAny<int>(), It.IsAny<string>(), null), Times.Never());
        }

        [Test]
        public void should_fallback_to_daily_chapter_lookup_when_search_criteria_chapter_doesnt_match()
        {
            GivenDailySeries();
            _parsedChapterInfo.ReleaseDate = DateTime.Today.AddDays(-5).ToString(Chapter.RELEASE_DATE_FORMAT);

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _singleChapterSearchCriteria);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(It.IsAny<int>(), It.IsAny<string>(), null), Times.Once());
        }

        [Test]
        public void should_get_daily_chapter_chapter_should_lookup_including_daily_part()
        {
            GivenDailySeries();
            GivenDailyParseResult();
            _parsedChapterInfo.DailyPart = 1;

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId);

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChapter(It.IsAny<int>(), It.IsAny<string>(), 1), Times.Once());
        }

        [Test]
        public void should_use_search_criteria_chapter_when_it_matches_absolute()
        {
            GivenAbsoluteNumberingSeries();

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.FindChaptersBySceneNumbering(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(new List<Chapter>());

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _singleChapterSearchCriteria);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(It.IsAny<int>(), It.IsAny<string>(), null), Times.Never());
        }

        [Test]
        public void should_use_scene_numbering_when_series_uses_scene_numbering()
        {
            GivenSceneNumberingSeries();

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChaptersBySceneNumbering(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_match_search_criteria_by_scene_numbering()
        {
            GivenSceneNumberingSeries();

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _singleChapterSearchCriteria);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChaptersBySceneNumbering(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_fallback_to_findChapter_when_search_criteria_match_fails_for_scene_numbering()
        {
            GivenSceneNumberingSeries();
            _chapters.First().SceneChapterNumber = 10;

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _singleChapterSearchCriteria);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChaptersBySceneNumbering(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_find_chapter()
        {
            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_match_chapter_with_search_criteria()
        {
            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _singleChapterSearchCriteria);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_fallback_to_findChapter_when_search_criteria_match_fails()
        {
            _chapters.First().ChapterNumber = 10;

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _singleChapterSearchCriteria);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_look_for_chapter_in_volume_zero_if_absolute_special()
        {
            GivenAbsoluteNumberingSeries();

            _parsedChapterInfo.Special = true;

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChaptersBySceneNumbering(It.IsAny<int>(), 0, It.IsAny<int>()), Times.Never());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChapter(It.IsAny<int>(), 0, It.IsAny<int>()), Times.Once());
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void should_use_scene_numbering_when_scene_volume_number_has_value(int volumeNumber)
        {
            GivenAbsoluteNumberingSeries();

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.GetSceneVolumeNumber(_parsedChapterInfo.SeriesTitle, It.IsAny<string>()))
                  .Returns(volumeNumber);

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()))
                  .Returns(new List<Chapter>());

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChapter(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Once());
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void should_find_chapter_by_volume_and_scene_absolute_chapter_number(int volumeNumber)
        {
            GivenAbsoluteNumberingSeries();

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.GetSceneVolumeNumber(_parsedChapterInfo.SeriesTitle, It.IsAny<string>()))
                  .Returns(volumeNumber);

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()))
                  .Returns(new List<Chapter> { _chapters.First() });

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChapter(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Never());
        }

        [TestCase(2)]
        [TestCase(20)]
        public void should_find_chapter_by_parsed_volume_and_absolute_chapter_number_when_volume_number_is_2_or_higher(int volumeNumber)
        {
            GivenAbsoluteNumberingSeries();
            _parsedChapterInfo.VolumeNumber = volumeNumber;
            _parsedChapterInfo.ChapterNumbers = Array.Empty<int>();

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()))
                  .Returns(new List<Chapter> { _chapters.First() });

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChapter(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Never());
        }

        [TestCase(2)]
        [TestCase(20)]
        public void should_find_chapter_by_parsed_volume_and_absolute_chapter_number_when_volume_number_is_2_or_higher_and_scene_volume_number_lookup_failed(int volumeNumber)
        {
            GivenAbsoluteNumberingSeries();
            _parsedChapterInfo.VolumeNumber = volumeNumber;
            _parsedChapterInfo.ChapterNumbers = Array.Empty<int>();

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()))
                  .Returns(new List<Chapter>());

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.FindChapter(It.IsAny<int>(), volumeNumber, It.IsAny<int>()))
                  .Returns(_chapters.First());

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChapter(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Once());
        }

        [TestCase(2)]
        [TestCase(20)]
        public void should_not_find_chapter_by_parsed_volume_and_absolute_chapter_number_when_volume_number_is_2_or_higher_and_a_chapter_number_was_parsed(int volumeNumber)
        {
            GivenAbsoluteNumberingSeries();
            _parsedChapterInfo.VolumeNumber = volumeNumber;
            _parsedChapterInfo.ChapterNumbers = new[] { 1 };

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.FindChaptersBySceneNumbering(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(new List<Chapter> { _chapters.First() });

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Never());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChapter(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Never());
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void should_return_chapters_when_scene_absolute_chapter_number_returns_multiple_results(int volumeNumber)
        {
            GivenAbsoluteNumberingSeries();

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.GetSceneVolumeNumber(_parsedChapterInfo.SeriesTitle, It.IsAny<string>()))
                  .Returns(volumeNumber);

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()))
                  .Returns(Builder<Chapter>.CreateListOfSize(5).Build().ToList());

            var result = Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            result.Should().HaveCount(5);

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChapter(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Never());
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void should_find_chapter_by_volume_and_absolute_chapter_number_when_scene_absolute_chapter_number_returns_no_results(int volumeNumber)
        {
            GivenAbsoluteNumberingSeries();

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.GetSceneVolumeNumber(_parsedChapterInfo.SeriesTitle, It.IsAny<string>()))
                  .Returns(volumeNumber);

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()))
                  .Returns(new List<Chapter>());

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChaptersBySceneNumbering(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Once());

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChapter(It.IsAny<int>(), volumeNumber, It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_use_tvdb_volume_number_when_available_and_a_scene_source()
        {
            const int tvdbVolumeNumber = 5;

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns<string, string, int>((s, r, sn) => new SceneMapping { SceneVolumeNumber = 1, VolumeNumber = tvdbVolumeNumber });

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(_series.Id, _parsedChapterInfo.VolumeNumber.Value, _parsedChapterInfo.ChapterNumbers.First()), Times.Never());

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(_series.Id, tvdbVolumeNumber, _parsedChapterInfo.ChapterNumbers.First()), Times.Once());
        }

        [Test]
        public void should_not_use_tvdb_volume_number_when_available_for_a_different_volume_and_a_scene_source()
        {
            const int tvdbVolumeNumber = 5;

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns<string, string, int>((s, r, sn) => new SceneMapping { SceneVolumeNumber = 101, VolumeNumber = tvdbVolumeNumber });

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(_series.Id, tvdbVolumeNumber, _parsedChapterInfo.ChapterNumbers.First()), Times.Never());

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(_series.Id, _parsedChapterInfo.VolumeNumber.Value, _parsedChapterInfo.ChapterNumbers.First()), Times.Once());
        }

        [Test]
        public void should_not_use_tvdb_volume_when_not_a_scene_source()
        {
            const int tvdbVolumeNumber = 5;

            Subject.GetChapters(_parsedChapterInfo, _series, false, null);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(_series.Id, tvdbVolumeNumber, _parsedChapterInfo.ChapterNumbers.First()), Times.Never());

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(_series.Id, _parsedChapterInfo.VolumeNumber.Value, _parsedChapterInfo.ChapterNumbers.First()), Times.Once());
        }

        [Test]
        public void should_not_use_tvdb_volume_when_tvdb_volume_number_is_less_than_zero()
        {
            const int tvdbVolumeNumber = -1;

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindSceneMapping(_parsedChapterInfo.SeriesTitle, It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new SceneMapping { VolumeNumber = tvdbVolumeNumber, SceneVolumeNumber = _parsedChapterInfo.VolumeNumber });

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(_series.Id, tvdbVolumeNumber, _parsedChapterInfo.ChapterNumbers.First()), Times.Never());

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.FindChapter(_series.Id, _parsedChapterInfo.VolumeNumber.Value, _parsedChapterInfo.ChapterNumbers.First()), Times.Once());
        }

        [Test]
        public void should_lookup_full_volume_by_volume_number_if_series_does_not_use_scene_numbering()
        {
            GivenFullVolume();

            Mocker.GetMock<IChapterService>()
                .Setup(s => s.GetChaptersByVolume(_series.Id, _parsedChapterInfo.VolumeNumber.Value))
                .Returns(_chapters);

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.GetChaptersByVolume(It.IsAny<int>(), It.IsAny<int>()), Times.Once);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.GetChaptersBySceneVolume(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public void should_lookup_full_volume_by_scene_volume_number_if_series_uses_scene_numbering()
        {
            GivenSceneNumberingSeries();
            GivenFullVolume();

            Mocker.GetMock<IChapterService>()
                .Setup(s => s.GetChaptersBySceneVolume(_series.Id, _parsedChapterInfo.VolumeNumber.Value))
                .Returns(_chapters);

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.GetChaptersByVolume(It.IsAny<int>(), It.IsAny<int>()), Times.Never);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.GetChaptersBySceneVolume(It.IsAny<int>(), It.IsAny<int>()), Times.Once);
        }

        [Test]
        public void should_fallback_to_lookup_full_volume_by_volume_number_if_series_uses_scene_numbering_and_no_epsiodes_are_found_by_scene_volume_number()
        {
            GivenSceneNumberingSeries();
            GivenFullVolume();

            Mocker.GetMock<IChapterService>()
                .Setup(s => s.GetChaptersBySceneVolume(_series.Id, _parsedChapterInfo.VolumeNumber.Value))
                .Returns(new List<Chapter>());

            Mocker.GetMock<IChapterService>()
                .Setup(s => s.GetChaptersByVolume(_series.Id, _parsedChapterInfo.VolumeNumber.Value))
                .Returns(_chapters);

            Subject.GetChapters(_parsedChapterInfo, _series, true, null);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.GetChaptersByVolume(It.IsAny<int>(), It.IsAny<int>()), Times.Once);

            Mocker.GetMock<IChapterService>()
                .Verify(v => v.GetChaptersBySceneVolume(It.IsAny<int>(), It.IsAny<int>()), Times.Once);
        }

        [Test]
        public void should_use_volume_zero_when_looking_up_is_partial_special_chapter_found_by_title()
        {
            _series.UseSceneNumbering = false;
            _parsedChapterInfo.VolumeNumber = 1;
            _parsedChapterInfo.ChapterNumbers = new int[] { 0 };
            _parsedChapterInfo.ReleaseTitle = "Series.Title.S01E00.My.Special.Chapter.1080p.AMZN.WEB-DL.DDP5.1.H264-TEPES";

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.FindChapterByTitle(_series.TvdbId, 0, _parsedChapterInfo.ReleaseTitle))
                  .Returns(
                      Builder<Chapter>.CreateNew()
                                      .With(e => e.VolumeNumber = 0)
                                      .With(e => e.ChapterNumber = 1)
                                      .Build());

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId);

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChapter(_series.TvdbId, 0, 1), Times.Once());
        }

        [Test]
        public void should_use_original_parse_result_when_special_chapter_lookup_by_title_fails()
        {
            _series.UseSceneNumbering = false;
            _parsedChapterInfo.VolumeNumber = 1;
            _parsedChapterInfo.ChapterNumbers = new int[] { 0 };
            _parsedChapterInfo.ReleaseTitle = "Series.Title.S01E00.My.Special.Chapter.1080p.AMZN.WEB-DL.DDP5.1.H264-TEPES";

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.FindChapterByTitle(_series.TvdbId, 0, _parsedChapterInfo.ReleaseTitle))
                  .Returns((Chapter)null);

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId);

            Mocker.GetMock<IChapterService>()
                  .Verify(v => v.FindChapter(_series.TvdbId, _parsedChapterInfo.VolumeNumber.Value, _parsedChapterInfo.ChapterNumbers.First()), Times.Once());
        }
    }
}
