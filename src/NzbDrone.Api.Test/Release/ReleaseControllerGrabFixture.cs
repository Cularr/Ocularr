using System.Collections.Generic;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Release;

namespace NzbDrone.Api.Test.Release
{
    [TestFixture]
    public class ReleaseControllerGrabFixture : TestBase<ReleaseController>
    {
        private NzbDrone.Core.Comic.Series _magazine;

        [SetUp]
        public void Setup()
        {
            _magazine = new NzbDrone.Core.Comic.Series { Id = 2 };

            var cacheManager = new CacheManager();
            Mocker.SetConstant<ICacheManager>(cacheManager);

            cacheManager.GetCache<RemoteWork>(typeof(ReleaseController), "remoteWorks").Set("1_guid", new RemoteWork
            {
                Release = new ReleaseInfo { Title = "WSTM 2016-20" },
                ParsedWorkInfo = new ParsedWorkInfo(),
                Series = _magazine,
                Works = new List<Work>()
            });

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(2)).Returns(_magazine);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWork(10))
                  .Returns(new Work { Id = 10, SeriesId = 1 });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { new() { Id = 10, SeriesId = 1 } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { new() { Id = 10, SeriesId = 2 } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(2))
                  .Returns(new List<Work> { new() { Id = 10, SeriesId = 2 } });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), It.IsAny<NzbDrone.Core.Comic.Series>()))
                  .Returns(new List<Work>());
        }

        private void VerifyGrabbedInMagazine()
        {
            Mocker.GetMock<IDownloadService>()
                  .Verify(v => v.DownloadReport(It.Is<RemoteWork>(r => r.Series.Id == 2 && r.Works.TrueForAll(w => w.SeriesId == 2)), It.IsAny<int?>()), Times.Once());
        }

        [Test]
        public async Task should_grab_overridden_works_in_the_chosen_series()
        {
            await Subject.DownloadRelease(new ReleaseGrabResource
            {
                Guid = "guid",
                IndexerId = 1,
                Override = new OverrideReleaseResource { SeriesId = 2, WorkIds = new List<int> { 10 }, Quality = new QualityModel(Quality.ScanLQ), Languages = new List<Language>() }
            });

            VerifyGrabbedInMagazine();
        }

        [Test]
        public async Task should_grab_searched_work_in_the_series_of_the_release()
        {
            await Subject.DownloadRelease(new ReleaseGrabResource
            {
                Guid = "guid",
                IndexerId = 1,
                SearchInfo = new SearchInfoResource { WorkId = 10 }
            });

            VerifyGrabbedInMagazine();
        }

        [Test]
        public async Task should_grab_searched_work_in_the_searched_series_when_release_has_none()
        {
            Mocker.Resolve<ICacheManager>().GetCache<RemoteWork>(typeof(ReleaseController), "remoteWorks").Set("1_unparsed", new RemoteWork
            {
                Release = new ReleaseInfo { Title = "WSTM unparsed" },
                ParsedWorkInfo = new ParsedWorkInfo(),
                Works = new List<Work>()
            });

            await Subject.DownloadRelease(new ReleaseGrabResource
            {
                Guid = "unparsed",
                IndexerId = 1,
                SearchInfo = new SearchInfoResource { SeriesId = 2, WorkId = 10 }
            });

            VerifyGrabbedInMagazine();
        }

        [Test]
        public async Task should_grab_searched_work_in_the_searched_series_when_release_matched_another()
        {
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(new NzbDrone.Core.Comic.Series { Id = 1 });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(1))
                  .Returns(new List<Work> { new() { Id = 10, SeriesId = 1 } });

            await Subject.DownloadRelease(new ReleaseGrabResource
            {
                Guid = "guid",
                IndexerId = 1,
                SearchInfo = new SearchInfoResource { SeriesId = 1, WorkId = 10 }
            });

            Mocker.GetMock<IDownloadService>()
                  .Verify(v => v.DownloadReport(It.Is<RemoteWork>(r => r.Series.Id == 1 && r.Works.TrueForAll(w => w.SeriesId == 1)), It.IsAny<int?>()), Times.Once());
        }
    }
}
