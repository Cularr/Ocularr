using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.CalibreWebAutomated;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.NotificationTests.CalibreWebAutomated
{
    [TestFixture]
    public class CalibreWebAutomatedFixture : CoreTest<Notifications.CalibreWebAutomated.CalibreWebAutomated>
    {
        private string _ingestFolder;
        private string _sourcePath;
        private DownloadMessage _message;

        [SetUp]
        public void Setup()
        {
            _ingestFolder = @"C:\Test\Ingest".AsOsAgnostic();

            var series = new Series { Path = @"C:\Test\Comics\Series Title".AsOsAgnostic() };
            var workFile = new WorkFile { RelativePath = "Series Title - Vol01.cbz" };
            _sourcePath = Path.Combine(series.Path, workFile.RelativePath);

            _message = new DownloadMessage { Series = series, WorkFile = workFile, OldFiles = new List<DeletedWorkFile>() };

            Subject.Definition = new NotificationDefinition { Settings = new CalibreWebAutomatedSettings { IngestFolder = _ingestFolder } };

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_sourcePath))
                  .Returns(true);

            Mocker.GetMock<IRootFolderService>()
                  .Setup(s => s.All())
                  .Returns(new List<RootFolder> { new RootFolder { Path = @"C:\Test\Comics".AsOsAgnostic() } });
        }

        private string Ingest(string fileName) => Path.Combine(_ingestFolder, fileName);

        [Test]
        public void should_copy_to_partial_file_then_rename_it()
        {
            var calls = new List<string>();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.OpenReadStream(It.IsAny<string>()))
                  .Callback<string>(s => calls.Add($"read {s}"));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.SaveStream(It.IsAny<Stream>(), It.IsAny<string>()))
                  .Callback<Stream, string>((_, d) => calls.Add($"save {d}"));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()))
                  .Callback<string, string, bool>((s, d, _) => calls.Add($"move {s} {d}"));

            Subject.OnDownload(_message);

            calls.Should().Equal(
                $"read {_sourcePath}",
                $"save {Ingest("Series Title - Vol01.cbz.part")}",
                $"move {Ingest("Series Title - Vol01.cbz.part")} {Ingest("Series Title - Vol01.cbz")}");
        }

        [Test]
        public void should_not_overwrite_a_pending_file()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(Ingest("Series Title - Vol01.cbz")))
                  .Returns(true);

            Subject.OnDownload(_message);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(s => s.MoveFile(Ingest("Series Title - Vol01 (1).cbz.part"), Ingest("Series Title - Vol01 (1).cbz"), false), Times.Once());
        }

        [Test]
        public void should_remove_partial_file_when_copy_fails()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.SaveStream(It.IsAny<Stream>(), It.IsAny<string>()))
                  .Throws(new IOException("Disk full"));

            Mocker.GetMock<IDiskProvider>()
                  .SetupSequence(s => s.FileExists(Ingest("Series Title - Vol01.cbz.part")))
                  .Returns(false)
                  .Returns(true);

            Assert.Throws<IOException>(() => Subject.OnDownload(_message));

            Mocker.GetMock<IDiskProvider>()
                  .Verify(s => s.DeleteFile(Ingest("Series Title - Vol01.cbz.part")), Times.Once());
        }

        [Test]
        public void should_throw_when_imported_file_is_missing()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_sourcePath))
                  .Returns(false);

            Assert.Throws<FileNotFoundException>(() => Subject.OnDownload(_message));
        }

        [Test]
        public void should_skip_folder_works()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_sourcePath))
                  .Returns(false);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_sourcePath))
                  .Returns(true);

            Subject.OnDownload(_message);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(s => s.SaveStream(It.IsAny<Stream>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_fail_test_when_folder_is_missing()
        {
            Subject.Test().IsValid.Should().BeFalse();
        }

        [Test]
        public void should_fail_test_when_folder_is_not_writable()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_ingestFolder))
                  .Returns(true);

            Subject.Test().IsValid.Should().BeFalse();
        }

        [TestCase(@"C:\Test\Comics")]
        [TestCase(@"C:\Test\Comics\Ingest")]
        [TestCase(@"C:\Test")]
        public void should_fail_test_when_folder_overlaps_a_root_folder(string folder)
        {
            _ingestFolder = folder.AsOsAgnostic();
            Subject.Definition.Settings = new CalibreWebAutomatedSettings { IngestFolder = _ingestFolder };

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_ingestFolder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderWritable(_ingestFolder))
                  .Returns(true);

            Subject.Test().IsValid.Should().BeFalse();
        }

        [Test]
        public void should_pass_test_for_writable_folder_outside_root_folders()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_ingestFolder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderWritable(_ingestFolder))
                  .Returns(true);

            Subject.Test().IsValid.Should().BeTrue();
        }

        [Test]
        public void should_only_support_import_and_upgrade()
        {
            Subject.SupportsOnDownload.Should().BeTrue();
            Subject.SupportsOnUpgrade.Should().BeTrue();
            Subject.SupportsOnImportComplete.Should().BeFalse();
            Subject.SupportsOnRename.Should().BeFalse();
            Subject.SupportsOnWorkFileDelete.Should().BeFalse();
            Subject.SupportsOnGrab.Should().BeFalse();
        }
    }
}
