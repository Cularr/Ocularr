using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class UpgradeSharedWorkFileFixture : CoreTest<UpgradeMediaFileService>
    {
        private LocalWork _localWork;
        private WorkFile _ownFile;
        private WorkFile _magazineFile;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ILinkedWorkFileService>()
                  .Setup(s => s.FindCopies(It.IsAny<WorkFile>()))
                  .Returns(new List<WorkFile>());

            Mocker.GetMock<ISharedWorkFileTransfer>()
                  .Setup(s => s.FindHolders(It.IsAny<Series>(), It.IsAny<List<int>>(), null))
                  .Returns(new List<Series>());

            _localWork = new LocalWork
            {
                Series = new Series
                {
                    Id = 1,
                    Path = @"C:\Test\Series\Series".AsOsAgnostic(),
                    QualityProfile = new QualityProfile { PartialUpgradeAllowed = true }
                }
            };

            _ownFile = new WorkFile { Id = 1, SeriesId = 1, RelativePath = "Series c809.cbz" };
            _magazineFile = new WorkFile { Id = 2, SeriesId = 2, RelativePath = "No.1 2016.cbz" };

            _localWork.Works = new List<Work> { new Work { Id = 809, SeriesId = 1, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { _ownFile } } };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns(new WorkCoverage { Files = new List<WorkFile> { _ownFile, _magazineFile } });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FolderExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.FileExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.GetParentFolder(It.IsAny<string>()))
                  .Returns<string>(c => Path.GetDirectoryName(c));
        }

        [Test]
        public void should_not_replace_files_stored_in_other_series()
        {
            var result = Subject.UpgradeWorkFile(new WorkFile(), _localWork);

            result.OldFiles.Should().ContainSingle(f => f.WorkFile.Id == _ownFile.Id);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.MoveFile(It.Is<string>(p => p.Contains("No.1 2016")), It.IsAny<string>(), It.IsAny<bool>()), Times.Never());

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Delete(It.Is<WorkFile>(f => f.Id == _magazineFile.Id), It.IsAny<DeleteMediaFileReason>()), Times.Never());
        }
    }
}
