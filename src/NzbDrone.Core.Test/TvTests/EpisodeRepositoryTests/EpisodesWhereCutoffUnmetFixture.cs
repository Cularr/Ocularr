using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TvTests.ChapterRepositoryTests
{
    [TestFixture]
    public class ChaptersWhereCutoffUnmetFixture : DbTest<ChapterRepository, Chapter>
    {
        private Series _monitoredSeries;
        private Series _unmonitoredSeries;
        private PagingSpec<Chapter> _pagingSpec;
        private List<QualitiesBelowCutoff> _qualitiesBelowCutoff;
        private List<Chapter> _unreleasedChapters;

        [SetUp]
        public void Setup()
        {
            var profile = new QualityProfile
            {
                Id = 1,
                Cutoff = Quality.WEBDL480p.Id,
                Items = new List<QualityProfileQualityItem>
                {
                    new QualityProfileQualityItem { Allowed = true, Quality = Quality.SDTV },
                    new QualityProfileQualityItem { Allowed = true, Quality = Quality.WEBDL480p },
                    new QualityProfileQualityItem { Allowed = true, Quality = Quality.RAWHD }
                }
            };

            _monitoredSeries = Builder<Series>.CreateNew()
                                              .With(s => s.TvRageId = RandomNumber)
                                              .With(s => s.Runtime = 30)
                                              .With(s => s.Monitored = true)
                                              .With(s => s.TitleSlug = "Title3")
                                              .With(s => s.QualityProfileId = profile.Id)
                                              .With(s => s.Tags = new HashSet<int> { 10, 20 })
                                              .BuildNew();

            _unmonitoredSeries = Builder<Series>.CreateNew()
                                                .With(s => s.BakaId = RandomNumber)
                                                .With(s => s.Runtime = 30)
                                                .With(s => s.Monitored = false)
                                                .With(s => s.TitleSlug = "Title2")
                                                .With(s => s.QualityProfileId = profile.Id)
                                                .With(s => s.Tags = new HashSet<int> { 30 })
                                                .BuildNew();

            _monitoredSeries.Id = Db.Insert(_monitoredSeries).Id;
            _unmonitoredSeries.Id = Db.Insert(_unmonitoredSeries).Id;

            _pagingSpec = new PagingSpec<Chapter>
                              {
                                  Page = 1,
                                  PageSize = 10,
                                  SortKey = "ReleaseDate",
                                  SortDirection = SortDirection.Ascending
                              };

            _qualitiesBelowCutoff = new List<QualitiesBelowCutoff>
                                    {
                                        new QualitiesBelowCutoff(profile.Id, new[] { Quality.SDTV.Id })
                                    };

            var qualityMetLanguageUnmet = new ChapterFile { RelativePath = "a", Quality = new QualityModel { Quality = Quality.WEBDL480p }, Languages = new List<Language> { Language.English } };
            var qualityMetLanguageMet = new ChapterFile { RelativePath = "b", Quality = new QualityModel { Quality = Quality.WEBDL480p }, Languages = new List<Language> { Language.Spanish } };
            var qualityMetLanguageExceed = new ChapterFile { RelativePath = "c", Quality = new QualityModel { Quality = Quality.WEBDL480p }, Languages = new List<Language> { Language.French } };
            var qualityUnmetLanguageUnmet = new ChapterFile { RelativePath = "d", Quality = new QualityModel { Quality = Quality.SDTV }, Languages = new List<Language> { Language.English } };
            var qualityUnmetLanguageMet = new ChapterFile { RelativePath = "e", Quality = new QualityModel { Quality = Quality.SDTV }, Languages = new List<Language> { Language.Spanish } };
            var qualityUnmetLanguageExceed = new ChapterFile { RelativePath = "f", Quality = new QualityModel { Quality = Quality.SDTV }, Languages = new List<Language> { Language.French } };
            var qualityRawHDLanguageUnmet = new ChapterFile { RelativePath = "g", Quality = new QualityModel { Quality = Quality.RAWHD }, Languages = new List<Language> { Language.English } };
            var qualityRawHDLanguageMet = new ChapterFile { RelativePath = "h", Quality = new QualityModel { Quality = Quality.RAWHD }, Languages = new List<Language> { Language.Spanish } };
            var qualityRawHDLanguageExceed = new ChapterFile { RelativePath = "i", Quality = new QualityModel { Quality = Quality.RAWHD }, Languages = new List<Language> { Language.French } };

            var fileRepository = Mocker.Resolve<MediaFileRepository>();

            qualityMetLanguageUnmet = fileRepository.Insert(qualityMetLanguageUnmet);
            qualityMetLanguageMet = fileRepository.Insert(qualityMetLanguageMet);
            qualityMetLanguageExceed = fileRepository.Insert(qualityMetLanguageExceed);
            qualityUnmetLanguageUnmet = fileRepository.Insert(qualityUnmetLanguageUnmet);
            qualityUnmetLanguageMet = fileRepository.Insert(qualityUnmetLanguageMet);
            qualityUnmetLanguageExceed = fileRepository.Insert(qualityUnmetLanguageExceed);
            qualityRawHDLanguageUnmet = fileRepository.Insert(qualityRawHDLanguageUnmet);
            qualityRawHDLanguageMet = fileRepository.Insert(qualityRawHDLanguageMet);
            qualityRawHDLanguageExceed = fileRepository.Insert(qualityRawHDLanguageExceed);

            var monitoredSeriesChapters = Builder<Chapter>.CreateListOfSize(4)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.SeriesId = _monitoredSeries.Id)
                                           .With(e => e.ReleaseDateUtc = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .With(e => e.ChapterFileId = qualityUnmetLanguageUnmet.Id)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .With(e => e.ChapterFileId = qualityMetLanguageMet.Id)
                                           .TheNext(1)
                                           .With(e => e.ChapterFileId = qualityRawHDLanguageExceed.Id)
                                           .TheLast(1)
                                           .With(e => e.VolumeNumber = 0)
                                           .Build();

            var unmonitoredSeriesChapters = Builder<Chapter>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.SeriesId = _unmonitoredSeries.Id)
                                           .With(e => e.ReleaseDateUtc = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .With(e => e.ChapterFileId = qualityRawHDLanguageUnmet.Id)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .With(e => e.ChapterFileId = qualityMetLanguageMet.Id)
                                           .TheLast(1)
                                           .With(e => e.VolumeNumber = 0)
                                           .Build();

            _unreleasedChapters             = Builder<Chapter>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.SeriesId = _monitoredSeries.Id)
                                           .With(e => e.ReleaseDateUtc = DateTime.Now.AddDays(5))
                                           .With(e => e.Monitored = true)
                                           .With(e => e.ChapterFileId = qualityUnmetLanguageUnmet.Id)
                                           .Build()
                                           .ToList();

            Db.InsertMany(monitoredSeriesChapters);
            Db.InsertMany(unmonitoredSeriesChapters);
        }

        private void GivenMonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == true && e.Series.Monitored == true);
        }

        private void GivenUnmonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == false || e.Series.Monitored == false);
        }

        [Test]
        public void should_include_chapters_where_cutoff_has_not_be_met()
        {
            GivenMonitoredFilterExpression();

            var spec = Subject.ChaptersWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(1);
            spec.Records.Should().OnlyContain(e => e.ChapterFile.Value.Quality.Quality == Quality.SDTV);
        }

        [Test]
        public void should_only_contain_monitored_chapters()
        {
            GivenMonitoredFilterExpression();

            var spec = Subject.ChaptersWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(1);
            spec.Records.Should().OnlyContain(e => e.Monitored);
        }

        [Test]
        public void should_only_contain_chapter_with_monitored_series()
        {
            GivenMonitoredFilterExpression();

            var spec = Subject.ChaptersWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(1);
            spec.Records.Should().OnlyContain(e => e.Series.Monitored);
        }

        [Test]
        public void should_contain_unreleased_chapters_if_file_does_not_meet_cutoff()
        {
            Db.InsertMany(_unreleasedChapters);

            GivenMonitoredFilterExpression();

            var spec = Subject.ChaptersWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(2);
            spec.Records.Should().OnlyContain(e => e.Series.Monitored);
        }

        [Test]
        public void should_filter_cutoff_unmet_by_series_tags()
        {
            GivenMonitoredFilterExpression();

            var result = Subject.ChaptersWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false, new HashSet<int> { 10 });

            result.Records.Should().NotBeEmpty();
            result.Records.Should().OnlyContain(e => e.SeriesId == _monitoredSeries.Id);
        }

        [Test]
        public void should_filter_cutoff_unmet_by_quality()
        {
            GivenMonitoredFilterExpression();

            var result = Subject.ChaptersWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false, null, new List<int> { Quality.SDTV.Id });

            result.Records.Should().NotBeEmpty();
            result.Records.Should().OnlyContain(e => e.ChapterFile.Value.Quality.Quality == Quality.SDTV);
        }

        [Test]
        public void should_ignore_empty_filter_arrays()
        {
            GivenMonitoredFilterExpression();

            var withEmpty = Subject.ChaptersWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false, new HashSet<int>(), new List<int>());

            var freshSpec = new PagingSpec<Chapter>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "ReleaseDate",
                SortDirection = SortDirection.Ascending
            };
            freshSpec.FilterExpressions.Add(e => e.Monitored == true && e.Series.Monitored == true);
            var withNull = Subject.ChaptersWhereCutoffUnmet(freshSpec, _qualitiesBelowCutoff, false, null, null);

            withEmpty.TotalRecords.Should().Be(withNull.TotalRecords);
        }
    }
}
