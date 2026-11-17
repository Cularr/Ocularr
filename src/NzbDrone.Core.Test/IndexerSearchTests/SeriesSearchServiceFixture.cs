using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class SeriesSearchServiceFixture : CoreTest<SeriesSearchService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;

        [SetUp]
        public void Setup()
        {
            _series = new Series
            {
                Id = 1,
                Title = "Title",
                QualityProfile = new LazyLoaded<QualityProfile>(Builder<QualityProfile>.CreateNew().With(q => q.UpgradeAllowed = true).Build())
            };

            _seriesWorks = new SeriesWorks();

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<int>()))
                  .Returns(_series);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.VolumeSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<TitleSearchResult>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.TitleSearch(It.IsAny<Series>(), It.IsAny<List<Work>>(), It.IsAny<bool>()))
                  .ReturnsAsync(new TitleSearchResult(new List<ReleaseInfo>(), new HashSet<int>()));

            Mocker.GetMock<IProcessDownloadDecisions>()
                  .Setup(s => s.ProcessDecisions(It.IsAny<List<DownloadDecision>>()))
                  .ReturnsAsync(new ProcessedDecisions(new List<DownloadDecision>(), new List<DownloadDecision>(), new List<DownloadDecision>()));
        }

        private Work GivenWork(int id, WorkKind kind, decimal number, bool monitored)
        {
            var work = new Work
            {
                Id = id,
                SeriesId = _series.Id,
                Kind = kind,
                Number = number,
                Monitored = monitored,
                ReleaseDateUtc = DateTime.UtcNow.AddDays(-7)
            };

            _seriesWorks.Works.Add(work);

            return work;
        }

        private void GivenBinding(Work parent, Work child)
        {
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = parent.Id, ChildWorkId = child.Id });
        }

        [Test]
        public void should_only_include_monitored_volumes()
        {
            GivenWork(1, WorkKind.Volume, 1, false);
            var monitored = GivenWork(2, WorkKind.Volume, 2, true);

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.VolumeSearch(It.IsAny<Work>(), false, true, true, false), Times.Once());

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.VolumeSearch(It.Is<Work>(w => w.Id == monitored.Id), false, true, true, false), Times.Once());
        }

        [Test]
        public void should_only_search_missing_if_profile_does_not_allow_upgrades()
        {
            GivenWork(1, WorkKind.Volume, 1, false);
            GivenWork(2, WorkKind.Volume, 2, true);

            _series.QualityProfile.Value.UpgradeAllowed = false;

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.VolumeSearch(It.IsAny<Work>(), true, true, true, false), Times.Once());
        }

        [Test]
        public void should_start_with_lower_volumes_first()
        {
            var volumeOrder = new List<int>();

            GivenWork(3, WorkKind.Volume, 3, true);
            GivenWork(1, WorkKind.Volume, 1, true);
            GivenWork(2, WorkKind.Volume, 2, true);

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.VolumeSearch(It.IsAny<Work>(), false, true, true, false))
                  .ReturnsAsync(new List<DownloadDecision>())
                  .Callback<Work, bool, bool, bool, bool>((volume, missingOnly, monitoredOnly, userInvokedSearch, interactiveSearch) => volumeOrder.Add(volume.Id));

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            volumeOrder.Should().Equal(1, 2, 3);
        }

        [Test]
        public void should_search_unbound_monitored_chapters_individually()
        {
            var volume = GivenWork(1, WorkKind.Volume, 1, true);
            var bound = GivenWork(2, WorkKind.Chapter, 1, true);
            var unbound = GivenWork(3, WorkKind.Chapter, 2, true);
            GivenWork(4, WorkKind.Chapter, 3, false);
            GivenBinding(volume, bound);

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(It.IsAny<Work>(), true, false, It.IsAny<TitleSearchResult>()), Times.Once());

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(unbound, true, false, It.IsAny<TitleSearchResult>()), Times.Once());
        }

        [Test]
        public void should_not_search_partial_chapters_in_series_search()
        {
            var volume = GivenWork(1, WorkKind.Volume, 1, false);
            var chapter = GivenWork(2, WorkKind.Chapter, 1, false);
            var partial = GivenWork(3, WorkKind.PartialChapter, 1.1m, true);
            GivenBinding(volume, chapter);
            GivenBinding(chapter, partial);

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<TitleSearchResult>()), Times.Never());
        }

        [Test]
        public void should_search_undated_chapters()
        {
            var chapter = GivenWork(1, WorkKind.Chapter, 1, true);
            chapter.ReleaseDateUtc = null;

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(chapter, true, false, It.IsAny<TitleSearchResult>()), Times.Once());
        }

        [Test]
        public void should_search_undated_chapters_for_chronological_series()
        {
            _series.Ordering = Order.Chronological;
            var undated = GivenWork(1, WorkKind.Chapter, 1, true);
            undated.ReleaseDateUtc = null;
            var dated = GivenWork(2, WorkKind.Chapter, 2, true);
            dated.ReleaseDate = "2024-01-01";

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(undated, true, false, It.IsAny<TitleSearchResult>()), Times.Once());

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(dated, true, false, It.IsAny<TitleSearchResult>()), Times.Once());
        }

        [Test]
        public void should_not_search_chapters_with_files()
        {
            var chapter = GivenWork(1, WorkKind.Chapter, 1, true);
            chapter.FileState = WorkFileState.Direct;

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<TitleSearchResult>()), Times.Never());
        }

        [Test]
        public void should_only_search_works_in_edition()
        {
            var volume = GivenWork(1, WorkKind.Volume, 1, true);
            var chapter = GivenWork(2, WorkKind.Chapter, 1, true);
            GivenWork(3, WorkKind.Volume, 1, true).InEdition = false;
            GivenWork(4, WorkKind.Chapter, 2, true).InEdition = false;

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.VolumeSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.VolumeSearch(It.Is<Work>(w => w.Id == volume.Id), false, true, true, false), Times.Once());

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<TitleSearchResult>()), Times.Once());

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(chapter, true, false, It.IsAny<TitleSearchResult>()), Times.Once());
        }

        [Test]
        public void should_probe_title_before_searching_several_chapters()
        {
            var first = GivenWork(1, WorkKind.Chapter, 1, true);
            var second = GivenWork(2, WorkKind.Chapter, 2, true);

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.TitleSearch(_series, It.Is<List<Work>>(l => l.Count == 2 && l.Contains(first) && l.Contains(second)), true), Times.Once());
        }

        [Test]
        public void should_not_probe_title_for_a_single_chapter()
        {
            GivenWork(1, WorkKind.Chapter, 1, true);

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.TitleSearch(It.IsAny<Series>(), It.IsAny<List<Work>>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_not_probe_title_for_chronological_series()
        {
            _series.Ordering = Order.Chronological;
            GivenWork(1, WorkKind.Chapter, 1, true);
            GivenWork(2, WorkKind.Chapter, 2, true);

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.TitleSearch(It.IsAny<Series>(), It.IsAny<List<Work>>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_pass_title_probe_to_every_chapter_search()
        {
            var first = GivenWork(1, WorkKind.Chapter, 1, true);
            var second = GivenWork(2, WorkKind.Chapter, 2, true);

            var titleSearch = new TitleSearchResult(new List<ReleaseInfo> { new ReleaseInfo() }, new HashSet<int> { 5 });

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.TitleSearch(It.IsAny<Series>(), It.IsAny<List<Work>>(), It.IsAny<bool>()))
                  .ReturnsAsync(titleSearch);

            Subject.Execute(new SeriesSearchCommand { SeriesId = _series.Id, Trigger = CommandTrigger.Manual });

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(first, true, false, titleSearch), Times.Once());

            Mocker.GetMock<ISearchForReleases>()
                .Verify(v => v.WorkSearch(second, true, false, titleSearch), Times.Once());

            Mocker.GetMock<IProcessDownloadDecisions>()
                .Verify(v => v.ProcessDecisions(It.IsAny<List<DownloadDecision>>()), Times.Exactly(2));
        }
    }
}
