using System.Collections.Generic;
using System.IO;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras
{
    [TestFixture]
    public class ExtraFileParkerFixture : CoreTest<ExtraFileParker>
    {
        private Series _series;
        private WorkFile _workFile;
        private MetadataFile _metadataFile;
        private OtherExtraFile _otherExtraFile;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Series Title".AsOsAgnostic() };
            _workFile = new WorkFile { Id = 10, SeriesId = 1, RelativePath = Path.Combine("Japanese", "Series Title v01.cbz") };
            _metadataFile = new MetadataFile { Id = 20, SeriesId = 1, WorkFileId = 10, RelativePath = Path.Combine("Japanese", "Series Title v01.xml"), Extension = ".xml" };
            _otherExtraFile = new OtherExtraFile { Id = 21, SeriesId = 1, WorkFileId = 10, RelativePath = Path.Combine("Japanese", "Series Title v01.nfo"), Extension = ".nfo" };

            Mocker.GetMock<IMetadataFileService>()
                  .Setup(s => s.GetFilesByWorkFile(10))
                  .Returns(new List<MetadataFile> { _metadataFile });

            Mocker.GetMock<IOtherExtraFileService>()
                  .Setup(s => s.GetFilesByWorkFile(10))
                  .Returns(new List<OtherExtraFile> { _otherExtraFile });
        }

        [Test]
        public void should_move_extra_files_aside_and_store_their_paths()
        {
            var metadataPath = Path.Combine(_series.Path, "Japanese", "Series Title v01.xml");
            var otherPath = Path.Combine(_series.Path, "Japanese", "Series Title v01.nfo");

            Subject.Park(_series, new List<WorkFile> { _workFile });

            Mocker.GetMock<IDiskProvider>().Verify(v => v.MoveFile(metadataPath, Path.ChangeExtension(metadataPath, ".swap.xml"), false), Times.Once());
            Mocker.GetMock<IDiskProvider>().Verify(v => v.MoveFile(otherPath, Path.ChangeExtension(otherPath, ".swap.nfo"), false), Times.Once());
            Mocker.GetMock<IMetadataFileService>().Verify(v => v.Upsert(It.Is<List<MetadataFile>>(l => l.Count == 1 && l[0].RelativePath == Path.Combine("Japanese", "Series Title v01.swap.xml"))), Times.Once());
            Mocker.GetMock<IOtherExtraFileService>().Verify(v => v.Upsert(It.Is<List<OtherExtraFile>>(l => l.Count == 1 && l[0].RelativePath == Path.Combine("Japanese", "Series Title v01.swap.nfo"))), Times.Once());
        }

        [Test]
        public void should_keep_path_of_extra_file_that_cannot_be_moved()
        {
            var otherPath = Path.Combine(_series.Path, "Japanese", "Series Title v01.nfo");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.MoveFile(otherPath, Path.ChangeExtension(otherPath, ".swap.nfo"), false))
                  .Throws(new IOException("disk error"));

            Subject.Park(_series, new List<WorkFile> { _workFile });

            Mocker.GetMock<IOtherExtraFileService>().Verify(v => v.Upsert(It.Is<List<OtherExtraFile>>(l => l.Count == 0)), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
