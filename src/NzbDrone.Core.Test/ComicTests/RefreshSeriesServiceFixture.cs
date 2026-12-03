using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class RefreshSeriesServiceFixture : CoreTest<RefreshSeriesService>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"))
                                     .With(s => s.Status = SeriesStatusType.Ongoing)
                                     .With(s => s.Language = Language.English)
                                     .With(s => s.MainTitle = "Title1")
                                     .With(s => s.MainOverview = "Overview1")
                                     .Build();

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(_series.Id))
                  .Returns(_series);

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(It.IsAny<Guid>(), It.IsAny<Language>()))
                  .Callback<Guid, Language>((p, _) => { throw new SeriesNotFoundException(p); });

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(_series))
                .Returns(new AutoTaggingChanges());
        }

        private void GivenNewSeriesInfo(Series series)
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_series.ForeignSeriesId, Language.English))
                  .Returns(new SeriesInfo { Series = series });
        }

        [Test]
        public void should_keep_ordering_when_metadata_default_differs()
        {
            _series.Ordering = Order.Hierarchical;
            var newSeriesInfo = _series.JsonClone();
            newSeriesInfo.Ordering = Order.Sequential;
            GivenNewSeriesInfo(newSeriesInfo);

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.Is<Series>(s => s.Ordering == Order.Hierarchical), It.IsAny<bool>()));
            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.Is<Series>(s => s.Ordering != Order.Hierarchical), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_sync_external_links_when_series_refreshed()
        {
            var newSeriesInfo = _series.JsonClone();
            var externalLinks = new List<ExternalLink>
            {
                new ExternalLink { Name = "MyAnimeList", ExternalId = "12345", Url = "https://myanimelist.net/manga/12345" },
                new ExternalLink { Name = "AniList", ExternalId = "67890", Url = "https://anilist.co/manga/67890" }
            };

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_series.ForeignSeriesId, Language.English))
                  .Returns(new SeriesInfo { Series = newSeriesInfo, ExternalLinks = externalLinks });

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<ISeriesExternalLinkService>()
                .Verify(v => v.SyncExternalLinksForSeries(_series.Id, externalLinks), Times.Once());
        }

        [Test]
        public void should_sync_work_external_links_when_series_refreshed()
        {
            var remoteWorks = new List<Work> { new Work { ForeignWorkId = new Guid("00000000-0000-0000-0000-000000000010") } };
            var storedWorks = new List<Work> { new Work { Id = 7, ForeignWorkId = new Guid("00000000-0000-0000-0000-000000000010") } };

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_series.ForeignSeriesId, Language.English))
                  .Returns(new SeriesInfo { Series = _series.JsonClone(), Works = remoteWorks });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(_series.Id))
                  .Returns(storedWorks);

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<IWorkExternalLinkService>()
                  .Verify(v => v.SyncLinks(storedWorks, remoteWorks), Times.Once());
        }

        [Test]
        public void should_sync_tags_of_all_works_when_series_status_changes()
        {
            var newSeriesInfo = _series.JsonClone();
            newSeriesInfo.Status = SeriesStatusType.Completed;
            var works = new List<Work> { new Work { Id = 1 }, new Work { Id = 2 } };

            GivenNewSeriesInfo(newSeriesInfo);

            Mocker.GetMock<IRefreshWorkService>()
                  .Setup(s => s.RefreshWorks(It.IsAny<Series>(), It.IsAny<SeriesInfo>()))
                  .Returns(new List<Work>());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(_series.Id))
                  .Returns(works);

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<IComicTagService>()
                .Verify(v => v.SyncTags(It.Is<List<Work>>(l => l.Select(w => w.Id).SequenceEqual(new[] { 1, 2 }))), Times.Once());
        }

        [Test]
        public void should_sync_tags_of_all_works_when_series_type_changes()
        {
            var newSeriesInfo = _series.JsonClone();
            newSeriesInfo.SeriesType = _series.SeriesType == SeriesType.Magazine ? SeriesType.Manga : SeriesType.Magazine;
            var works = new List<Work> { new Work { Id = 1 } };

            GivenNewSeriesInfo(newSeriesInfo);

            Mocker.GetMock<IRefreshWorkService>()
                  .Setup(s => s.RefreshWorks(It.IsAny<Series>(), It.IsAny<SeriesInfo>()))
                  .Returns(new List<Work>());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(_series.Id))
                  .Returns(works);

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<IComicTagService>()
                .Verify(v => v.SyncTags(It.Is<List<Work>>(l => l.Select(w => w.Id).SequenceEqual(new[] { 1 }))), Times.Once());
        }

        [Test]
        public void should_keep_works_changed_outside_series_when_forcing_tag_update()
        {
            var newSeriesInfo = _series.JsonClone();
            newSeriesInfo.Status = SeriesStatusType.Completed;

            GivenNewSeriesInfo(newSeriesInfo);

            Mocker.GetMock<IRefreshWorkService>()
                  .Setup(s => s.RefreshWorks(It.IsAny<Series>(), It.IsAny<SeriesInfo>()))
                  .Returns(new List<Work> { new Work { Id = 2 }, new Work { Id = 3 } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(_series.Id))
                  .Returns(new List<Work> { new Work { Id = 1 }, new Work { Id = 2 } });

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<IComicTagService>()
                .Verify(v => v.SyncTags(It.Is<List<Work>>(l => l.Select(w => w.Id).OrderBy(id => id).SequenceEqual(new[] { 1, 2, 3 }))), Times.Once());
        }

        [Test]
        public void should_log_error_if_baka_id_not_found()
        {
            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.UpdateSeries(It.Is<Series>(s => s.Status == SeriesStatusType.Deleted), It.IsAny<bool>()), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_mark_as_deleted_if_baka_id_not_found()
        {
            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.UpdateSeries(It.Is<Series>(s => s.Status == SeriesStatusType.Deleted), It.IsAny<bool>()), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_remark_as_deleted_if_baka_id_not_found()
        {
            _series.Status = SeriesStatusType.Deleted;

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_update_if_baka_id_changed()
        {
            var newSeriesInfo = _series.JsonClone();
            newSeriesInfo.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002");

            GivenNewSeriesInfo(newSeriesInfo);

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.UpdateSeries(It.Is<Series>(s => s.ForeignSeriesId == newSeriesInfo.ForeignSeriesId), It.IsAny<bool>()));

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_store_alternate_titles_of_series()
        {
            var titles = new List<AlternativeTitle> { new AlternativeTitle("Shingeki no Kyojin", AlternativeTitleType.Romanized, Language.Japanese) };

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_series.ForeignSeriesId, Language.English))
                  .Returns(new SeriesInfo { Series = _series.JsonClone(), AlternativeTitles = titles });

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<IAlternativeTitleService>()
                .Verify(v => v.UpdateTitles(titles, It.Is<Series>(s => s.Id == _series.Id)), Times.Once());
        }

        [Test]
        public void should_keep_translations_and_original_title_when_metadata_has_no_translations()
        {
            _series.OriginalTitle = "Shingeki no Kyojin";
            _series.CleanOriginalTitle = "shingekinokyojin";

            var newSeriesInfo = _series.JsonClone();
            newSeriesInfo.OriginalTitle = null;
            newSeriesInfo.CleanOriginalTitle = null;

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_series.ForeignSeriesId, Language.English))
                  .Returns(new SeriesInfo { Series = newSeriesInfo, Translations = null });

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<ISeriesTranslationService>()
                .Verify(v => v.UpdateTranslations(It.IsAny<int>(), It.IsAny<List<SeriesTranslation>>()), Times.Never());

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.UpdateSeries(It.Is<Series>(s => s.OriginalTitle == "Shingeki no Kyojin" && s.CleanOriginalTitle == "shingekinokyojin"), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_update_translations_and_original_title_when_metadata_has_translations()
        {
            var newSeriesInfo = _series.JsonClone();
            newSeriesInfo.OriginalTitle = "Shingeki no Kyojin";
            newSeriesInfo.CleanOriginalTitle = "shingekinokyojin";

            var translations = new List<SeriesTranslation>
            {
                new SeriesTranslation { Language = Language.Japanese, Title = "Shingeki no Kyojin", CleanTitle = "shingekinokyojin" }
            };

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_series.ForeignSeriesId, Language.English))
                  .Returns(new SeriesInfo { Series = newSeriesInfo, Translations = translations });

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<ISeriesTranslationService>()
                .Verify(v => v.UpdateTranslations(_series.Id, translations), Times.Once());

            Mocker.GetMock<ISeriesService>()
                .Verify(v => v.UpdateSeries(It.Is<Series>(s => s.OriginalTitle == "Shingeki no Kyojin" && s.CleanOriginalTitle == "shingekinokyojin"), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_rescan_series_if_updating_fails()
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_series.ForeignSeriesId, Language.English))
                  .Throws(new IOException());

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<IDiskScanService>()
                  .Verify(v => v.Scan(_series), Times.Once());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_rescan_series_if_updating_fails_with_series_not_found()
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_series.ForeignSeriesId, Language.English))
                  .Throws(new SeriesNotFoundException(_series.ForeignSeriesId));

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            Mocker.GetMock<IDiskScanService>()
                  .Verify(v => v.Scan(_series), Times.Never());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_update_tags_on_refreshed_series_when_refreshing_all_series()
        {
            var staleSeries = Builder<Series>.CreateNew()
                                             .With(s => s.Id = _series.Id)
                                             .Build();

            GivenNewSeriesInfo(_series.JsonClone());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetAllSeries())
                  .Returns(new List<Series> { staleSeries });

            Mocker.GetMock<ICheckIfSeriesShouldBeRefreshed>()
                  .Setup(s => s.ShouldRefresh(It.IsAny<Series>()))
                  .Returns(true);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.UpdateAutoTaggingTags(It.IsAny<Series>()))
                  .Returns(true);

            Subject.Execute(new RefreshSeriesCommand());

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateAutoTaggingTags(_series), Times.Once());

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateAutoTaggingTags(staleSeries), Times.Never());

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(staleSeries, It.IsAny<bool>()), Times.Never());
        }
    }
}
