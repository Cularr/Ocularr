using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;
using SharpCompress.Archives;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    [NonParallelizable]
    public class ComicFileConverterLinkedFixture : CoreTest<ComicFileConverter>
    {
        private Series _series;
        private Series _magazine;
        private WorkFile _workFile;
        private WorkFile _copy;
        private List<string> _calls;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series Title", Path = Path.Combine(TempFolder, "Series Title") };
            _magazine = new Series { Id = 2, Title = "Weekly Series Title Magazine", Path = Path.Combine(TempFolder, "Weekly Series Title Magazine") };
            _workFile = new WorkFile { Id = 10, SeriesId = 1, RelativePath = "Series Title - c823.cbt" };
            _copy = new WorkFile { Id = 11, SeriesId = 2, RelativePath = "Series Title Magazine - Series Title 823.cbt" };
            _calls = new List<string>();

            Directory.CreateDirectory(_series.Path);
            GivenTar(Path.Combine(_series.Path, _workFile.RelativePath));

            var disk = Mocker.GetMock<IDiskProvider>();
            disk.Setup(d => d.FileExists(It.IsAny<string>())).Returns((string p) => File.Exists(p));
            disk.Setup(d => d.FolderExists(It.IsAny<string>())).Returns((string p) => Directory.Exists(p));
            disk.Setup(d => d.OpenReadStream(It.IsAny<string>())).Returns((string p) => File.OpenRead(p));
            disk.Setup(d => d.DeleteFile(It.IsAny<string>())).Callback((string p) => File.Delete(p));
            disk.Setup(d => d.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>())).Callback((string s, string d, bool o) => File.Move(s, d, o));
            disk.Setup(d => d.GetFileSize(It.IsAny<string>())).Returns((string p) => new FileInfo(p).Length);
            disk.Setup(d => d.GetParentFolder(It.IsAny<string>())).Returns((string p) => Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(p)));

            Mocker.SetConstant<IComicArchiveService>(new ComicArchiveService(Mocker.Resolve<IDiskProvider>(), Mocker.Resolve<IComicContainerInspector>(), TestLogger));
            Mocker.GivenCbzPageWriter();

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(_series);
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(2)).Returns(_magazine);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesBySeries(1)).Returns(new List<WorkFile> { _workFile });
            Mocker.GetMock<IUpdateComicInfo>().Setup(u => u.Update(It.IsAny<WorkFile>(), It.IsAny<Series>())).Returns(true);
            Mocker.GetMock<IRecycleBinProvider>().Setup(r => r.DeleteMedia(It.IsAny<string>(), It.IsAny<string>())).Callback((string p, string s) => File.Delete(p));

            Mocker.GetMock<ILinkedWorkFileService>()
                  .Setup(s => s.FindCopies(_workFile))
                  .Callback(() => _calls.Add(_workFile.RelativePath))
                  .Returns(new List<WorkFile> { _copy });

            Mocker.GetMock<ILinkedWorkFileService>()
                  .Setup(s => s.Relink(_workFile, It.IsAny<string>(), _copy, ".cbz"))
                  .Callback(() => _copy.RelativePath = "Series Title Magazine - Series Title 823.cbz")
                  .Returns(true);
        }

        private static void GivenTar(string path)
        {
            var data = MediaFixtureStore.ReadPage("ImageFormats/Pages/rgb_1-120-40_10x10.jpg");

            using var archive = SharpCompress.Archives.Tar.TarArchive.CreateArchive();
            archive.AddEntry("001.jpg", new MemoryStream(data), true, data.Length);
            archive.SaveTo(path, new SharpCompress.Writers.Tar.TarWriterOptions(SharpCompress.Common.CompressionType.None, true));
        }

        private void Execute()
        {
            Subject.Execute(new ConvertSeriesFilesCommand { SeriesIds = new List<int> { 1 } });
        }

        [Test]
        public void should_relink_copies_with_cbz_extension()
        {
            Execute();

            _workFile.RelativePath.Should().Be("Series Title - c823.cbz");
            _calls.Should().Equal("Series Title - c823.cbt");
            Mocker.GetMock<ILinkedWorkFileService>()
                  .Verify(v => v.Relink(_workFile, Path.Combine(_series.Path, "Series Title - c823.cbz"), _copy, ".cbz"), Times.Once());
        }

        [Test]
        public void should_publish_rename_for_other_series()
        {
            Execute();

            var previousPath = Path.Combine(_magazine.Path, "Series Title Magazine - Series Title 823.cbt");

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<SeriesRenamedEvent>(e => e.Series == _magazine && e.RenamedFiles.Single().WorkFile == _copy && e.RenamedFiles.Single().PreviousRelativePath == "Series Title Magazine - Series Title 823.cbt" && e.RenamedFiles.Single().PreviousPath == previousPath)), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<SeriesRenamedEvent>(e => e.Series == _series)), Times.Once());
        }

        [Test]
        public void should_relink_other_copies_when_one_fails()
        {
            var broken = new WorkFile { Id = 12, SeriesId = 3, RelativePath = "Other 823.cbt" };

            Mocker.GetMock<ILinkedWorkFileService>()
                  .Setup(s => s.FindCopies(_workFile))
                  .Returns(new List<WorkFile> { broken, _copy });

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(3)).Returns(new Series { Id = 3, Path = Path.Combine(TempFolder, "Other") });
            Mocker.GetMock<ILinkedWorkFileService>()
                  .Setup(s => s.Relink(_workFile, It.IsAny<string>(), broken, ".cbz"))
                  .Throws(new IOException("in use"));

            Execute();

            Mocker.GetMock<ILinkedWorkFileService>().Verify(v => v.Relink(_workFile, It.IsAny<string>(), _copy, ".cbz"), Times.Once());
            Mocker.GetMock<IEventAggregator>().Verify(v => v.PublishEvent(It.Is<SeriesRenamedEvent>(e => e.Series == _series)), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
