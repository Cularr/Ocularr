using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    public class ReleaseSearchServiceFixture : CoreTest<ReleaseSearchService>
    {
        private Mock<IIndexer> _mockIndexer;
        private Series _series;
        private SeriesWorks _seriesWorks;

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

            _seriesWorks = new SeriesWorks();

            GivenSeries(new HashSet<int>());

            Mocker.GetMock<IWorkService>()
                .Setup(v => v.GetSeriesWorks(It.IsAny<int>()))
                .Returns(_seriesWorks);

            Mocker.GetMock<IWorkService>()
                .Setup(v => v.GetWork(It.IsAny<int>()))
                .Returns<int>(id => _seriesWorks.Works.Single(w => w.Id == id));

            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.GetAllTitlesForSeries(It.IsAny<int>()))
                  .Returns(new List<AlternativeTitle>());

            Mocker.GetMock<IQualityProfileService>()
                  .Setup(s => s.GetAcceptableLanguages(It.IsAny<int>(), It.IsAny<Language>()))
                  .Returns(new List<Language>());
        }

        private void GivenSeries(HashSet<int> tags)
        {
            _series = Builder<Series>.CreateNew()
                .With(v => v.Id = 1)
                .With(v => v.Title = "Series Title")
                .With(v => v.Monitored = true)
                .With(v => v.SelectedCollectionId = null)
                .With(v => v.Tags = tags)
                .Build();

            Mocker.GetMock<ISeriesService>()
                .Setup(v => v.GetSeries(_series.Id))
                .Returns(_series);
        }

        private Work GivenWork(int id, WorkKind kind, decimal number)
        {
            var work = new Work
            {
                Id = id,
                SeriesId = _series.Id,
                Kind = kind,
                Number = number,
                Monitored = true,
                ReleaseDateUtc = DateTime.UtcNow.AddDays(-7)
            };

            _seriesWorks.Works.Add(work);

            return work;
        }

        private void GivenBinding(Work parent, Work child)
        {
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = parent.Id, ChildWorkId = child.Id });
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

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SequentialChapterSearchCriteria>()))
                .Callback<SequentialChapterSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SequentialVolumeSearchCriteria>()))
                .Callback<SequentialVolumeSearchCriteria>(s => result.Add(s))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<ChronologicalChapterSearchCriteria>()))
                .Callback<ChronologicalChapterSearchCriteria>(s => result.Add(s))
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

            var chapter = GivenWork(1, WorkKind.Chapter, 1);
            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.Should().BeEmpty();
        }

        [Test]
        public async Task Tags_IndexerNoTags_SeriesTags_IndexerIncluded()
        {
            GivenSeries(new HashSet<int> { 3 });

            var chapter = GivenWork(1, WorkKind.Chapter, 1);
            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.OfType<SingleChapterSearchCriteria>().Should().HaveCount(1);
        }

        [Test]
        public async Task Tags_IndexerAndSeriesTagsMatch_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            GivenSeries(new HashSet<int> { 3, 4, 5 });

            var chapter = GivenWork(1, WorkKind.Chapter, 1);
            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.OfType<SingleChapterSearchCriteria>().Should().HaveCount(1);
        }

        [Test]
        public async Task Tags_IndexerAndSeriesTagsMismatch_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            GivenSeries(new HashSet<int> { 4, 5, 6 });

            var chapter = GivenWork(1, WorkKind.Chapter, 1);
            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.Should().BeEmpty();
        }

        [Test]
        public async Task chapter_search_should_use_work_number_and_parent_volume()
        {
            var volume = GivenWork(1, WorkKind.Volume, 2);
            var chapter = GivenWork(2, WorkKind.Chapter, 7.5m);
            GivenBinding(volume, chapter);

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter.Id, true, false);

            var criteria = allCriteria.Single().As<SingleChapterSearchCriteria>();
            criteria.ChapterNumber.Should().Be(7.5m);
            criteria.VolumeNumber.Should().Be(2);
            criteria.Works.Should().ContainSingle().Which.Should().Be(chapter);
        }

        [Test]
        public async Task chapter_search_should_use_volume_zero_for_unbound_chapter()
        {
            var chapter = GivenWork(1, WorkKind.Chapter, 12);

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.Single().As<SingleChapterSearchCriteria>().VolumeNumber.Should().Be(0);
        }

        [Test]
        public async Task work_search_for_volume_should_search_volume()
        {
            var volume = GivenWork(1, WorkKind.Volume, 3);

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(volume, true, false);

            allCriteria.Single().Should().BeOfType<VolumeSearchCriteria>();
        }

        [Test]
        public async Task volume_search_should_search_the_series_of_the_given_volume()
        {
            var volume = GivenWork(1, WorkKind.Volume, 3);
            var searched = new Work { Id = volume.Id, SeriesId = 2, Kind = WorkKind.Volume, Number = 3 };

            Mocker.GetMock<ISeriesService>()
                .Setup(v => v.GetSeries(2))
                .Returns(_series);

            WatchForSearchCriteria();

            await Subject.VolumeSearch(searched, false, true, true, false);

            Mocker.GetMock<ISeriesService>().Verify(v => v.GetSeries(2), Times.Once());
            Mocker.GetMock<IWorkService>().Verify(v => v.GetWork(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public async Task volume_search_should_include_bound_chapters()
        {
            var volume = GivenWork(1, WorkKind.Volume, 3);
            var first = GivenWork(2, WorkKind.Chapter, 10);
            var second = GivenWork(3, WorkKind.Chapter, 11);
            GivenWork(4, WorkKind.Chapter, 12);
            GivenBinding(volume, first);
            GivenBinding(volume, second);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            var criteria = allCriteria.Single().As<VolumeSearchCriteria>();
            criteria.VolumeNumber.Should().Be(3);
            criteria.MonitoredChaptersOnly.Should().BeTrue();
            criteria.Works.Select(w => w.Id).Should().BeEquivalentTo(new[] { volume.Id, first.Id, second.Id });
        }

        [Test]
        public async Task volume_search_should_only_include_given_works()
        {
            var volume = GivenWork(1, WorkKind.Volume, 3);
            var first = GivenWork(2, WorkKind.Chapter, 10);
            var second = GivenWork(3, WorkKind.Chapter, 11);
            GivenBinding(volume, first);
            GivenBinding(volume, second);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, new List<Work> { second }, true, true, false);

            var criteria = allCriteria.Single().As<VolumeSearchCriteria>();
            criteria.VolumeNumber.Should().Be(3);
            criteria.Works.Should().Equal(second);
        }

        [Test]
        public async Task volume_search_should_skip_chapters_with_files_when_missing_only()
        {
            var volume = GivenWork(1, WorkKind.Volume, 3);
            volume.FileState = WorkFileState.Partial;
            var first = GivenWork(2, WorkKind.Chapter, 10);
            first.FileState = WorkFileState.Direct;
            var second = GivenWork(3, WorkKind.Chapter, 11);
            GivenBinding(volume, first);
            GivenBinding(volume, second);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, true, true, true, false);

            allCriteria.Single().Works.Select(w => w.Id).Should().BeEquivalentTo(new[] { volume.Id, second.Id });
        }

        [Test]
        public async Task volume_search_should_skip_volume_with_file_when_missing_only()
        {
            var volume = GivenWork(1, WorkKind.Volume, 3);
            volume.FileState = WorkFileState.Direct;

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, true, true, true, false);

            allCriteria.Should().BeEmpty();
        }

        [Test]
        public async Task search_should_include_series_title()
        {
            var chapter = GivenWork(1, WorkKind.Chapter, 1);

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.Single().SceneTitles.Should().Contain(_series.Title);
        }

        [Test]
        public async Task search_should_include_original_english_and_wanted_language_titles_only()
        {
            _series.OriginalLanguage = Language.Japanese;

            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.GetAllTitlesForSeries(_series.Id))
                  .Returns(new List<AlternativeTitle>
                  {
                      new AlternativeTitle("オルタネートタイトル", AlternativeTitleType.Native, Language.Japanese),
                      new AlternativeTitle("Alternate Title Romanized", AlternativeTitleType.Romanized, Language.Japanese),
                      new AlternativeTitle("Alternate Title English", AlternativeTitleType.Translation, Language.English),
                      new AlternativeTitle("Second English", AlternativeTitleType.Translation, Language.English),
                      new AlternativeTitle("Alternate Title German", AlternativeTitleType.Translation, Language.German),
                      new AlternativeTitle("Alternate Title French", AlternativeTitleType.Translation, Language.French)
                  });

            Mocker.GetMock<IQualityProfileService>()
                  .Setup(s => s.GetAcceptableLanguages(_series.QualityProfileId, Language.Japanese))
                  .Returns(new List<Language> { Language.German });

            var chapter = GivenWork(1, WorkKind.Chapter, 1);
            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.Single().SceneTitles.Should().BeEquivalentTo(new[] { _series.Title, "オルタネートタイトル", "Alternate Title Romanized", "Alternate Title English", "Alternate Title German" });
        }

        [Test]
        public async Task search_should_fall_back_to_original_language_translation_title()
        {
            _series.OriginalLanguage = Language.Korean;

            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.GetAllTitlesForSeries(_series.Id))
                  .Returns(new List<AlternativeTitle>
                  {
                      new AlternativeTitle("시리즈 제목", AlternativeTitleType.Translation, Language.Korean),
                      new AlternativeTitle("Alternate Title", AlternativeTitleType.Romanized, Language.Korean)
                  });

            var chapter = GivenWork(1, WorkKind.Chapter, 1);
            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.Single().SceneTitles.Should().Contain("시리즈 제목");
        }

        [Test]
        public async Task volume_search_should_search_partially_downloaded_volume_when_missing_only()
        {
            var volume = GivenWork(1, WorkKind.Volume, 3);
            volume.FileState = WorkFileState.Partial;

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, true, true, true, false);

            allCriteria.Should().ContainSingle();
        }

        [Test]
        public async Task chapter_search_for_sequential_should_use_absolute_number()
        {
            _series.Ordering = Order.Sequential;

            var chapter = GivenWork(1, WorkKind.Chapter, 12.5m);
            chapter.AbsoluteNumber = 40;

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            var criteria = allCriteria.Single().As<SequentialChapterSearchCriteria>();
            criteria.ChapterNumber.Should().Be(12.5m);
            criteria.AbsoluteChapterNumber.Should().Be(40);
            criteria.IsVolumeSearch.Should().BeFalse();
        }

        [Test]
        public async Task volume_search_for_sequential_should_search_released_chapters_when_volume_is_incomplete()
        {
            _series.Ordering = Order.Sequential;

            var volume = GivenWork(1, WorkKind.Volume, 3);
            var released = GivenWork(2, WorkKind.Chapter, 10);
            var upcoming = GivenWork(3, WorkKind.Chapter, 11);
            upcoming.ReleaseDateUtc = DateTime.UtcNow.AddDays(7);
            GivenBinding(volume, released);
            GivenBinding(volume, upcoming);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<SequentialVolumeSearchCriteria>().Single().VolumeNumber.Should().Be(3);
            allCriteria.OfType<SequentialChapterSearchCriteria>().Single().Works.Should().ContainSingle().Which.Should().Be(released);
        }

        [Test]
        public async Task volume_search_for_sequential_should_check_whole_volume_when_given_works()
        {
            _series.Ordering = Order.Sequential;

            var volume = GivenWork(1, WorkKind.Volume, 3);
            var released = GivenWork(2, WorkKind.Chapter, 10);
            var upcoming = GivenWork(3, WorkKind.Chapter, 11);
            upcoming.ReleaseDateUtc = DateTime.UtcNow.AddDays(7);
            GivenBinding(volume, released);
            GivenBinding(volume, upcoming);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, new List<Work> { released }, true, true, false);

            allCriteria.OfType<SequentialChapterSearchCriteria>().Single().Works.Should().ContainSingle().Which.Should().Be(released);
        }

        [Test]
        public async Task volume_search_for_sequential_should_search_undated_chapters_when_volume_is_incomplete()
        {
            _series.Ordering = Order.Sequential;

            var volume = GivenWork(1, WorkKind.Volume, 3);
            var undated = GivenWork(2, WorkKind.Chapter, 10);
            undated.ReleaseDateUtc = null;
            var upcoming = GivenWork(3, WorkKind.Chapter, 11);
            upcoming.ReleaseDateUtc = DateTime.UtcNow.AddDays(7);
            GivenBinding(volume, undated);
            GivenBinding(volume, upcoming);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<SequentialChapterSearchCriteria>().Single().Works.Should().ContainSingle().Which.Should().Be(undated);
        }

        [Test]
        public async Task chapter_search_for_chronological_should_search_by_number_without_release_date()
        {
            _series.Ordering = Order.Chronological;

            var chapter = GivenWork(1, WorkKind.Chapter, 5);

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.Single().Should().BeOfType<SingleChapterSearchCriteria>();
        }

        [TestCase("2024")]
        [TestCase("2024-03")]
        public async Task chapter_search_for_chronological_should_search_by_number_with_partial_release_date(string releaseDate)
        {
            _series.Ordering = Order.Chronological;

            var chapter = GivenWork(1, WorkKind.Chapter, 5);
            chapter.ReleaseDate = releaseDate;

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.Single().Should().BeOfType<SingleChapterSearchCriteria>();
        }

        [Test]
        public async Task volume_search_for_chronological_should_skip_partial_release_dates()
        {
            _series.Ordering = Order.Chronological;

            var volume = GivenWork(1, WorkKind.Volume, 1);
            var exact = GivenWork(2, WorkKind.Chapter, 1);
            exact.ReleaseDate = "2024-03-05";
            var partial = GivenWork(3, WorkKind.Chapter, 2);
            partial.ReleaseDate = "2024";
            GivenBinding(volume, exact);
            GivenBinding(volume, partial);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.Single().As<ChronologicalChapterSearchCriteria>().ReleaseDate.Should().Be(new DateTime(2024, 3, 5));
        }

        [Test]
        public async Task chapter_search_for_chronological_should_search_by_release_date()
        {
            _series.Ordering = Order.Chronological;

            var chapter = GivenWork(1, WorkKind.Chapter, 1);
            chapter.ReleaseDate = "2024-03-05";

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.Single().As<ChronologicalChapterSearchCriteria>().ReleaseDate.Should().Be(new DateTime(2024, 3, 5));
        }

        [Test]
        public async Task partial_chapter_search_for_chronological_should_search_by_number()
        {
            _series.Ordering = Order.Chronological;

            var part = GivenWork(1, WorkKind.PartialChapter, 180.1m);
            part.ReleaseDate = "2024-03-05";

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(part, true, false);

            allCriteria.Single().Should().BeOfType<SingleChapterSearchCriteria>();
        }

        [Test]
        public async Task chapter_search_for_extra_should_search_by_title_and_number()
        {
            var extra = GivenWork(1, WorkKind.Chapter, 0.5m);
            extra.CountType = WorkCountType.Extra;
            extra.Title = "Side Story";

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(extra, true, false);

            allCriteria.OfType<SpecialChapterSearchCriteria>().Single().ChapterQueryTitles.Should().Contain("Series+Title Side+Story");
            allCriteria.OfType<SingleChapterSearchCriteria>().Single().ChapterNumber.Should().Be(0.5m);
        }

        [Test]
        public async Task chapter_search_should_send_label_number_of_renumbered_issue()
        {
            var chapter = GivenWork(1, WorkKind.Chapter, 24);
            chapter.NumberLabel = "23";

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.OfType<SingleChapterSearchCriteria>().Single().ChapterNumber.Should().Be(23);
        }

        [Test]
        public async Task volume_search_should_send_label_number_of_renumbered_volume()
        {
            var volume = GivenWork(1, WorkKind.Volume, 4);
            volume.NumberLabel = "3";

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(volume, true, false);

            allCriteria.OfType<VolumeSearchCriteria>().Single().VolumeNumber.Should().Be(3);
        }

        [Test]
        public async Task chapter_search_should_not_send_position_for_non_numeric_label()
        {
            var chapter = GivenWork(1, WorkKind.Chapter, 23);
            chapter.NumberLabel = "1.MU";
            chapter.Title = "Chapter Title";

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false);

            allCriteria.OfType<SingleChapterSearchCriteria>().Should().BeEmpty();
            allCriteria.OfType<SpecialChapterSearchCriteria>().Single().ChapterQueryTitles.Should().Contain("Series+Title Chapter+Title");
        }

        [Test]
        public async Task volume_search_for_sequential_should_search_non_numeric_label_by_title()
        {
            _series.Ordering = Order.Sequential;

            var volume = GivenWork(1, WorkKind.Volume, 3);
            var bonus = GivenWork(2, WorkKind.Chapter, 10.5m);
            bonus.NumberLabel = "Bonus";
            bonus.Title = "Bonus Story";
            var upcoming = GivenWork(3, WorkKind.Chapter, 11);
            upcoming.ReleaseDateUtc = DateTime.UtcNow.AddDays(7);
            GivenBinding(volume, bonus);
            GivenBinding(volume, upcoming);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<SequentialChapterSearchCriteria>().Should().BeEmpty();
            allCriteria.OfType<SpecialChapterSearchCriteria>().Single().ChapterQueryTitles.Should().Contain("Series+Title Bonus+Story");
        }

        [TestCase(Order.Hierarchical)]
        [TestCase(Order.Sequential)]
        public async Task volume_search_should_search_non_numeric_label_by_title(Order ordering)
        {
            _series.Ordering = ordering;

            var volume = GivenWork(1, WorkKind.Volume, 4);
            volume.NumberLabel = "Special";
            volume.Title = "Special Edition";

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<VolumeSearchCriteria>().Should().BeEmpty();
            allCriteria.OfType<SequentialVolumeSearchCriteria>().Should().BeEmpty();
            allCriteria.OfType<SpecialChapterSearchCriteria>().Single().ChapterQueryTitles.Should().Contain("Series+Title Special+Edition");
        }

        [Test]
        public async Task volume_search_should_search_fractional_label_by_title()
        {
            var volume = GivenWork(1, WorkKind.Volume, 3);
            volume.NumberLabel = "2.5";
            volume.Title = "Fanbook";

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<VolumeSearchCriteria>().Should().BeEmpty();
            allCriteria.OfType<SpecialChapterSearchCriteria>().Single().ChapterQueryTitles.Should().Contain("Series+Title Fanbook");
        }

        [Test]
        public async Task volume_search_with_non_numeric_label_should_still_search_its_chapters()
        {
            var volume = GivenWork(1, WorkKind.Volume, 4);
            volume.NumberLabel = "Special";
            var chapter = GivenWork(2, WorkKind.Chapter, 30);
            GivenBinding(volume, chapter);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<SingleChapterSearchCriteria>().Single().ChapterNumber.Should().Be(30);
        }

        [Test]
        public async Task sequential_volume_search_with_non_numeric_label_should_search_released_chapters_sequentially()
        {
            _series.Ordering = Order.Sequential;

            var volume = GivenWork(1, WorkKind.Volume, 4);
            volume.NumberLabel = "Special";
            volume.Title = "Special Edition";
            var released = GivenWork(2, WorkKind.Chapter, 30);
            var upcoming = GivenWork(3, WorkKind.Chapter, 31);
            upcoming.ReleaseDateUtc = DateTime.UtcNow.AddDays(7);
            GivenBinding(volume, released);
            GivenBinding(volume, upcoming);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<SpecialChapterSearchCriteria>().Single().ChapterQueryTitles.Should().Contain("Series+Title Special+Edition");
            allCriteria.OfType<SequentialChapterSearchCriteria>().Single().ChapterNumber.Should().Be(30);
            allCriteria.OfType<SingleChapterSearchCriteria>().Should().BeEmpty();
        }

        private Mock<IIndexer> GivenIndexers(DownloadProtocol second)
        {
            _mockIndexer.SetupGet(s => s.Protocol).Returns(DownloadProtocol.Usenet);

            var other = new Mock<IIndexer>();
            other.SetupGet(s => s.Definition).Returns(new IndexerDefinition { Id = 2 });
            other.SetupGet(s => s.SupportsSearch).Returns(true);
            other.SetupGet(s => s.Protocol).Returns(second);
            other.Setup(v => v.Fetch(It.IsAny<SequentialChapterSearchCriteria>())).ReturnsAsync(new List<Parser.Model.ReleaseInfo>());
            other.Setup(v => v.Fetch(It.IsAny<SingleChapterSearchCriteria>())).ReturnsAsync(new List<Parser.Model.ReleaseInfo>());
            other.Setup(v => v.Fetch(It.IsAny<SpecialChapterSearchCriteria>())).ReturnsAsync(new List<Parser.Model.ReleaseInfo>());
            other.Setup(v => v.Fetch(It.IsAny<SequentialVolumeSearchCriteria>())).ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            Mocker.GetMock<IIndexerFactory>()
                  .Setup(s => s.AutomaticSearchEnabled(true))
                  .Returns(new List<IIndexer> { _mockIndexer.Object, other.Object });

            return other;
        }

        [Test]
        public async Task title_search_should_search_usenet_indexers_by_title_only_with_a_single_page()
        {
            var torrent = GivenIndexers(DownloadProtocol.Torrent);
            var first = GivenWork(1, WorkKind.Chapter, 1);
            var second = GivenWork(2, WorkKind.Chapter, 2);

            var allCriteria = WatchForSearchCriteria();

            await Subject.TitleSearch(_series, new List<Work> { first, second }, true);

            var criteria = allCriteria.OfType<SpecialChapterSearchCriteria>().Single();
            criteria.SinglePage.Should().BeTrue();
            criteria.ChapterQueryTitles.Should().Equal("Series+Title");
            criteria.Works.Should().Equal(first, second);

            torrent.Verify(v => v.Fetch(It.IsAny<SpecialChapterSearchCriteria>()), Times.Never());
        }

        [Test]
        public async Task title_search_should_return_indexers_with_complete_results()
        {
            GivenIndexers(DownloadProtocol.Usenet);
            var first = GivenWork(1, WorkKind.Chapter, 1);
            var second = GivenWork(2, WorkKind.Chapter, 2);

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SpecialChapterSearchCriteria>()))
                .Callback<SpecialChapterSearchCriteria>(s => s.CompleteIndexerIds.TryAdd(1, true))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            var result = await Subject.TitleSearch(_series, new List<Work> { first, second }, true);

            result.CompleteIndexerIds.Should().BeEquivalentTo(new[] { 1 });
        }

        [Test]
        public async Task title_search_should_keep_only_releases_from_complete_indexers()
        {
            var other = GivenIndexers(DownloadProtocol.Usenet);
            var first = GivenWork(1, WorkKind.Chapter, 1);
            var second = GivenWork(2, WorkKind.Chapter, 2);

            var fromComplete = new Parser.Model.ReleaseInfo { Title = "complete", IndexerId = 1 };
            var fromIncomplete = new Parser.Model.ReleaseInfo { Title = "incomplete", IndexerId = 2 };

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SpecialChapterSearchCriteria>()))
                .Callback<SpecialChapterSearchCriteria>(s => s.CompleteIndexerIds.TryAdd(1, true))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo> { fromComplete });

            other.Setup(v => v.Fetch(It.IsAny<SpecialChapterSearchCriteria>()))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo> { fromIncomplete });

            var result = await Subject.TitleSearch(_series, new List<Work> { first, second }, true);

            result.Releases.Should().Equal(fromComplete);

            Mocker.GetMock<IMakeDownloadDecision>()
                .Verify(v => v.GetSearchDecision(It.IsAny<List<Parser.Model.ReleaseInfo>>(), It.IsAny<SearchCriteriaBase>()), Times.Never());
        }

        [Test]
        public async Task special_search_should_not_skip_complete_indexers()
        {
            _series.Ordering = Order.Sequential;
            var chapter = GivenWork(1, WorkKind.Chapter, 7);
            chapter.CountType = WorkCountType.Extra;
            chapter.Title = "Special Edition";

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false, new TitleSearchResult(new List<Parser.Model.ReleaseInfo>(), new HashSet<int> { 1 }));

            allCriteria.OfType<SpecialChapterSearchCriteria>().Should().ContainSingle();
        }

        [Test]
        public async Task work_search_should_skip_complete_indexers_and_use_their_title_releases()
        {
            _series.Ordering = Order.Sequential;
            var other = GivenIndexers(DownloadProtocol.Torrent);
            var chapter = GivenWork(1, WorkKind.Chapter, 7);
            var cached = new Parser.Model.ReleaseInfo { Title = "Series Title 007", IndexerId = 1 };

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(chapter, true, false, new TitleSearchResult(new List<Parser.Model.ReleaseInfo> { cached }, new HashSet<int> { 1 }));

            allCriteria.Should().BeEmpty();
            other.Verify(v => v.Fetch(It.IsAny<SequentialChapterSearchCriteria>()), Times.Once());

            Mocker.GetMock<IMakeDownloadDecision>()
                .Verify(v => v.GetSearchDecision(It.Is<List<Parser.Model.ReleaseInfo>>(r => r.Contains(cached)), It.Is<SearchCriteriaBase>(c => c is SequentialChapterSearchCriteria && c.Works.Single() == chapter)), Times.Once());
        }

        [Test]
        public async Task volume_search_for_sequential_should_probe_title_before_searching_chapters()
        {
            _series.Ordering = Order.Sequential;
            _mockIndexer.SetupGet(s => s.Protocol).Returns(DownloadProtocol.Usenet);

            var volume = GivenWork(1, WorkKind.Volume, 3);
            var first = GivenWork(2, WorkKind.Chapter, 10);
            var second = GivenWork(3, WorkKind.Chapter, 11);
            var upcoming = GivenWork(4, WorkKind.Chapter, 12);
            upcoming.ReleaseDateUtc = DateTime.UtcNow.AddDays(7);
            GivenBinding(volume, first);
            GivenBinding(volume, second);
            GivenBinding(volume, upcoming);

            var allCriteria = WatchForSearchCriteria();

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SpecialChapterSearchCriteria>()))
                .Callback<SpecialChapterSearchCriteria>(s =>
                {
                    allCriteria.Add(s);
                    s.CompleteIndexerIds.TryAdd(1, true);
                })
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<SpecialChapterSearchCriteria>().Single().SinglePage.Should().BeTrue();
            allCriteria.OfType<SequentialChapterSearchCriteria>().Should().BeEmpty();
        }

        [Test]
        public async Task volume_search_for_sequential_should_search_chapters_on_other_indexers_after_complete_probe()
        {
            _series.Ordering = Order.Sequential;
            var torrent = GivenIndexers(DownloadProtocol.Torrent);

            var volume = GivenWork(1, WorkKind.Volume, 3);
            var first = GivenWork(2, WorkKind.Chapter, 10);
            var second = GivenWork(3, WorkKind.Chapter, 11);
            var upcoming = GivenWork(4, WorkKind.Chapter, 12);
            upcoming.ReleaseDateUtc = DateTime.UtcNow.AddDays(7);
            GivenBinding(volume, first);
            GivenBinding(volume, second);
            GivenBinding(volume, upcoming);

            var allCriteria = WatchForSearchCriteria();

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<SpecialChapterSearchCriteria>()))
                .Callback<SpecialChapterSearchCriteria>(s => s.CompleteIndexerIds.TryAdd(1, true))
                .ReturnsAsync(new List<Parser.Model.ReleaseInfo>());

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<SequentialChapterSearchCriteria>().Should().BeEmpty();
            torrent.Verify(v => v.Fetch(It.IsAny<SpecialChapterSearchCriteria>()), Times.Never());
            torrent.Verify(v => v.Fetch(It.Is<SequentialChapterSearchCriteria>(c => c.Works.Contains(first))), Times.Once());
            torrent.Verify(v => v.Fetch(It.Is<SequentialChapterSearchCriteria>(c => c.Works.Contains(second))), Times.Once());
        }

        [Test]
        public async Task volume_search_for_sequential_should_search_chapters_on_incomplete_usenet_indexers()
        {
            _series.Ordering = Order.Sequential;
            _mockIndexer.SetupGet(s => s.Protocol).Returns(DownloadProtocol.Usenet);

            var volume = GivenWork(1, WorkKind.Volume, 3);
            var first = GivenWork(2, WorkKind.Chapter, 10);
            var second = GivenWork(3, WorkKind.Chapter, 11);
            var upcoming = GivenWork(4, WorkKind.Chapter, 12);
            upcoming.ReleaseDateUtc = DateTime.UtcNow.AddDays(7);
            GivenBinding(volume, first);
            GivenBinding(volume, second);
            GivenBinding(volume, upcoming);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<SpecialChapterSearchCriteria>().Should().ContainSingle();
            allCriteria.OfType<SequentialChapterSearchCriteria>().Should().HaveCount(2);
        }

        [Test]
        public async Task volume_search_for_sequential_should_not_probe_for_a_single_chapter()
        {
            _series.Ordering = Order.Sequential;
            _mockIndexer.SetupGet(s => s.Protocol).Returns(DownloadProtocol.Usenet);

            var volume = GivenWork(1, WorkKind.Volume, 3);
            var released = GivenWork(2, WorkKind.Chapter, 10);
            var upcoming = GivenWork(3, WorkKind.Chapter, 11);
            upcoming.ReleaseDateUtc = DateTime.UtcNow.AddDays(7);
            GivenBinding(volume, released);
            GivenBinding(volume, upcoming);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<SpecialChapterSearchCriteria>().Should().BeEmpty();
            allCriteria.OfType<SequentialChapterSearchCriteria>().Should().ContainSingle();
        }

        [Test]
        public async Task search_should_search_dated_work_without_number_by_release_date()
        {
            _series.Ordering = Order.Chronological;

            var work = GivenWork(1, WorkKind.Chapter, 0);
            work.Number = null;
            work.ReleaseDate = "2024-03-05";

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(work, true, false);

            allCriteria.Single().Should().BeOfType<ChronologicalChapterSearchCriteria>();
        }

        [Test]
        public async Task volume_search_should_search_dated_children_of_volume_without_number_by_release_date()
        {
            _series.Ordering = Order.Chronological;

            var volume = GivenWork(1, WorkKind.Volume, 0);
            volume.Number = null;
            var chapter = GivenWork(2, WorkKind.Chapter, 1);
            chapter.ReleaseDate = "2024-03-05";
            GivenBinding(volume, chapter);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.Single().As<ChronologicalChapterSearchCriteria>().ReleaseDate.Should().Be(new DateTime(2024, 3, 5));
        }

        [Test]
        public async Task volume_search_should_search_dated_volume_without_number_or_children_by_title()
        {
            _series.Ordering = Order.Chronological;

            var volume = GivenWork(1, WorkKind.Volume, 0);
            volume.Number = null;
            volume.ReleaseDate = "2024-03-05";

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.Single().Should().BeOfType<SpecialChapterSearchCriteria>();
        }

        [Test]
        public async Task volume_search_for_sequential_should_search_released_chapters_of_incomplete_volume_without_number()
        {
            _series.Ordering = Order.Sequential;

            var volume = GivenWork(1, WorkKind.Volume, 0);
            volume.Number = null;
            var released = GivenWork(2, WorkKind.Chapter, 10);
            var upcoming = GivenWork(3, WorkKind.Chapter, 11);
            upcoming.ReleaseDateUtc = DateTime.UtcNow.AddDays(7);
            GivenBinding(volume, released);
            GivenBinding(volume, upcoming);

            var allCriteria = WatchForSearchCriteria();

            await Subject.VolumeSearch(volume, false, true, true, false);

            allCriteria.OfType<SequentialVolumeSearchCriteria>().Should().BeEmpty();
            allCriteria.OfType<SpecialChapterSearchCriteria>().Single().ChapterQueryTitles.Should().Equal("Series+Title");
            allCriteria.OfType<SequentialChapterSearchCriteria>().Single().Works.Should().ContainSingle().Which.Should().Be(released);
        }

        [Test]
        public async Task search_should_reuse_title_search_for_work_without_number()
        {
            var work = GivenWork(1, WorkKind.Chapter, 0);
            work.Number = null;

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(work, true, false, new TitleSearchResult(new List<Parser.Model.ReleaseInfo>(), new HashSet<int> { 1 }));

            allCriteria.Should().BeEmpty();
        }

        [Test]
        public async Task search_should_not_return_duplicate_releases_for_work_without_number()
        {
            var work = GivenWork(1, WorkKind.Volume, 0);
            work.Number = null;
            WatchForSearchCriteria();

            Mocker.GetMock<IMakeDownloadDecision>()
                .Setup(s => s.GetSearchDecision(It.IsAny<List<Parser.Model.ReleaseInfo>>(), It.IsAny<SearchCriteriaBase>()))
                .Returns(new List<DownloadDecision>
                {
                    new DownloadDecision(new Parser.Model.RemoteWork { Release = new Parser.Model.ReleaseInfo { Guid = "a" } }),
                    new DownloadDecision(new Parser.Model.RemoteWork { Release = new Parser.Model.ReleaseInfo { Guid = "a" } })
                });

            var decisions = await Subject.WorkSearch(work, true, false);

            decisions.Should().ContainSingle();
        }

        [TestCase(WorkKind.Volume)]
        [TestCase(WorkKind.Chapter)]
        [TestCase(WorkKind.Unknown)]
        public async Task search_should_search_work_without_number_by_series_title(WorkKind kind)
        {
            var work = GivenWork(1, kind, 0);
            work.Number = null;

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(work, true, false);

            allCriteria.Should().ContainSingle();
            allCriteria.OfType<SpecialChapterSearchCriteria>().Single().ChapterQueryTitles.Should().Equal("Series+Title");
        }
    }
}
