using System;
using System.Collections.Generic;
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
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class ReleaseSearchSpecialTitleFixture : CoreTest<ReleaseSearchService>
    {
        private Series _series;
        private Work _extra;
        private List<SpecialChapterSearchCriteria> _criteria;

        [SetUp]
        public void Setup()
        {
            var indexer = Mocker.GetMock<IIndexer>();
            indexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition { Id = 1 });
            indexer.SetupGet(s => s.SupportsSearch).Returns(true);

            _criteria = new List<SpecialChapterSearchCriteria>();
            indexer.Setup(v => v.Fetch(It.IsAny<SpecialChapterSearchCriteria>()))
                   .Callback<SpecialChapterSearchCriteria>(_criteria.Add)
                   .ReturnsAsync(new List<ReleaseInfo>());

            Mocker.GetMock<IIndexerFactory>().Setup(s => s.AutomaticSearchEnabled(true)).Returns(new List<IIndexer> { indexer.Object });
            Mocker.GetMock<IMakeDownloadDecision>()
                  .Setup(s => s.GetSearchDecision(It.IsAny<List<ReleaseInfo>>(), It.IsAny<SearchCriteriaBase>()))
                  .Returns(new List<DownloadDecision>());

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Id = 1)
                                     .With(s => s.Title = "Series Title")
                                     .With(s => s.Language = Language.English)
                                     .With(s => s.OriginalLanguage = Language.Japanese)
                                     .With(s => s.SelectedCollectionId = null)
                                     .With(s => s.Tags = new HashSet<int>())
                                     .Build();

            _extra = new Work
            {
                Id = 1,
                SeriesId = 1,
                Kind = WorkKind.Chapter,
                CountType = WorkCountType.Extra,
                NumberLabel = "Special",
                Monitored = true,
                Title = "Chapter Title",
                MainTitle = "Chapter Title",
                Titles = new List<WorkTitle>
                {
                    new() { Language = Language.English, Title = "Chapter Title" },
                    new() { Language = Language.German, Title = "Alternate Title DE" },
                    new() { Language = Language.Japanese, Title = "Alternate Title JP" }
                },
                ReleaseDateUtc = DateTime.UtcNow.AddDays(-7)
            };

            var seriesWorks = new SeriesWorks();
            seriesWorks.Works.Add(_extra);

            Mocker.GetMock<ISeriesService>().Setup(v => v.GetSeries(_series.Id)).Returns(_series);
            Mocker.GetMock<IWorkService>().Setup(v => v.GetSeriesWorks(It.IsAny<int>())).Returns(seriesWorks);
            Mocker.GetMock<IQualityProfileService>()
                  .Setup(s => s.GetAcceptableLanguages(It.IsAny<int>(), It.IsAny<Language>()))
                  .Returns(new List<Language> { Language.German });
            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.GetAllTitlesForSeries(It.IsAny<int>()))
                  .Returns(new List<AlternativeTitle>
                  {
                      new("Alternate Series Title", AlternativeTitleType.Romanized, Language.Japanese),
                      new("Alternate Series Title DE", AlternativeTitleType.Translation, Language.German)
                  });
        }

        [Test]
        public async Task should_pair_each_series_title_with_work_title_in_its_language()
        {
            await Subject.WorkSearch(_extra, true, false);

            _criteria.Should().ContainSingle().Which.ChapterQueryTitles.Should().BeEquivalentTo(
                "Series+Title Chapter+Title",
                "Alternate+Series+Title Chapter+Title",
                "Alternate+Series+Title Alternate+Title+JP",
                "Alternate+Series+Title+DE Chapter+Title",
                "Alternate+Series+Title+DE Alternate+Title+DE");
        }

        [Test]
        public async Task should_pair_work_titles_of_languages_sharing_the_series_title()
        {
            _series.Language = Language.German;
            _series.Title = "Series Title";
            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.GetAllTitlesForSeries(It.IsAny<int>()))
                  .Returns(new List<AlternativeTitle> { new("Series Title", AlternativeTitleType.Primary, Language.English) });

            await Subject.WorkSearch(_extra, true, false);

            _criteria.Should().ContainSingle().Which.ChapterQueryTitles.Should().BeEquivalentTo(
                "Series+Title Alternate+Title+DE",
                "Series+Title Chapter+Title");
        }

        [Test]
        public async Task should_search_for_title_in_series_language()
        {
            _series.Language = Language.Polish;
            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.GetAllTitlesForSeries(It.IsAny<int>()))
                  .Returns(new List<AlternativeTitle> { new("Alternate Series Title PL", AlternativeTitleType.Translation, Language.Polish) });

            await Subject.WorkSearch(_extra, true, false);

            _criteria.Should().ContainSingle().Which.SceneTitles.Should().Contain("Alternate Series Title PL");
        }

        [Test]
        public async Task should_not_search_for_abbreviations()
        {
            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.GetAllTitlesForSeries(It.IsAny<int>()))
                  .Returns(new List<AlternativeTitle>
                  {
                      new("Abbreviation JP", AlternativeTitleType.Abbreviation, Language.Japanese),
                      new("Abbreviation DE", AlternativeTitleType.Abbreviation, Language.German),
                      new("Alternate Series Title DE", AlternativeTitleType.Translation, Language.German)
                  });

            await Subject.WorkSearch(_extra, true, false);

            _criteria.Should().ContainSingle().Which.SceneTitles.Should().BeEquivalentTo("Series Title", "Alternate Series Title DE");
        }
    }
}
