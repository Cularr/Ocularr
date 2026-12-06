using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Download
{
    [TestFixture]
    public class RejectedImportServiceFixture : CoreTest<RejectedImportService>
    {
        private TrackedDownload GivenTrackedDownload()
        {
            return new TrackedDownload
            {
                DownloadItem = new DownloadClientItem { Title = "Series Title v01" },
                RemoteWork = new RemoteWork { Release = new ReleaseInfo { IndexerId = 1 } }
            };
        }

        private static ImportResult Rejected(params ImportRejectionReason[] reasons)
        {
            var rejections = System.Array.ConvertAll(reasons, r => new ImportRejection(r, r.ToString()));

            return new ImportResult(new ImportDecision(new LocalWork { Path = "/downloads/Series Title v01.cbz" }, rejections), "rejected");
        }

        [Test]
        public void should_fail_download_with_password_protected_file()
        {
            var trackedDownload = GivenTrackedDownload();

            Subject.Process(trackedDownload, Rejected(ImportRejectionReason.NoPages, ImportRejectionReason.PasswordProtected)).Should().BeTrue();

            trackedDownload.State.Should().Be(TrackedDownloadState.FailedPending);
        }

        [Test]
        public void should_only_warn_for_other_rejections_without_indexer_settings()
        {
            var trackedDownload = GivenTrackedDownload();

            Subject.Process(trackedDownload, Rejected(ImportRejectionReason.NoPages));

            trackedDownload.State.Should().NotBe(TrackedDownloadState.FailedPending);
            trackedDownload.Status.Should().Be(TrackedDownloadStatus.Warning);
        }
    }
}
