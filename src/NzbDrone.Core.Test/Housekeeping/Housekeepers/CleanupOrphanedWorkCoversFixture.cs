using System.IO;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedWorkCoversFixture : DbTest<CleanupOrphanedWorkCovers, Work>
    {
        private string _root;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IAppFolderInfo>(new AppFolderInfo(Mocker.Resolve<IStartupContext>()));

            _root = Path.Combine(Mocker.Resolve<IAppFolderInfo>().GetMediaCoverPath(), "works");
        }

        private void GivenFolders(params string[] folders)
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_root))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetDirectories(_root))
                  .Returns(folders);
        }

        [Test]
        public void should_delete_covers_of_deleted_works()
        {
            var work = Builder<Work>.CreateNew().BuildNew();
            Db.Insert(work);

            var kept = Path.Combine(_root, work.Id.ToString());
            var orphaned = Path.Combine(_root, (work.Id + 1).ToString());

            GivenFolders(kept, orphaned);

            Subject.Clean();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder(orphaned, true), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFolder(kept, true), Times.Never());
        }

        [Test]
        public void should_do_nothing_without_work_covers()
        {
            Subject.Clean();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.GetDirectories(It.IsAny<string>()), Times.Never());
        }
    }
}
