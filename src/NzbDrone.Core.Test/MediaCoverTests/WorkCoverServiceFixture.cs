using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaCoverTests
{
    [TestFixture]
    public class WorkCoverServiceFixture : CoreTest<WorkCoverService>
    {
        private const string CoverUrl = "https://images.example/volumes/1.jpg";

        private Series _series;
        private Work _volume;
        private string _folder;
        private string _coverPath;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IAppFolderInfo>(new AppFolderInfo(Mocker.Resolve<IStartupContext>()));

            _series = new Series { Id = 2, Title = "Series Title" };
            _volume = GivenWork(5, WorkKind.Volume, CoverUrl);
            _folder = Path.Combine(Mocker.Resolve<IAppFolderInfo>().GetMediaCoverPath(), "works", "5");
            _coverPath = Path.Combine(_folder, CoverUrl.SHA256Hash()[..20] + ".jpg");

            GivenWorks(_volume);

            Mocker.GetMock<ICoverDownloader>()
                  .Setup(s => s.Download(It.IsAny<MediaCover.MediaCover>(), It.IsAny<string>(), It.IsAny<object>()))
                  .Returns(true);
        }

        private static Work GivenWork(int id, WorkKind kind, string url)
        {
            var work = new Work { Id = id, SeriesId = 2, Kind = kind };

            if (url != null)
            {
                work.Images.Add(new MediaCover.MediaCover(MediaCoverTypes.Poster, url));
            }

            return work;
        }

        private void GivenWorks(params Work[] works)
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(2))
                  .Returns(works.ToList());
        }

        private void GivenCached()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_coverPath))
                  .Returns(true);
        }

        private void Refresh(params Work[] removed)
        {
            Subject.HandleAsync(new WorkInfoRefreshedEvent(_series, new List<Work>(), new List<Work>(), removed.ToList()));
        }

        [Test]
        public void should_download_missing_volume_cover_and_keep_500px_copy()
        {
            Refresh();

            Mocker.GetMock<ICoverDownloader>()
                  .Verify(v => v.Download(It.Is<MediaCover.MediaCover>(c => c.RemoteUrl == CoverUrl), _coverPath + ".download", _volume), Times.Once());

            Mocker.GetMock<ICoverDownloader>()
                  .Verify(v => v.Resize(_coverPath + ".download", _coverPath, 500), Times.Once());
        }

        [Test]
        public void should_publish_works_with_downloaded_covers()
        {
            Refresh();

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<WorkCoversUpdatedEvent>(e => e.Series == _series && e.Works.Single() == _volume)), Times.Once());
        }

        [Test]
        public void should_not_publish_when_no_cover_was_downloaded()
        {
            GivenCached();

            Refresh();

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<WorkCoversUpdatedEvent>()), Times.Never());
        }

        [Test]
        public void should_not_download_cached_cover()
        {
            GivenCached();

            Refresh();

            Mocker.GetMock<ICoverDownloader>()
                  .Verify(v => v.Download(It.IsAny<MediaCover.MediaCover>(), It.IsAny<string>(), It.IsAny<object>()), Times.Never());
        }

        [Test]
        public void should_delete_cover_of_previous_url()
        {
            var oldCover = Path.Combine(_folder, "0123456789abcdef0123.jpg");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_folder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(_folder, false))
                  .Returns(new[] { oldCover, _coverPath });

            GivenCached();

            Refresh();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(oldCover), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(_coverPath), Times.Never());
        }

        private string GivenPreviousCover(int workId = 5)
        {
            var folder = Path.Combine(Mocker.Resolve<IAppFolderInfo>().GetMediaCoverPath(), "works", workId.ToString());
            var oldCover = Path.Combine(folder, "0123456789abcdef0123.jpg");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(folder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(folder, false))
                  .Returns(new[] { oldCover });

            return oldCover;
        }

        [Test]
        public void should_delete_previous_cover_after_new_cover_was_downloaded()
        {
            var oldCover = GivenPreviousCover();

            Refresh();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(oldCover), Times.Once());
        }

        [Test]
        public void should_keep_previous_cover_when_new_cover_fails()
        {
            var oldCover = GivenPreviousCover();

            Mocker.GetMock<ICoverDownloader>()
                  .Setup(s => s.Download(It.IsAny<MediaCover.MediaCover>(), It.IsAny<string>(), It.IsAny<object>()))
                  .Throws(new WebException("timeout"));

            Refresh();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(oldCover), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_publish_work_when_its_cover_was_removed()
        {
            var work = GivenWork(7, WorkKind.Volume, null);
            var oldCover = GivenPreviousCover(7);
            GivenWorks(work);

            Refresh();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(oldCover), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<WorkCoversUpdatedEvent>(e => e.Works.Single() == work)), Times.Once());
        }

        [Test]
        public void should_not_delete_download_in_progress()
        {
            var oldCover = Path.Combine(_folder, "0123456789abcdef0123.jpg");
            var partial = _coverPath + ".download.part";

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_folder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(_folder, false))
                  .Returns(new[] { oldCover, partial });

            GivenCached();

            Refresh();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(oldCover), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(partial), Times.Never());
        }

        [Test]
        public void should_not_resize_when_download_is_not_an_image()
        {
            Mocker.GetMock<ICoverDownloader>()
                  .Setup(s => s.Download(It.IsAny<MediaCover.MediaCover>(), It.IsAny<string>(), It.IsAny<object>()))
                  .Returns(false);

            Refresh();

            Mocker.GetMock<ICoverDownloader>()
                  .Verify(v => v.Resize(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_warn_when_download_fails()
        {
            Mocker.GetMock<ICoverDownloader>()
                  .Setup(s => s.Download(It.IsAny<MediaCover.MediaCover>(), It.IsAny<string>(), It.IsAny<object>()))
                  .Throws(new WebException("timeout"));

            Refresh();

            Mocker.GetMock<ICoverDownloader>()
                  .Verify(v => v.Resize(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_downloaded_image_when_resize_fails()
        {
            Mocker.GetMock<ICoverDownloader>()
                  .Setup(s => s.Resize(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                  .Throws(new InvalidOperationException("bad image"));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_coverPath + ".download"))
                  .Returns(true);

            Refresh();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.MoveFile(_coverPath + ".download", _coverPath, true), Times.Once());
        }

        [Test]
        public void should_download_cover_of_chapter()
        {
            var issue = GivenWork(6, WorkKind.Chapter, CoverUrl);
            GivenWorks(issue);

            Refresh();

            Mocker.GetMock<ICoverDownloader>()
                  .Verify(v => v.Download(It.IsAny<MediaCover.MediaCover>(), It.IsAny<string>(), issue), Times.Once());
        }

        [Test]
        public void should_skip_works_without_cover()
        {
            GivenWorks(GivenWork(6, WorkKind.Chapter, null), GivenWork(7, WorkKind.Volume, null));

            Refresh();

            Mocker.GetMock<ICoverDownloader>()
                  .Verify(v => v.Download(It.IsAny<MediaCover.MediaCover>(), It.IsAny<string>(), It.IsAny<object>()), Times.Never());
        }

        [Test]
        public void should_keep_cover_of_removed_work_for_other_series()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(It.IsAny<string>(), false))
                  .Returns(Array.Empty<string>());

            GivenCached();

            Refresh(_volume);

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder(It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_store_shared_work_cover_once()
        {
            var shared = GivenWork(5, WorkKind.Chapter, CoverUrl);
            shared.SeriesId = 3;

            GivenCached();

            Subject.ConvertToLocalUrls(shared, new SeriesWorks()).Should().ContainSingle()
                   .Which.Url.Should().Be("/MediaCover/works/5/" + CoverUrl.SHA256Hash()[..20] + ".jpg");
        }

        [Test]
        public void should_map_cached_cover_to_local_url()
        {
            GivenCached();

            Subject.ConvertToLocalUrls(_volume, new SeriesWorks()).Should().ContainSingle()
                   .Which.Url.Should().Be("/MediaCover/works/5/" + CoverUrl.SHA256Hash()[..20] + ".jpg");
        }

        [Test]
        public void should_not_map_cover_that_is_not_cached()
        {
            Subject.ConvertToLocalUrls(_volume, new SeriesWorks()).Should().BeEmpty();
        }
    }
}
