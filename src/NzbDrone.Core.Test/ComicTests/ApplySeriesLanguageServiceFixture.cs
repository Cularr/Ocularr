using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class ApplySeriesLanguageServiceFixture : CoreTest<ApplySeriesLanguageService>
    {
        private Series _series;
        private List<Work> _works;
        private List<Work> _changed;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Title = "Series Title")
                                     .With(s => s.MainTitle = "Series Title")
                                     .With(s => s.Overview = "Main overview")
                                     .With(s => s.MainOverview = "Main overview")
                                     .With(s => s.Language = Language.German)
                                     .Build();

            _works = Builder<Work>.CreateListOfSize(3).BuildList();
            _changed = _works.Take(1).ToList();

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(_series.Id)).Returns(_series);
            Mocker.GetMock<ISeriesTranslationService>().Setup(s => s.GetTranslations(_series.Id)).Returns(new List<SeriesTranslation>());
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksBySeries(_series.Id)).Returns(_works);
            Mocker.GetMock<IWorkTitleService>().Setup(s => s.UpdateTitles(It.IsAny<IEnumerable<int>>())).Returns(_changed);
        }

        private void GivenGermanTranslation()
        {
            Mocker.GetMock<ISeriesTranslationService>()
                  .Setup(s => s.GetTranslations(_series.Id))
                  .Returns(new List<SeriesTranslation> { new() { Language = Language.German, Title = "Series Title DE", Overview = "Deutsch" } });
        }

        [Test]
        public void should_apply_stored_translation_without_metadata_source()
        {
            GivenGermanTranslation();

            Subject.Execute(new ApplySeriesLanguageCommand(new List<int> { _series.Id }));

            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateSeries(It.Is<Series>(s => s.Title == "Series Title DE" && s.Overview == "Deutsch"), false), Times.Once());
            Mocker.GetMock<IProvideSeriesInfo>().VerifyNoOtherCalls();
            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.Is<SeriesUpdatedEvent>(e => e.Series.Title == "Series Title DE")), Times.Once());
        }

        [Test]
        public void should_pick_work_titles_of_the_series()
        {
            Subject.Execute(new ApplySeriesLanguageCommand(new List<int> { _series.Id }));

            Mocker.GetMock<IWorkTitleService>().Verify(v => v.UpdateTitles(It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(_works.Select(w => w.Id)))), Times.Once());
        }

        [Test]
        public void should_sync_tags_of_changed_works_when_series_title_is_unchanged()
        {
            Subject.Execute(new ApplySeriesLanguageCommand(new List<int> { _series.Id }));

            Mocker.GetMock<IComicTagService>().Verify(v => v.SyncTags(_changed), Times.Once());
        }

        [Test]
        public void should_sync_tags_of_all_works_when_series_title_changes()
        {
            GivenGermanTranslation();

            Subject.Execute(new ApplySeriesLanguageCommand(new List<int> { _series.Id }));

            Mocker.GetMock<IComicTagService>().Verify(v => v.SyncTags(It.Is<List<Work>>(l => l.Count == 3)), Times.Once());
        }

        [Test]
        public void should_load_each_series_when_it_is_applied()
        {
            Subject.Execute(new ApplySeriesLanguageCommand(new List<int> { _series.Id }));

            Mocker.GetMock<ISeriesService>().Verify(v => v.GetSeries(_series.Id), Times.Once());
            Mocker.GetMock<ISeriesService>().Verify(v => v.GetSeries(It.IsAny<IEnumerable<int>>()), Times.Never());
        }
    }
}
