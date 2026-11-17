using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class VolumeSearchServiceFixture : CoreTest<VolumeSearchService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Title", SelectedCollectionId = 5 };

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work>
                {
                    new() { Id = 10, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, InEdition = false },
                    new() { Id = 20, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, InEdition = true },
                    new() { Id = 30, SeriesId = 1, Kind = WorkKind.Volume, Number = 9, NumberLabel = "Special", InEdition = true },
                    new() { Id = 40, SeriesId = 1, Kind = WorkKind.Chapter, Number = 1, InEdition = true }
                },
                Collections = new List<WorkCollection> { new() { Id = 5, SeriesId = 1 }, new() { Id = 6, SeriesId = 1 } },
                Members = new List<WorkCollectionMember>
                {
                    new() { CollectionId = 6, WorkId = 10 },
                    new() { CollectionId = 5, WorkId = 20 },
                    new() { CollectionId = 5, WorkId = 30 }
                }
            };

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(_series.Id)).Returns(_series);
            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(_series.Id)).Returns(_seriesWorks);

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.VolumeSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            Mocker.GetMock<IProcessDownloadDecisions>()
                  .Setup(s => s.ProcessDecisions(It.IsAny<List<DownloadDecision>>()))
                  .ReturnsAsync(new ProcessedDecisions(new List<DownloadDecision>(), new List<DownloadDecision>(), new List<DownloadDecision>()));
        }

        private void VerifySearched(int volumeWorkId)
        {
            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.VolumeSearch(It.Is<Work>(w => w.Id == volumeWorkId), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.VolumeSearch(It.Is<Work>(w => w.Id != volumeWorkId), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_search_year_by_volume_number()
        {
            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.YearSearch(1, 2025, It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()))
                  .ReturnsAsync(new List<DownloadDecision>());

            Subject.Execute(new VolumeSearchCommand { SeriesId = 1, VolumeNumber = 2025 });

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.YearSearch(1, 2025, true, false, false), Times.Once());
            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.VolumeSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_search_labeled_volume_by_work_id()
        {
            Subject.Execute(new VolumeSearchCommand { SeriesId = 1, VolumeWorkId = 30 });

            VerifySearched(30);
        }

        [Test]
        public void should_search_selected_edition_volume_by_work_id()
        {
            Subject.Execute(new VolumeSearchCommand { SeriesId = 1, VolumeWorkId = 20 });

            VerifySearched(20);
        }

        [Test]
        public void should_not_search_work_that_is_not_a_volume()
        {
            Subject.Execute(new VolumeSearchCommand { SeriesId = 1, VolumeWorkId = 40 });

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.VolumeSearch(It.IsAny<Work>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }
    }
}
