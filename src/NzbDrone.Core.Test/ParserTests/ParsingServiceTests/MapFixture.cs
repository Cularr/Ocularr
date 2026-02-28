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
    public class MapFixture : TestBase<ParsingService>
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
                SeriesTitleInfo = new SeriesTitleInfo(),
                VolumeNumber = 1,
                ChapterNumbers = new[] { 1 },
                Languages = new List<Language> { Language.English }
            };

            _singleChapterSearchCriteria = new SingleChapterSearchCriteria
            {
                Series = _series,
                ChapterNumber = _chapters.First().ChapterNumber,
                VolumeNumber = _chapters.First().VolumeNumber,
                Chapters = _chapters
            };
        }

        private void GivenMatchBySeriesTitle()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindByTitle(It.IsAny<string>()))
                  .Returns(_series);
        }

        private void GivenMatchByBakaId()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindByBakaId(It.IsAny<int>()))
                  .Returns(_series);
        }

        private void GivenParseResultSeriesDoesntMatchSearchCriteria()
        {
            _parsedChapterInfo.SeriesTitle = "Another Name";
        }

        [Test]
        public void should_lookup_series_by_name()
        {
            GivenMatchBySeriesTitle();

            Subject.Map(_parsedChapterInfo, _series.BakaId);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_use_baka_id_when_series_title_lookup_fails()
        {
            GivenMatchByBakaId();

            Subject.Map(_parsedChapterInfo, _series.BakaId);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByBakaId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_use_scene_mapping_baka_id_not_series_baka_id_when_mapping_exists()
        {
            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new SceneMapping { BakaId = 10 });

            var result = Subject.Map(_parsedChapterInfo, _series.BakaId);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>()), Times.Never());

            result.Series.Should().BeNull();
        }

        [Test]
        public void should_use_search_criteria_series_title()
        {
            GivenMatchBySeriesTitle();

            Subject.Map(_parsedChapterInfo, _series.BakaId, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_FindByTitle_when_search_criteria_matching_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedChapterInfo, 10, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_FindByTitle_using_year_when_FindByTitle_matching_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            _parsedChapterInfo.SeriesTitleInfo = new SeriesTitleInfo
            {
                Title = "Series Title 2017",
                TitleWithoutYear = "Series Title",
                Year = 2017
            };

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindByTitle(_parsedChapterInfo.SeriesTitleInfo.TitleWithoutYear, _parsedChapterInfo.SeriesTitleInfo.Year))
                  .Returns(_series);

            Subject.Map(_parsedChapterInfo, 10, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_FindByBakaId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedChapterInfo, 10, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByBakaId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_use_scene_volume_number_from_xem_mapping_if_alias_matches_a_specific_volume_number()
        {
            _parsedChapterInfo.VolumeNumber = 1;

            var sceneMapping = new SceneMapping
            {
                TitleType = TitleType.Scene,
                ProviderName = "XemService",
                SceneVolumeNumber = 2
            };

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindSceneMapping(_parsedChapterInfo.SeriesTitle, _parsedChapterInfo.ReleaseTitle, _parsedChapterInfo.VolumeNumber.Value))
                .Returns(sceneMapping);

            var result = Subject.Map(_parsedChapterInfo, _series);

            result.MappedVolumeNumber.Should().Be(sceneMapping.SceneVolumeNumber);
        }

        [Test]
        public void should_not_use_scene_volume_number_from_xem_mapping_if_alias_matches_a_specific_volume_number_but_did_not_parse_volume_1()
        {
            _parsedChapterInfo.VolumeNumber = 2;

            var sceneMapping = new SceneMapping
            {
                TitleType = TitleType.Scene,
                ProviderName = "XemService",
                SceneVolumeNumber = 2
            };

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindSceneMapping(_parsedChapterInfo.SeriesTitle, _parsedChapterInfo.ReleaseTitle, _parsedChapterInfo.VolumeNumber.Value))
                .Returns(sceneMapping);

            var result = Subject.Map(_parsedChapterInfo, _series);

            result.MappedVolumeNumber.Should().Be(sceneMapping.SceneVolumeNumber);
        }

        [Test]
        public void should_use_baka_id_matching_when_alias_is_found()
        {
            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new SceneMapping { BakaId = _series.BakaId });

            Subject.Map(_parsedChapterInfo, _series.BakaId, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_bakaid_match_from_search_criteria_when_title_match_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedChapterInfo, _series.BakaId, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_baka_id_matching_when_alias_without_year_is_found()
        {
            var alias = "Series Alias";

            _parsedChapterInfo.SeriesTitle = $"{alias} {_series.Year}";
            _parsedChapterInfo.SeriesTitleInfo.TitleWithoutYear = alias;
            _parsedChapterInfo.SeriesTitleInfo.Year = _series.Year;

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                .Returns(new SceneMapping { BakaId = _series.BakaId });

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.FindByBakaId(_series.BakaId))
                .Returns(_series);

            var result = Subject.Map(_parsedChapterInfo, _series.BakaId, (SearchCriteriaBase)null);

            result.Series.Should().Be(_series);

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.FindByBakaId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_match_series_by_external_link_from_scene_mapping()
        {
            var sceneMapping = new SceneMapping
            {
                BakaId = _series.BakaId,
                TitleType = TitleType.Scene,
                ProviderName = "MyAnimeList"
            };

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                .Returns(sceneMapping);

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.FindByBakaId(_series.BakaId))
                .Returns(_series);

            var result = Subject.Map(_parsedChapterInfo, 0, (SearchCriteriaBase)null);

            result.Series.Should().Be(_series);

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.FindByBakaId(_series.BakaId), Times.Once());
        }

        [Test]
        public void should_prioritize_scene_mapping_over_title_match()
        {
            var sceneMapping = new SceneMapping
            {
                BakaId = _series.BakaId + 100,
                TitleType = TitleType.Scene,
                ProviderName = "AniList"
            };

            var differentSeries = Builder<Series>.CreateNew()
                .With(s => s.BakaId = _series.BakaId + 100)
                .Build();

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                .Returns(sceneMapping);

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.FindByTitle(It.IsAny<string>()))
                .Returns(_series);

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.FindByBakaId(_series.BakaId + 100))
                .Returns(differentSeries);

            var result = Subject.Map(_parsedChapterInfo, 0, (SearchCriteriaBase)null);

            result.Series.Should().Be(differentSeries);

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.FindByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_not_use_baka_id_matching_when_alias_without_year_is_found_with_wrong_year()
        {
            var alias = "Series Alias";

            _parsedChapterInfo.SeriesTitle = $"{alias} {_series.Year}";
            _parsedChapterInfo.SeriesTitleInfo.TitleWithoutYear = alias;
            _parsedChapterInfo.SeriesTitleInfo.Year = _series.Year + 1;

            var result = Subject.Map(_parsedChapterInfo, 0, (SearchCriteriaBase)null);

            result.Series.Should().BeNull();

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.FindByBakaId(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_use_year_when_looking_up_by_all_titles_in_release_title()
        {
            var alias = "Series Alias";
            var title = "Series Title";

            _parsedChapterInfo.SeriesTitle = $"Series Title AKA Series Alias {_series.Year}";
            _parsedChapterInfo.SeriesTitleInfo.AllTitles = [
                title,
                alias
            ];
            _parsedChapterInfo.SeriesTitleInfo.Year = _series.Year;

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.FindByTitle(title, _series.Year))
                .Returns(_series);

            var result = Subject.Map(_parsedChapterInfo, 0, (SearchCriteriaBase)null);

            result.Series.Should().Be(_series);
        }

        [Test]
        public void should_use_title_with_year_when_looking_up_by_all_titles_in_release_title()
        {
            var alias = "Series Alias";
            var title = "Series Title";

            _parsedChapterInfo.SeriesTitle = $"Series Title AKA Series Alias {_series.Year}";
            _parsedChapterInfo.SeriesTitleInfo.AllTitles = [
                title,
                alias
            ];
            _parsedChapterInfo.SeriesTitleInfo.Year = _series.Year;

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.FindByTitle($"{title} {_series.Year}"))
                .Returns(_series);

            var result = Subject.Map(_parsedChapterInfo, 0, (SearchCriteriaBase)null);

            result.Series.Should().Be(_series);
        }

        [Test]
        public void should_not_have_a_mapped_volume_number_when_the_scene_mapping_has_no_volume()
        {
            GivenMatchBySeriesTitle();

            _parsedChapterInfo.VolumeNumber = null;
            _parsedChapterInfo.IsVolumeTitle = true;
            _parsedChapterInfo.ChapterNumbers = [];

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new SceneMapping { BakaId = _series.BakaId });

            var result = Subject.Map(_parsedChapterInfo, _series.BakaId);

            result.MappedVolumeNumber.Should().BeNull();
        }
    }
}
