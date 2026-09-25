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
        private List<Chapter> _xemChapters;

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

            _xemChapters = new List<Chapter>();

            Mocker.GetMock<ISeriesService>()
                .Setup(v => v.GetSeries(_xemSeries.Id))
                .Returns(_xemSeries);

            Mocker.GetMock<IChapterService>()
                .Setup(v => v.GetChaptersByVolume(_xemSeries.Id, It.IsAny<int>()))
                .Returns<int, int>((i, j) => _xemChapters.Where(d => d.VolumeNumber == j).ToList());

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.FindByTvdbId(It.IsAny<int>()))
                  .Returns(new List<SceneMapping>());

            Mocker.GetMock<ISceneMappingService>()
                  .Setup(s => s.GetSceneNames(It.IsAny<int>(), It.IsAny<List<int>>(), It.IsAny<List<int>>()))
                  .Returns(new List<string>());
        }

        private void WithChapter(int volumeNumber, int chapterNumber, int? sceneVolumeNumber, int? sceneChapterNumber, string releaseDate = null)
        {
            var chapter = Builder<Chapter>.CreateNew()
                .With(v => v.SeriesId == _xemSeries.Id)
                .With(v => v.Series == _xemSeries)
                .With(v => v.VolumeNumber, volumeNumber)
                .With(v => v.ChapterNumber, chapterNumber)
                .With(v => v.SceneVolumeNumber, sceneVolumeNumber)
                .With(v => v.SceneChapterNumber, sceneChapterNumber)
                .With(v => v.ReleaseDate = releaseDate ?? $"{2000 + volumeNumber}-{(chapterNumber % 12) + 1:00}-05")
                .With(v => v.ReleaseDateUtc = DateTime.ParseExact(v.ReleaseDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal).ToUniversalTime())
                .With(v => v.Monitored = true)
                .Build();

            _xemChapters.Add(chapter);
        }

        private void WithChapters()
        {
            // Volume 1 maps to Scene Volume 2 (one-to-one)
            WithChapter(1, 12, 2, 3);
            WithChapter(1, 13, 2, 4);

            // Volume 2 maps to Scene Volume 3 & 4 (one-to-one)
            WithChapter(2, 1, 3, 11);
            WithChapter(2, 2, 3, 12);
            WithChapter(2, 3, 4, 11);
            WithChapter(2, 4, 4, 12);

            // Volume 3 maps to Scene Volume 5 (partial)
            // Volume 4 maps to Scene Volume 5 & 6 (partial)
            WithChapter(3, 1, 5, 11);
            WithChapter(3, 2, 5, 12);
            WithChapter(4, 1, 5, 13);
            WithChapter(4, 2, 5, 14);
            WithChapter(4, 3, 6, 11);
            WithChapter(5, 1, 6, 12);

            // Volume 7+ maps normally, so no mapping specified.
            WithChapter(7, 1, null, null);
            WithChapter(7, 2, null, null);
        }

        private List<SearchCriteriaBase> WatchForSearchCriteria()
        {
            var result = new List<SearchCriteriaBase>();

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SingleChapterSearchCriteria>()))
                .Callback<SingleChapterSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<VolumeSearchCriteria>()))
                .Callback<VolumeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<DailyChapterSearchCriteria>()))
                .Callback<DailyChapterSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<DailyVolumeSearchCriteria>()))
                .Callback<DailyVolumeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<AnimeChapterSearchCriteria>()))
                .Callback<AnimeChapterSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<AnimeVolumeSearchCriteria>()))
                .Callback<AnimeVolumeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SpecialChapterSearchCriteria>()))
                .Callback<SpecialChapterSearchCriteria>(s => result.Add(s))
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

            WithChapters();

            var allCriteria = WatchForSearchCriteria();

            await Subject.ChapterSearch(_xemChapters.First(), true, false);

            var criteria = allCriteria.OfType<SingleChapterSearchCriteria>().ToList();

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

            WithChapters();

            var allCriteria = WatchForSearchCriteria();

            await Subject.ChapterSearch(_xemChapters.First(), true, false);

            var criteria = allCriteria.OfType<SingleChapterSearchCriteria>().ToList();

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

            WithChapters();

            var allCriteria = WatchForSearchCriteria();

            await Subject.ChapterSearch(_xemChapters.First(), true, false);

            var criteria = allCriteria.OfType<SingleChapterSearchCriteria>().ToList();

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

            WithChapters();

            var allCriteria = WatchForSearchCriteria();

            await Subject.ChapterSearch(_xemChapters.First(), true, false);

            var criteria = allCriteria.OfType<SingleChapterSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task scene_chaptersearch()
        {
            WithChapters();

            var allCriteria = WatchForSearchCriteria();

            await Subject.ChapterSearch(_xemChapters.First(), true, false);

            var criteria = allCriteria.OfType<SingleChapterSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].VolumeNumber.Should().Be(2);
            criteria[0].ChapterNumber.Should().Be(3);
        }

        [Test]
        public async Task scene_volumesearch()
        {
            WithChapters();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            var criteria = allCriteria.OfType<VolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].VolumeNumber.Should().Be(2);
        }

        [Test]
        public async Task scene_volumesearch_should_search_multiple_volumes()
        {
            WithChapters();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 2, false, false, true, false);

            var criteria = allCriteria.OfType<VolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(2);
            criteria[0].VolumeNumber.Should().Be(3);
            criteria[1].VolumeNumber.Should().Be(4);
        }

        [Test]
        public async Task scene_volumesearch_should_search_single_chapter_if_possible()
        {
            WithChapters();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 4, false, false, true, false);

            var criteria1 = allCriteria.OfType<VolumeSearchCriteria>().ToList();
            var criteria2 = allCriteria.OfType<SingleChapterSearchCriteria>().ToList();

            criteria1.Count.Should().Be(1);
            criteria1[0].VolumeNumber.Should().Be(5);

            criteria2.Count.Should().Be(1);
            criteria2[0].VolumeNumber.Should().Be(6);
            criteria2[0].ChapterNumber.Should().Be(11);
        }

        [Test]
        public async Task scene_volumesearch_should_use_volumenumber_if_no_scene_number_is_available()
        {
            WithChapters();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 7, false, false, true, false);

            var criteria = allCriteria.OfType<VolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
            criteria[0].VolumeNumber.Should().Be(7);
        }

        [Test]
        public async Task scene_volumesearch_should_skip_search_if_no_chapters_after_filtering()
        {
            WithChapters();
            _xemChapters.ForEach(e => e.ChapterFileId = 1);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<VolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_completed_volume_should_search_packs_only()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            allCriteria.OfType<AnimeVolumeSearchCriteria>().Should().NotBeEmpty();
            allCriteria.OfType<AnimeChapterSearchCriteria>().Should().BeEmpty();
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_chapters_when_final_chapter_airs_within_24_hours()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            var volume1 = _xemChapters.Where(e => e.VolumeNumber == 1).OrderBy(e => e.ChapterNumber).ToList();
            volume1[volume1.Count - 1].ReleaseDateUtc = DateTime.UtcNow.AddHours(6);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            allCriteria.OfType<AnimeVolumeSearchCriteria>().Should().NotBeEmpty();
            allCriteria.OfType<AnimeChapterSearchCriteria>().Should().BeEmpty();
        }

        [Test]
        public async Task volume_search_for_anime_should_use_full_volume_to_judge_completed_when_searching_a_subset()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            var volume1 = _xemChapters.Where(e => e.VolumeNumber == 1).OrderBy(e => e.ChapterNumber).ToList();
            volume1[volume1.Count - 1].ReleaseDateUtc = DateTime.UtcNow.AddDays(5);
            var subset = volume1.Where(e => e.ReleaseDateUtc.Value.Before(DateTime.UtcNow)).ToList();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, subset, false, true, false);

            allCriteria.OfType<AnimeChapterSearchCriteria>().Should().NotBeEmpty();
        }

        [Test]
        public async Task volume_search_for_anime_releasing_volume_should_search_released_chapters()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            var volume1 = _xemChapters.Where(e => e.VolumeNumber == 1).OrderBy(e => e.ChapterNumber).ToList();
            volume1[0].ReleaseDateUtc = DateTime.UtcNow.AddDays(-1);
            volume1[1].ReleaseDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            var chapterCriteria = allCriteria.OfType<AnimeChapterSearchCriteria>().ToList();
            chapterCriteria.Should().HaveCount(1);
            chapterCriteria.ForEach(c => c.IsVolumeSearch.Should().BeTrue());
        }

        [Test]
        public async Task volume_search_for_anime_releasing_should_search_for_each_monitored_released_chapter()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            var volume1 = _xemChapters.Where(e => e.VolumeNumber == 1).OrderBy(e => e.ChapterNumber).ToList();
            volume1[0].ReleaseDateUtc = DateTime.UtcNow.AddDays(-1);
            volume1[volume1.Count - 1].ReleaseDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeChapterSearchCriteria>().ToList();

            criteria.Count.Should().Be(volume1.Count(e => e.ReleaseDateUtc.Value.Before(DateTime.UtcNow)));
        }

        [Test]
        public async Task volume_search_for_anime_releasing_should_not_search_for_unmonitored_chapters()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.Monitored = false);
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            var volume1 = _xemChapters.Where(e => e.VolumeNumber == 1).OrderBy(e => e.ChapterNumber).ToList();
            volume1[0].ReleaseDateUtc = DateTime.UtcNow.AddDays(-1);
            volume1[volume1.Count - 1].ReleaseDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, true, true, false);

            var criteria = allCriteria.OfType<AnimeChapterSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_for_unreleased_chapters()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ReleaseDateUtc = DateTime.UtcNow.AddDays(5));
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, false, false, true, false);

            var criteria = allCriteria.OfType<AnimeChapterSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_for_chapters_with_files()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ChapterFileId = 1);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeChapterSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_releasing_should_set_isVolumeSearch_flag()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            var volume1 = _xemChapters.Where(e => e.VolumeNumber == 1).OrderBy(e => e.ChapterNumber).ToList();
            volume1[0].ReleaseDateUtc = DateTime.UtcNow.AddDays(-1);
            volume1[volume1.Count - 1].ReleaseDateUtc = DateTime.UtcNow.AddDays(5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeChapterSearchCriteria>().ToList();

            criteria.Should().NotBeEmpty();
            criteria.ForEach(c => c.IsVolumeSearch.Should().BeTrue());
        }

        [Test]
        public async Task volume_search_for_anime_should_search_for_each_monitored_volume()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeVolumeSearchCriteria>().ToList();

            var chaptersForVolume1 = _xemChapters.Where(e => e.VolumeNumber == volumeNumber);
            criteria.Count.Should().Be(chaptersForVolume1.Select(e => e.VolumeNumber).Distinct().Count());
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_for_unmonitored_volume()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.Monitored = false);
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, false, true, true, false);

            var criteria = allCriteria.OfType<AnimeVolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_for_unreleased_volume()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ReleaseDateUtc = DateTime.UtcNow.AddDays(5));
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, false, false, true, false);

            var criteria = allCriteria.OfType<AnimeVolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_should_not_search_for_volume_with_files()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ChapterFileId = 1);

            var volumeNumber = 1;
            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, volumeNumber, true, false, true, false);

            var criteria = allCriteria.OfType<AnimeVolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task volume_search_for_anime_should_pass_search_mode_from_scene_mapping()
        {
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

            // Volume 1 chapters map to scene volume 2 (see WithChapters), so the scene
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
            WithChapters();
            _xemSeries.SeriesType = SeriesTypes.Anime;
            _xemChapters.ForEach(e => e.ChapterFileId = 0);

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
            WithChapter(1, 1, null, null, "2005-12-30");
            WithChapter(1, 2, null, null, "2005-12-31");
            WithChapter(1, 3, null, null, "2006-01-01");
            WithChapter(1, 4, null, null, "2006-01-02");
            _xemSeries.SeriesType = SeriesTypes.Daily;

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            var criteria = allCriteria.OfType<DailyVolumeSearchCriteria>().ToList();

            criteria.Count.Should().Be(2);
            criteria[0].Year.Should().Be(2005);
            criteria[1].Year.Should().Be(2006);
        }

        [Test]
        public async Task volume_search_for_daily_should_search_single_chapter_if_possible()
        {
            WithChapter(1, 1, null, null, "2005-12-30");
            WithChapter(1, 2, null, null, "2005-12-31");
            WithChapter(1, 3, null, null, "2006-01-01");
            _xemSeries.SeriesType = SeriesTypes.Daily;

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, false, true, false);

            var criteria1 = allCriteria.OfType<DailyVolumeSearchCriteria>().ToList();
            var criteria2 = allCriteria.OfType<DailyChapterSearchCriteria>().ToList();

            criteria1.Count.Should().Be(1);
            criteria1[0].Year.Should().Be(2005);

            criteria2.Count.Should().Be(1);
            criteria2[0].ReleaseDate.Should().Be(new DateTime(2006, 1, 1));
        }

        [Test]
        public async Task volume_search_for_daily_should_not_search_for_unmonitored_chapters()
        {
            WithChapter(1, 1, null, null, "2005-12-30");
            WithChapter(1, 2, null, null, "2005-12-31");
            WithChapter(1, 3, null, null, "2006-01-01");
            _xemSeries.SeriesType = SeriesTypes.Daily;
            _xemChapters[0].Monitored = false;

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 1, false, true, true, false);

            var criteria1 = allCriteria.OfType<DailyVolumeSearchCriteria>().ToList();
            var criteria2 = allCriteria.OfType<DailyChapterSearchCriteria>().ToList();

            criteria1.Should().HaveCount(0);
            criteria2.Should().HaveCount(2);
        }

        [Test]
        public async Task getscenenames_should_use_volumenumber_if_no_scene_volumenumber_is_available()
        {
            WithChapters();

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(_xemSeries.Id, 7, false, false, true, false);

            Mocker.GetMock<ISceneMappingService>()
                  .Verify(v => v.FindByTvdbId(_xemSeries.Id), Times.Once());

            allCriteria.Should().HaveCount(1);
            allCriteria.First().Should().BeOfType<VolumeSearchCriteria>();
            allCriteria.First().As<VolumeSearchCriteria>().VolumeNumber.Should().Be(7);
        }

        [Test]
        public async Task chapter_search_should_use_all_available_numbering_from_services_and_xem()
        {
            WithChapter(1, 12, 2, 3);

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

            await Subject.ChapterSearch(_xemChapters.First(), false, false);

            Mocker.GetMock<ISceneMappingService>()
                .Verify(v => v.FindByTvdbId(_xemSeries.Id), Times.Once());

            allCriteria.Should().HaveCount(2);

            allCriteria.First().Should().BeOfType<SingleChapterSearchCriteria>();
            allCriteria.First().As<SingleChapterSearchCriteria>().VolumeNumber.Should().Be(1);
            allCriteria.First().As<SingleChapterSearchCriteria>().ChapterNumber.Should().Be(12);

            allCriteria.Last().Should().BeOfType<SingleChapterSearchCriteria>();
            allCriteria.Last().As<SingleChapterSearchCriteria>().VolumeNumber.Should().Be(2);
            allCriteria.Last().As<SingleChapterSearchCriteria>().ChapterNumber.Should().Be(3);
        }

        [Test]
        public async Task chapter_search_should_include_series_title_when_not_a_direct_title_match()
        {
            _xemSeries.Title = "Sonarr's Title";
            _xemSeries.CleanTitle = "sonarrstitle";

            WithChapter(1, 12, 2, 3);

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

            await Subject.ChapterSearch(_xemChapters.First(), false, false);

            Mocker.GetMock<ISceneMappingService>()
                .Verify(v => v.FindByTvdbId(_xemSeries.Id), Times.Once());

            allCriteria.Should().HaveCount(2);

            allCriteria.First().Should().BeOfType<SingleChapterSearchCriteria>();
            allCriteria.First().As<SingleChapterSearchCriteria>().VolumeNumber.Should().Be(1);
            allCriteria.First().As<SingleChapterSearchCriteria>().ChapterNumber.Should().Be(12);

            allCriteria.Last().Should().BeOfType<SingleChapterSearchCriteria>();
            allCriteria.Last().As<SingleChapterSearchCriteria>().VolumeNumber.Should().Be(2);
            allCriteria.Last().As<SingleChapterSearchCriteria>().ChapterNumber.Should().Be(3);
        }
    }
}
