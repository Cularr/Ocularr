using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class MapFixture : TestBase<ParsingService>
    {
        private Series _series;
        private List<Work> _chapters;
        private ParsedWorkInfo _parsedWorkInfo;
        private SingleChapterSearchCriteria _singleChapterSearchCriteria;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.FindSeriesIdsByCleanTitles(It.IsAny<List<string>>()))
                  .Returns(new List<int>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Series>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new List<Series>());

            _series = Builder<Series>.CreateNew()
                .With(s => s.Title = "30 Stone")
                .With(s => s.CleanTitle = "stone")
                .Build();

            _chapters = Builder<Work>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.Kind = WorkKind.Chapter)
                                        .With(e => e.Number = 1)
                                        .With(e => e.ReleaseDate = DateTime.Today.ToString(Work.RELEASE_DATE_FORMAT))
                                        .Build()
                                        .ToList();

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks { Works = _chapters });

            _parsedWorkInfo = new ParsedWorkInfo
            {
                SeriesTitle = _series.Title,
                SeriesTitleInfo = new SeriesTitleInfo(),
                VolumeNumbers = [1],
                ChapterNumbers = [1],
                Languages = [Language.English]
            };

            _singleChapterSearchCriteria = new SingleChapterSearchCriteria
            {
                Series = _series,
                ChapterNumber = _chapters.First().Number.Value,
                VolumeNumber = _chapters.First().VolumeNumber.Value,
                Works = _chapters
            };
        }

        private void GivenMatchBySeriesTitle()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Series> { _series });
        }

        private void GivenMatchByForeignSeriesId()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindByForeignSeriesId(It.IsAny<Guid>()))
                  .Returns(_series);
        }

        private void GivenParseResultSeriesDoesntMatchSearchCriteria()
        {
            _parsedWorkInfo.SeriesTitle = "Another Name";
        }

        private void GivenAlternativeTitleMatch(Series series)
        {
            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.FindSeriesIdsByCleanTitles(It.IsAny<List<string>>()))
                  .Returns(new List<int> { series.Id });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(series.Id))
                  .Returns(series);
        }

        [Test]
        public void should_lookup_series_by_name()
        {
            GivenMatchBySeriesTitle();

            Subject.Map(_parsedWorkInfo, _series.ForeignSeriesId);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_use_baka_id_when_series_title_lookup_fails()
        {
            GivenMatchByForeignSeriesId();

            Subject.Map(_parsedWorkInfo, _series.ForeignSeriesId);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByForeignSeriesId(It.IsAny<Guid>()), Times.Once());
        }

        [Test]
        public void should_use_alternative_title_series_when_alias_exists()
        {
            var aliasSeries = Builder<Series>.CreateNew().With(s => s.Id = 10).With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000010")).Build();
            GivenAlternativeTitleMatch(aliasSeries);

            var result = Subject.Map(_parsedWorkInfo, _series.ForeignSeriesId);

            result.Series.Should().Be(aliasSeries);
            result.SeriesMatchType.Should().Be(SeriesMatchType.Alias);
        }

        [Test]
        public void should_not_match_alias_shared_by_multiple_series()
        {
            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.FindSeriesIdsByCleanTitles(It.IsAny<List<string>>()))
                  .Returns(new List<int> { 10, 11 });

            var result = Subject.Map(_parsedWorkInfo, Guid.Empty, (SearchCriteriaBase)null);

            result.SeriesMatchType.Should().NotBe(SeriesMatchType.Alias);
        }

        [Test]
        public void should_prefer_exact_series_title_over_alias_of_another_series()
        {
            var aliasSeries = Builder<Series>.CreateNew().With(s => s.Id = 10).With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000010")).Build();
            GivenAlternativeTitleMatch(aliasSeries);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Series> { _series });

            var result = Subject.Map(_parsedWorkInfo, Guid.Empty, (SearchCriteriaBase)null);

            result.Series.Should().Be(_series);
            result.SeriesMatchType.Should().Be(SeriesMatchType.Title);
        }

        [Test]
        public void should_use_search_criteria_series_title()
        {
            GivenMatchBySeriesTitle();

            Subject.Map(_parsedWorkInfo, _series.ForeignSeriesId, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_FindByTitle_when_search_criteria_matching_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedWorkInfo, new Guid("00000000-0000-0000-0000-000000000010"), _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Once());
        }

        [Test]
        public void should_FindByTitle_using_year_when_FindByTitle_matching_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            _parsedWorkInfo.SeriesTitleInfo = new SeriesTitleInfo
            {
                Title = "Series Title 2017",
                TitleWithoutYear = "Series Title",
                Year = 2017
            };

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(_parsedWorkInfo.SeriesTitleInfo.TitleWithoutYear, _parsedWorkInfo.SeriesTitleInfo.Year))
                  .Returns(new List<Series> { _series });

            Subject.Map(_parsedWorkInfo, new Guid("00000000-0000-0000-0000-000000000010"), _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_FindByForeignSeriesId_when_search_criteria_and_FindByTitle_matching_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedWorkInfo, new Guid("00000000-0000-0000-0000-000000000010"), _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindByForeignSeriesId(It.IsAny<Guid>()), Times.Once());
        }

        [Test]
        public void should_reuse_series_works_from_search_criteria()
        {
            GivenAlternativeTitleMatch(_series);
            _singleChapterSearchCriteria.SeriesWorks = new SeriesWorks();

            var result = Subject.Map(_parsedWorkInfo, _series.ForeignSeriesId, _singleChapterSearchCriteria);

            result.SeriesWorks.Should().BeSameAs(_singleChapterSearchCriteria.SeriesWorks);
            Mocker.GetMock<IWorkService>().Verify(v => v.GetSeriesWorks(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_use_search_criteria_series_when_alias_is_found()
        {
            GivenAlternativeTitleMatch(_series);

            var result = Subject.Map(_parsedWorkInfo, _series.ForeignSeriesId, _singleChapterSearchCriteria);

            result.Series.Should().Be(_singleChapterSearchCriteria.Series);
            result.SeriesMatchType.Should().Be(SeriesMatchType.Alias);
        }

        [Test]
        public void should_use_bakaid_match_from_search_criteria_when_title_match_fails()
        {
            GivenParseResultSeriesDoesntMatchSearchCriteria();

            Subject.Map(_parsedWorkInfo, _series.ForeignSeriesId, _singleChapterSearchCriteria);

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.FindAllByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_match_alias_without_year()
        {
            var alias = "Series Alias";

            _parsedWorkInfo.SeriesTitle = $"{alias} {_series.Year}";
            _parsedWorkInfo.SeriesTitleInfo.TitleWithoutYear = alias;
            _parsedWorkInfo.SeriesTitleInfo.Year = _series.Year;

            Mocker.GetMock<IAlternativeTitleService>()
                .Setup(s => s.FindSeriesIdsByCleanTitles(It.Is<List<string>>(l => l.Single() == alias.CleanSeriesTitle())))
                .Returns(new List<int> { _series.Id });

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.GetSeries(_series.Id))
                .Returns(_series);

            var result = Subject.Map(_parsedWorkInfo, _series.ForeignSeriesId, (SearchCriteriaBase)null);

            result.Series.Should().Be(_series);
            result.SeriesMatchType.Should().Be(SeriesMatchType.Alias);
        }

        [Test]
        public void should_not_use_baka_id_matching_when_alias_without_year_is_found_with_wrong_year()
        {
            var alias = "Series Alias";

            _parsedWorkInfo.SeriesTitle = $"{alias} {_series.Year}";
            _parsedWorkInfo.SeriesTitleInfo.TitleWithoutYear = alias;
            _parsedWorkInfo.SeriesTitleInfo.Year = _series.Year + 1;

            var result = Subject.Map(_parsedWorkInfo, Guid.Empty, (SearchCriteriaBase)null);

            result.Series.Should().BeNull();

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.FindByForeignSeriesId(It.IsAny<Guid>()), Times.Never());
        }

        [Test]
        public void should_use_year_when_looking_up_by_all_titles_in_release_title()
        {
            var alias = "Series Alias";
            var title = "Series Title";

            _parsedWorkInfo.SeriesTitle = $"Series Title AKA Series Alias {_series.Year}";
            _parsedWorkInfo.SeriesTitleInfo.AllTitles = [
                title,
                alias
            ];
            _parsedWorkInfo.SeriesTitleInfo.Year = _series.Year;

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.FindAllByTitle(title, _series.Year))
                .Returns(new List<Series> { _series });

            var result = Subject.Map(_parsedWorkInfo, Guid.Empty, (SearchCriteriaBase)null);

            result.Series.Should().Be(_series);
        }

        [Test]
        public void should_use_title_with_year_when_looking_up_by_all_titles_in_release_title()
        {
            var alias = "Series Alias";
            var title = "Series Title";

            _parsedWorkInfo.SeriesTitle = $"Series Title AKA Series Alias {_series.Year}";
            _parsedWorkInfo.SeriesTitleInfo.AllTitles = [
                title,
                alias
            ];
            _parsedWorkInfo.SeriesTitleInfo.Year = _series.Year;

            Mocker.GetMock<ISeriesService>()
                .Setup(s => s.FindAllByTitle($"{title} {_series.Year}"))
                .Returns(new List<Series> { _series });

            var result = Subject.Map(_parsedWorkInfo, Guid.Empty, (SearchCriteriaBase)null);

            result.Series.Should().Be(_series);
        }

        [Test]
        public void should_report_ambiguous_series_when_title_matches_multiple_series()
        {
            var otherSeries = Builder<Series>.CreateNew()
                                             .With(s => s.Id = 2)
                                             .Build();

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Series> { _series, otherSeries });

            var result = Subject.Map(_parsedWorkInfo, Guid.Empty, (SearchCriteriaBase)null);

            result.Series.Should().BeNull();
            result.AmbiguousSeries.Should().BeEquivalentTo(new[] { _series, otherSeries });
        }

        [Test]
        public void should_match_by_id_when_title_matches_multiple_series()
        {
            var otherSeries = Builder<Series>.CreateNew()
                                             .With(s => s.Id = 2)
                                             .Build();

            _series.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000081189");

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Series> { _series, otherSeries });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindByForeignSeriesId(_series.ForeignSeriesId))
                  .Returns(_series);

            var result = Subject.Map(_parsedWorkInfo, _series.ForeignSeriesId, (SearchCriteriaBase)null);

            result.Series.Should().Be(_series);
            result.SeriesMatchType.Should().Be(SeriesMatchType.Id);
        }

        [Test]
        public void should_flag_colored_special_chapter_title()
        {
            var special = Builder<Work>.CreateNew()
                                       .With(e => e.Kind = WorkKind.Chapter)
                                       .With(e => e.Number = 0)
                                       .With(e => e.NumberLabel = null)
                                       .Build();

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.FindWorkByTitle(_series.Id, It.IsAny<string>()))
                  .Returns(special);

            var result = Subject.ParseSpecialChapterTitle(_parsedWorkInfo, "30 Stone Special (Full Color)", _series);

            result.ColoredEdition.Should().BeTrue();
        }

        [Test]
        public void should_keep_title_matched_work_without_number()
        {
            var special = new Work { Id = 7, Kind = WorkKind.Chapter, Title = "Origins" };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.FindWorkByTitle(_series.Id, It.IsAny<string>()))
                  .Returns(special);

            var result = Subject.ParseSpecialChapterTitle(_parsedWorkInfo, "Series Title Origins", _series);

            result.WorkId.Should().Be(7);
            result.ReleaseType.Should().Be(ReleaseType.SingleChapter);
        }

        [Test]
        public void should_keep_chapter_part_of_title_matched_work_without_number()
        {
            var special = new Work { Id = 7, Kind = WorkKind.Chapter, Title = "Origins" };
            _parsedWorkInfo.IsChapterPart = true;
            _parsedWorkInfo.ChapterPart = 2;
            _parsedWorkInfo.ChapterPartTotal = 2;

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.FindWorkByTitle(_series.Id, It.IsAny<string>()))
                  .Returns(special);

            var result = Subject.ParseSpecialChapterTitle(_parsedWorkInfo, "Series Title Part 2 of 2 - Origins", _series);

            result.ChapterPartNumber.Should().Be(2);
            result.ChapterPartTotal.Should().Be(2);
        }

        [Test]
        public void should_use_label_number_of_title_matched_special()
        {
            var special = new Work { Kind = WorkKind.Chapter, Number = 24, NumberLabel = "23" };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.FindWorkByTitle(_series.Id, It.IsAny<string>()))
                  .Returns(special);

            Subject.ParseSpecialChapterTitle(_parsedWorkInfo, "Series Title Special", _series).ChapterNumbers.Should().Equal(23m);
        }

        [Test]
        public void should_carry_label_of_title_matched_special_with_non_numeric_label()
        {
            var special = new Work { Kind = WorkKind.Chapter, Number = 5.5m, NumberLabel = "Bonus" };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.FindWorkByTitle(_series.Id, It.IsAny<string>()))
                  .Returns(special);

            var result = Subject.ParseSpecialChapterTitle(_parsedWorkInfo, "Series Title Special", _series);

            result.IssueLabel.Should().Be("Bonus");
            result.ChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_keep_title_matched_volume_with_non_numeric_label_a_volume()
        {
            var special = new Work { Kind = WorkKind.Volume, Number = 5, NumberLabel = "Bonus" };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.FindWorkByTitle(_series.Id, It.IsAny<string>()))
                  .Returns(special);

            var result = Subject.ParseSpecialChapterTitle(_parsedWorkInfo, "Series Title Special", _series);

            result.IssueLabel.Should().Be("Bonus");
            result.FullVolume.Should().BeTrue();
            result.ReleaseType.Should().Be(ReleaseType.VolumePack);
        }

        [Test]
        public void should_carry_fractional_label_of_title_matched_volume()
        {
            var special = new Work { Kind = WorkKind.Volume, Number = 3, NumberLabel = "2.5" };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.FindWorkByTitle(_series.Id, It.IsAny<string>()))
                  .Returns(special);

            var result = Subject.ParseSpecialChapterTitle(_parsedWorkInfo, "Series Title Special", _series);

            result.IssueLabel.Should().Be("2.5");
            result.VolumeNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeTrue();
        }

        [Test]
        public void should_flag_collected_special_title()
        {
            var special = new Work { Kind = WorkKind.Volume, Number = 5, NumberLabel = "Bonus" };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.FindWorkByTitle(_series.Id, It.IsAny<string>()))
                  .Returns(special);

            Subject.ParseSpecialChapterTitle(_parsedWorkInfo, "Series Title Special Omnibus", _series).CollectedEdition.Should().BeTrue();
        }

        [Test]
        public void should_load_series_works_when_mapping_known_work_ids()
        {
            var seriesWorks = new SeriesWorks();

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(seriesWorks);

            Subject.Map(_parsedWorkInfo, _series.Id, _chapters.Select(c => c.Id)).SeriesWorks.Should().BeSameAs(seriesWorks);
        }

        [Test]
        public void should_take_known_works_from_the_series_they_were_grabbed_in()
        {
            var shared = new Work { Id = _chapters.First().Id, SeriesId = _series.Id, VolumeNumber = 2016 };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(_series.Id, It.Is<IEnumerable<int>>(ids => ids.Single() == shared.Id)))
                  .Returns(new List<Work> { shared });

            Subject.Map(_parsedWorkInfo, _series.Id, new[] { shared.Id }).Works.Should().Equal(shared);

            Mocker.GetMock<IWorkService>().Verify(v => v.GetWorks(It.IsAny<IEnumerable<int>>()), Times.Never());
        }
    }
}
