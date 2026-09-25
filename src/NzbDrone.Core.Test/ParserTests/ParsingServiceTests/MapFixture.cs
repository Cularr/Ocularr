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

        private void GivenMatchByTvdbId()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                  .Returns(_series);
        }

        private void GivenMatchByTvRageId()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindByTvRageId(It.IsAny<int>()))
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

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_use_tvdbid_when_series_title_lookup_fails()
        {
            GivenMatchByTvdbId();

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTvdbId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_use_tvrageid_when_series_title_lookup_fails()
        {
            GivenMatchByTvRageId();

            Subject.Map(_parsedChapterInfo, 0, _series.TvRageId, null);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTvRageId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_not_use_tvrageid_when_scene_naming_exception_exists()
        {
            GivenMatchByTvRageId();

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(v => v.FindSceneMapping(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new SceneMapping { TvdbId = 10 });

            var result = Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTvRageId(It.IsAny<int>()), Times.Never());

            result.Series.Should().BeNull();
        }

        [Test]
        public void should_use_search_criteria_series_title()
        {
            GivenMatchBySeriesTitle();

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_FindByTitle_when_search_criteria_matching_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedChapterInfo, 10, 10, null, _singleChapterSearchCriteria);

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

            Subject.Map(_parsedChapterInfo, 10, 10, null, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_FindByTvdbId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedChapterInfo, 10, 10, null, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTvdbId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_FindByTvRageId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedChapterInfo, 0, 10, null, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTvRageId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_not_FindByTvRageId_when_search_criteria_and_FindByTitle_matching_fails_and_tvdb_id_is_specified()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedChapterInfo, 10, 10, null, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.FindByTvRageId(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_FindByImdbId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedChapterInfo, 0, 0, "tt12345", _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.FindByImdbId(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_not_FindByImdbId_when_search_criteria_and_FindByTitle_matching_fails_and_tvdb_id_is_specified()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedChapterInfo, 10, 10, "tt12345", _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.FindByImdbId(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_tvdbid_matching_when_alias_is_found()
        {
            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindTvdbId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(_series.TvdbId);

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_tvrageid_match_from_search_criteria_when_title_match_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_use_scene_volume_number_from_xem_mapping_if_alias_matches_a_specific_volume_number()
        {
            _parsedChapterInfo.VolumeNumber = 1;

            var sceneMapping = new SceneMapping
            {
                Type = "XemService",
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
                Type = "XemService",
                SceneVolumeNumber = 2
            };

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindSceneMapping(_parsedChapterInfo.SeriesTitle, _parsedChapterInfo.ReleaseTitle, _parsedChapterInfo.VolumeNumber.Value))
                .Returns(sceneMapping);

            var result = Subject.Map(_parsedChapterInfo, _series);

            result.MappedVolumeNumber.Should().Be(sceneMapping.SceneVolumeNumber);
        }

        [Test]
        public void should_use_tvdbid_matching_when_alias_without_year_is_found()
        {
            var alias = "Series Alias";

            _parsedChapterInfo.SeriesTitle = $"{alias} {_series.Year}";
            _parsedChapterInfo.SeriesTitleInfo.TitleWithoutYear = alias;
            _parsedChapterInfo.SeriesTitleInfo.Year = _series.Year;

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindTvdbId(alias, It.IsAny<string>(), It.IsAny<int>()))
                .Returns(_series.TvdbId);

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.FindByTvdbId(_series.Id))
                .Returns(_series);

            var result = Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId, null);

            result.Series.Should().Be(_series);

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.FindByTvdbId(It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_not_use_tvdbid_matching_when_alias_without_year_is_found_with_wrong_year()
        {
            var alias = "Series Alias";

            _parsedChapterInfo.SeriesTitle = $"{alias} {_series.Year}";
            _parsedChapterInfo.SeriesTitleInfo.TitleWithoutYear = alias;
            _parsedChapterInfo.SeriesTitleInfo.Year = _series.Year + 1;

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindTvdbId(alias, It.IsAny<string>(), It.IsAny<int>()))
                .Returns(_series.TvdbId);

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.FindByTvdbId(_series.Id))
                .Returns(_series);

            var result = Subject.Map(_parsedChapterInfo, 0, 0, "", null);

            result.Series.Should().BeNull();

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.FindByTvdbId(It.IsAny<int>()), Times.Once());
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

            var result = Subject.Map(_parsedChapterInfo, 0, 0, "", null);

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

            var result = Subject.Map(_parsedChapterInfo, 0, 0, "", null);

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
                  .Returns(new SceneMapping { TvdbId = _series.TvdbId });

            var result = Subject.Map(_parsedChapterInfo, _series.TvdbId, _series.TvRageId, _series.ImdbId);

            result.MappedVolumeNumber.Should().BeNull();
        }
    }
}
