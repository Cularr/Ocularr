using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    public class ReleaseSearchServiceFixture : CoreTest<ReleaseSearchService>
    {
        private Mock<IIndexer> _mockIndexer;
        private Series _xemSeries;
        private List<Episode> _xemEpisodes;

        [SetUp]
        public void SetUp()
        {
            _mockIndexer = Mocker.GetMock<IIndexer>();
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition { Id = 1 });
            _mockIndexer.SetupGet(s => s.SupportsSearch).Returns(true);

            Mocker.GetMock<IIndexerFactory>()
                  .Setup(s => s.AutomaticSearchEnabled(true))
                  .Returns(new List<IIndexer> { _mockIndexer.Object });

            Mocker.GetMock<IMakeDownloadDecision>()
                .Setup(s => s.GetSearchDecision(It.IsAny<List<Parser.Model.ReleaseInfo>>(), It.IsAny<SearchCriteriaBase>()))
                .Returns(new List<DownloadDecision>());

            _xemSeries = Builder<Series>.CreateNew()
                .With(v => v.UseSceneNumbering = true)
                .With(v => v.Monitored = true)
                .Build();

            _xemEpisodes = new List<Episode>();

            Mocker.GetMock<ISeriesService>()
                .Setup(v => v.GetSeries(_xemSeries.Id))
                .Returns(_xemSeries);

            Mocker.GetMock<IEpisodeService>()
                .Setup(v => v.GetEpisodesByVolume(_xemSeries.Id, It.IsAny<int>()))
                .Returns<int, int>((i, j) => _xemEpisodes.Where(d => d.VolumeNumber == j).ToList());

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                  .Returns(new List<SceneMapping>());

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.GetSceneNames(It.IsAny<int>(), It.IsAny<List<int>>(), It.IsAny<List<int>>()))
                  .Returns(new List<string>());
        }

        private void WithEpisode(int volumeNumber, int episodeNumber, int? sceneVolumeNumber, int? sceneEpisodeNumber, string releaseDate = null)
        {
            var episode = Builder<Episode>.CreateNew()
                .With(v => v.SeriesId == _xemSeries.Id)
                .With(v => v.Series == _xemSeries)
                .With(v => v.VolumeNumber, volumeNumber)
                .With(v => v.EpisodeNumber, episodeNumber)
                .With(v => v.SceneVolumeNumber, sceneVolumeNumber)
                .With(v => v.SceneEpisodeNumber, sceneEpisodeNumber)
                .With(v => v.ReleaseDate = releaseDate ?? $"{2000 + volumeNumber}-{(episodeNumber % 12) + 1:00}-05")
                .With(v => v.ReleaseDateUtc = DateTime.ParseExact(v.ReleaseDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal).ToUniversalTime())
                .With(v => v.Monitored = true)
                .Build();

            _xemEpisodes.Add(episode);
        }

        private void WithEpisodes()
        {
            // Volume 1 maps to Scene Volume 2 (one-to-one)
            WithEpisode(1, 12, 2, 3);
            WithEpisode(1, 13, 2, 4);

            // Volume 2 maps to Scene Volume 3 & 4 (one-to-one)
            WithEpisode(2, 1, 3, 11);
            WithEpisode(2, 2, 3, 12);
            WithEpisode(2, 3, 4, 11);
            WithEpisode(2, 4, 4, 12);

            // Volume 3 maps to Scene Volume 5 (partial)
            // Volume 4 maps to Scene Volume 5 & 6 (partial)
            WithEpisode(3, 1, 5, 11);
            WithEpisode(3, 2, 5, 12);
            WithEpisode(4, 1, 5, 13);
            WithEpisode(4, 2, 5, 14);
            WithEpisode(4, 3, 6, 11);
            WithEpisode(5, 1, 6, 12);

            // Volume 7+ maps normally, so no mapping specified.
            WithEpisode(7, 1, null, null);
            WithEpisode(7, 2, null, null);
        }

        private List<SearchCriteriaBase> WatchForSearchCriteria()
        {
            var result = new List<SearchCriteriaBase>();

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SingleEpisodeSearchCriteria>()))
                .Callback<SingleEpisodeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<VolumeSearchCriteria>()))
                .Callback<VolumeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<DailyEpisodeSearchCriteria>()))
                .Callback<DailyEpisodeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<DailyVolumeSearchCriteria>()))
                .Callback<DailyVolumeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<AnimeEpisodeSearchCriteria>()))
                .Callback<AnimeEpisodeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<AnimeVolumeSearchCriteria>()))
                .Callback<AnimeVolumeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SpecialEpisodeSearchCriteria>()))
                .Callback<SpecialEpisodeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            return result;
        }

        [Test]
        public async Task Tags_IndexerTags_SeriesNoTags_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 3 }
            });

            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_xemEpisodes.First(), true, false);

            var criteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task Tags_IndexerNoTags_SeriesTags_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1
            });

            _xemSeries = Builder<Series>.CreateNew()
                .With(v => v.UseSceneNumbering = true)
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3 })
                .Build();

            Mocker.GetMock<ISeriesService>()
                .Setup(v => v.GetSeries(_xemSeries.Id))
                .Returns(_xemSeries);

            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_xemEpisodes.First(), true, false);

            var criteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndSeriesTagsMatch_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _xemSeries = Builder<Series>.CreateNew()
                .With(v => v.UseSceneNumbering = true)
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3, 4, 5 })
                .Build();

            Mocker.GetMock<ISeriesService>()
                .Setup(v => v.GetSeries(_xemSeries.Id))
                .Returns(_xemSeries);

            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_xemEpisodes.First(), true, false);

            var criteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndSeriesTagsMismatch_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _xemSeries = Builder<Series>.CreateNew()
                .With(v => v.UseSceneNumbering = true)
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 4, 5, 6 })
                .Build();

            Mocker.GetMock<ISeriesService>()
                .Setup(v => v.GetSeries(_xemSeries.Id))
                .Returns(_xemSeries);

            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_xemEpisodes.First(), true, false);

            var criteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task scene_episodesearch()
        {
            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_xemEpisodes.First(), true, false);

            var criteria = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].VolumeNumber.Should().Be(2);
            criteria[0].EpisodeNumber.Should().Be(3);
        }

        [Test]
        public async Task scene_volumesearch()
        {
            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            var criteria = allCriteria.OfType<VolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].VolumeNumber.Should().Be(2);
        }

        [Test]
        public async Task scene_volumesearch_should_search_multiple_volumes()
        {
            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 2, false, false, true, false);

            var criteria = allCriteria.OfType<VolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(2);
            criteria[0].VolumeNumber.Should().Be(3);
            criteria[1].VolumeNumber.Should().Be(4);
        }

        [Test]
        public async Task scene_volumesearch_should_search_single_episode_if_possible()
        {
            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 4, false, false, true, false);

            var criteria1 = allCriteria.OfType<VolumeSearchCriteria>().ToList();
            var criteria2 = allCriteria.OfType<SingleEpisodeSearchCriteria>().ToList();

            criteria1.Count.Should().Be(1);
            criteria1[0].VolumeNumber.Should().Be(5);

            criteria2.Count.Should().Be(1);
            criteria2[0].VolumeNumber.Should().Be(6);
            criteria2[0].EpisodeNumber.Should().Be(11);
        }

        [Test]
        public async Task scene_volumesearch_should_use_volumenumber_if_no_scene_number_is_available()
        {
            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 7, false, false, true, false);

            var criteria = allCriteria.OfType<VolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].VolumeNumber.Should().Be(7);
        }

        [Test]
        public async Task scene_volumesearch_should_skip_search_if_no_episodes_after_filtering()
        {
            WithEpisodes();
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 1);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<VolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_completed_volume_should_search_packs_only()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            allCriteria.OfType<AnimeVolumeSearchCriteria>().Should().NotBeEmpty();
            allCriteria.OfType<AnimeEpisodeSearchCriteria>().Should().BeEmpty();
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_episodes_when_final_episode_airs_within_24_hours()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            var volume1 = _xemEpisodes.Where(e => e.VolumeNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            volume1[volume1.Count - 1].ReleaseDateUtc = DateTime.UtcNow.AddHours(6);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            allCriteria.OfType<AnimeVolumeSearchCriteria>().Should().NotBeEmpty();
            allCriteria.OfType<AnimeEpisodeSearchCriteria>().Should().BeEmpty();
        }

        [Test]
        public async Task volume_search_for_anime_should_use_full_volume_to_judge_completed_when_searching_a_subset()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            var volume1 = _xemEpisodes.Where(e => e.VolumeNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            volume1[volume1.Count - 1].ReleaseDateUtc = DateTime.UtcNow.AddDays(5);
            var subset = volume1.Where(e => e.ReleaseDateUtc.Value.Before(DateTime.UtcNow)).ToList();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, subset, false, true, false);

            allCriteria.OfType<AnimeEpisodeSearchCriteria>().Should().NotBeEmpty();
        }

        [Test]
        public async Task volume_search_for_anime_releasing_volume_should_search_released_episodes()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            var volume1 = _xemEpisodes.Where(e => e.VolumeNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            volume1[0].ReleaseDateUtc = DateTime.UtcNow.AddDays(-1);
            volume1[1].ReleaseDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            var episodeCriteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();
            episodeCriteria.Should().HaveCount(1);
            episodeCriteria.ForEach(c => c.IsVolumeSearch.Should().BeTrue());
        }

        [Test]
        public async Task volume_search_for_anime_releasing_should_search_for_each_monitored_released_episode()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            var volume1 = _xemEpisodes.Where(e => e.VolumeNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            volume1[0].ReleaseDateUtc = DateTime.UtcNow.AddDays(-1);
            volume1[volume1.Count - 1].ReleaseDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(volume1.Count(e => e.ReleaseDateUtc.Value.Before(DateTime.UtcNow)));
        }

        [Test]
        public async Task volume_search_for_anime_releasing_should_not_search_for_unmonitored_episodes()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.Monitored = false);
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            var volume1 = _xemEpisodes.Where(e => e.VolumeNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            volume1[0].ReleaseDateUtc = DateTime.UtcNow.AddDays(-1);
            volume1[volume1.Count - 1].ReleaseDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, true, true, false);

            var criteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_for_unreleased_episodes()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.ReleaseDateUtc = DateTime.UtcNow.AddDays(5));
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, false, false, true, false);

            var criteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_for_episodes_with_files()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 1);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_releasing_should_set_isVolumeSearch_flag()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            var volume1 = _xemEpisodes.Where(e => e.VolumeNumber == 1).OrderBy(e => e.EpisodeNumber).ToList();
            volume1[0].ReleaseDateUtc = DateTime.UtcNow.AddDays(-1);
            volume1[volume1.Count - 1].ReleaseDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeEpisodeSearchCriteria>().ToList();

            criteria.Should().NotBeEmpty();
            criteria.ForEach(c => c.IsVolumeSearch.Should().BeTrue());
        }

        [Test]
        public async Task volume_search_for_anime_should_search_for_each_monitored_volume()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeVolumeSearchCriteria>().ToList();

            var episodesForVolume1 = _xemEpisodes.Where(e => e.VolumeNumber == volumeNumber);
            criteria.Count.Should().Be(episodesForVolume1.Select(e => e.VolumeNumber).Distinct().Count());
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_for_unmonitored_volume()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.Monitored = false);
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, false, true, true, false);

            var criteria = allCriteria.OfType<AnimeVolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_for_unreleased_volume()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.ReleaseDateUtc = DateTime.UtcNow.AddDays(5));
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, false, false, true, false);

            var criteria = allCriteria.OfType<AnimeVolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_for_volume_with_files()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 1);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeVolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_should_pass_search_mode_from_scene_mapping()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            // Volume 1 episodes map to scene volume 2 (see WithEpisodes), so the scene
            // mapping must target scene volume 2 to survive the volume filter.
            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                  .Returns(new List<SceneMapping>
                  {
                      new SceneMapping
                      {
                          TvdbId = _xemSeries.TvdbId,
                          SearchTerm = "Sonarrs Volume Title",
                          ParseTerm = "sonarrsvolumetitle",
                          VolumeNumber = 2,
                          SceneVolumeNumber = 2,
                          SearchMode = SearchMode.SearchTitle
                      }
                  });

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeVolumeSearchCriteria>().ToList();

            criteria.Should().Contain(c => c.SearchMode == SearchMode.SearchTitle);
            criteria.Should().Contain(c => c.SceneTitles.Contains("Sonarrs Volume Title"));
        }

        [Test]
        public async Task volume_search_for_anime_should_search_a_series_wide_alias_and_a_volume_title_together()
        {
            WithEpisodes();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemEpisodes.ForEach(e => e.EpisodeFileId = 0);

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                  .Returns(new List<SceneMapping>
                  {
                      new SceneMapping
                      {
                          TvdbId = _xemSeries.TvdbId,
                          SearchTerm = "Sonarrs Volume Title",
                          ParseTerm = "sonarrsvolumetitle",
                          VolumeNumber = 2,
                          SceneVolumeNumber = 2
                      },
                      new SceneMapping
                      {
                          TvdbId = _xemSeries.TvdbId,
                          SearchTerm = "Sonarrs Series Alias",
                          ParseTerm = "sonarrsseriesalias",
                          SearchMode = SearchMode.SearchTitle
                      }
                  });

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeVolumeSearchCriteria>().ToList();

            criteria.Should().ContainSingle();
            criteria.First().SceneTitles.Should().Contain("Sonarrs Volume Title");
            criteria.First().SceneTitles.Should().Contain("Sonarrs Series Alias");
            criteria.First().VolumeSceneTitles.Should().BeEquivalentTo(new[] { "Sonarrs Volume Title" });
        }

        [Test]
        public async Task volume_search_for_daily_should_search_multiple_years()
        {
            WithEpisode(1, 1, null, null, "2005-12-30");
            WithEpisode(1, 2, null, null, "2005-12-31");
            WithEpisode(1, 3, null, null, "2006-01-01");
            WithEpisode(1, 4, null, null, "2006-01-02");
            _xemSeries.SeriesType = SeriesTypes.Daily;

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            var criteria = allCriteria.OfType<DailyVolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(2);
            criteria[0].Year.Should().Be(2005);
            criteria[1].Year.Should().Be(2006);
        }

        [Test]
        public async Task volume_search_for_daily_should_search_single_episode_if_possible()
        {
            WithEpisode(1, 1, null, null, "2005-12-30");
            WithEpisode(1, 2, null, null, "2005-12-31");
            WithEpisode(1, 3, null, null, "2006-01-01");
            _xemSeries.SeriesType = SeriesTypes.Daily;

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            var criteria1 = allCriteria.OfType<DailyVolumeSearchCriteria>().ToList();
            var criteria2 = allCriteria.OfType<DailyEpisodeSearchCriteria>().ToList();

            criteria1.Count.Should().Be(1);
            criteria1[0].Year.Should().Be(2005);

            criteria2.Count.Should().Be(1);
            criteria2[0].ReleaseDate.Should().Be(new DateTime(2006, 1, 1));
        }

        [Test]
        public async Task volume_search_for_daily_should_not_search_for_unmonitored_episodes()
        {
            WithEpisode(1, 1, null, null, "2005-12-30");
            WithEpisode(1, 2, null, null, "2005-12-31");
            WithEpisode(1, 3, null, null, "2006-01-01");
            _xemSeries.SeriesType = SeriesTypes.Daily;
            _xemEpisodes[0].Monitored = false;

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, true, true, false);

            var criteria1 = allCriteria.OfType<DailyVolumeSearchCriteria>().ToList();
            var criteria2 = allCriteria.OfType<DailyEpisodeSearchCriteria>().ToList();

            criteria1.Should().HaveCount(0);
            criteria2.Should().HaveCount(2);
        }

        [Test]
        public async Task getscenenames_should_use_volumenumber_if_no_scene_volumenumber_is_available()
        {
            WithEpisodes();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 7, false, false, true, false);

            Mocker.GetMock<ISceneMappingService>()
                  .Verify(v => v.FindByTvdbId(_xemSeries.Id), Times.Once());

            allCriteria.Should().HaveCount(1);
            allCriteria.First().Should().BeOfType<VolumeSearchCriteria>();
            allCriteria.First().As<VolumeSearchCriteria>().VolumeNumber.Should().Be(7);
        }

        [Test]
        public async Task episode_search_should_use_all_available_numbering_from_services_and_xem()
        {
            WithEpisode(1, 12, 2, 3);

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                .Returns(new List<SceneMapping>
                {
                    new SceneMapping
                    {
                        TvdbId = _xemSeries.TvdbId,
                        SearchTerm = _xemSeries.Title,
                        ParseTerm = _xemSeries.Title,
                        FilterRegex = "(?i)-(BTN)$",
                        VolumeNumber = 1,
                        SceneVolumeNumber = 1,
                        SceneOrigin = "tvdb",
                        Type = "ServicesProvider"
                    }
                });

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_xemEpisodes.First(), false, false);

            Mocker.GetMock<ISceneMappingService>()
                .Verify(v => v.FindByTvdbId(_xemSeries.Id), Times.Once());

            allCriteria.Should().HaveCount(2);

            allCriteria.First().Should().BeOfType<SingleEpisodeSearchCriteria>();
            allCriteria.First().As<SingleEpisodeSearchCriteria>().VolumeNumber.Should().Be(1);
            allCriteria.First().As<SingleEpisodeSearchCriteria>().EpisodeNumber.Should().Be(12);

            allCriteria.Last().Should().BeOfType<SingleEpisodeSearchCriteria>();
            allCriteria.Last().As<SingleEpisodeSearchCriteria>().VolumeNumber.Should().Be(2);
            allCriteria.Last().As<SingleEpisodeSearchCriteria>().EpisodeNumber.Should().Be(3);
        }

        [Test]
        public async Task episode_search_should_include_series_title_when_not_a_direct_title_match()
        {
            _xemSeries.Title = "Sonarr's Title";
            _xemSeries.CleanTitle = "sonarrstitle";

            WithEpisode(1, 12, 2, 3);

            Mocker.GetMock<ISceneMappingService>()
                .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                .Returns(new List<SceneMapping>
                {
                    new SceneMapping
                    {
                        TvdbId = _xemSeries.TvdbId,
                        SearchTerm = "Sonarrs Title",
                        ParseTerm = _xemSeries.CleanTitle,
                        VolumeNumber = 1,
                        SceneVolumeNumber = 1,
                        SceneOrigin = "tvdb",
                        Type = "ServicesProvider"
                    }
                });

            var allCriteria = WatchForSearchCriteria();

            await Subject.EpisodeSearch(_xemEpisodes.First(), false, false);

            Mocker.GetMock<ISceneMappingService>()
                .Verify(v => v.FindByTvdbId(_xemSeries.Id), Times.Once());

            allCriteria.Should().HaveCount(2);

            allCriteria.First().Should().BeOfType<SingleEpisodeSearchCriteria>();
            allCriteria.First().As<SingleEpisodeSearchCriteria>().VolumeNumber.Should().Be(1);
            allCriteria.First().As<SingleEpisodeSearchCriteria>().EpisodeNumber.Should().Be(12);

            allCriteria.Last().Should().BeOfType<SingleEpisodeSearchCriteria>();
            allCriteria.Last().As<SingleEpisodeSearchCriteria>().VolumeNumber.Should().Be(2);
            allCriteria.Last().As<SingleEpisodeSearchCriteria>().EpisodeNumber.Should().Be(3);
        }
    }
}
