using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Languages;
using NzbDrone.Core.SeriesStats;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Series;

namespace NzbDrone.Api.Test.Series
{
    [TestFixture]
    public class SeriesControllerVolumeFixture : TestBase<SeriesController>
    {
        private NzbDrone.Core.Comic.Series _series;
        private List<Work> _works;

        [SetUp]
        public void Setup()
        {
            _series = new NzbDrone.Core.Comic.Series { Id = 1, Title = "Title", Path = "/comics/Title", QualityProfileId = 1, Language = Language.English, Tags = new HashSet<int>() };

            _works = new List<Work>
            {
                new() { Id = 10, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, InEdition = false },
                new() { Id = 20, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, InEdition = true },
                new() { Id = 30, SeriesId = 1, Kind = WorkKind.Volume, Number = 2, NumberLabel = "Special", InEdition = true },
                new() { Id = 40, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, InEdition = true }
            };

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(_series);
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksBySeries(1)).Returns(_works);
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksBySeries(It.IsAny<List<int>>())).Returns(_works);
            Mocker.GetMock<IWorkService>().Setup(s => s.GetCollections(It.IsAny<List<int>>())).Returns(new List<WorkCollection>());
            Mocker.GetMock<IWorkService>().Setup(s => s.GetCollectionMembers(It.IsAny<List<int>>())).Returns(new List<WorkCollectionMember>());
            Mocker.GetMock<IAlternativeTitleService>().Setup(s => s.GetAllTitlesForSeries(1)).Returns(new List<AlternativeTitle>());
            Mocker.GetMock<ISeriesTranslationService>().Setup(s => s.GetTranslations(1)).Returns(new List<SeriesTranslation>());

            Mocker.GetMock<ISeriesStatisticsService>()
                  .Setup(s => s.SeriesStatistics(1, 1))
                  .Returns(new SeriesStatistics
                  {
                      SeriesId = 1,
                      VolumeStatistics = new List<VolumeStatistics>
                      {
                          new() { SeriesId = 1, WorkId = 20, TotalChapterCount = 2 },
                          new() { SeriesId = 1, WorkId = 30, TotalChapterCount = 3 },
                          new() { SeriesId = 1, WorkId = 40, TotalChapterCount = 4 }
                      }
                  });
        }

        [Test]
        public void should_attach_volume_statistics_by_work_id()
        {
            var resource = Subject.GetResourceByIdWithErrorHandler(1, null).Result.Should().BeOfType<Ok<SeriesResource>>().Subject.Value!;

            resource.Volumes.Select(v => v.WorkId).Should().BeEquivalentTo(new[] { 20, 30, 40 });
            resource.Volumes.ToDictionary(v => v.WorkId, v => v.Statistics!.TotalChapterCount)
                    .Should().BeEquivalentTo(new Dictionary<int, int> { { 20, 2 }, { 30, 3 }, { 40, 4 } });
            resource.Volumes.Single(v => v.WorkId == 30).NumberLabel.Should().Be("Special");
        }

        [Test]
        public void should_update_volume_monitored_by_work_id()
        {
            Subject.UpdateVolumeMonitored(1, new VolumeResource { WorkId = 40, VolumeNumber = 1, Monitored = true });

            Mocker.GetMock<IWorkService>().Verify(v => v.SetWorkMonitored(40, true, 1), Times.Once());
            Mocker.GetMock<IWorkService>().Verify(v => v.SetWorkMonitored(It.Is<int>(id => id != 40), It.IsAny<bool>(), It.IsAny<int?>()), Times.Never());
        }

        [Test]
        public void should_not_update_volume_monitored_by_volume_number()
        {
            Subject.UpdateVolumeMonitored(1, new VolumeResource { VolumeNumber = 1, Monitored = true }).Result.Should().BeOfType<NotFound>();

            Mocker.GetMock<IWorkService>().Verify(v => v.SetWorkMonitored(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<int?>()), Times.Never());
        }
    }
}
