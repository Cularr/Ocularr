using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class DownloadedChaptersImportServiceFixture : CoreTest<DownloadedChaptersImportService>
    {
        private readonly string _droneFactory = "c:\\drop\\".AsOsAgnostic();
        private readonly string[] _subFolders = new[] { "c:\\root\\foldername".AsOsAgnostic() };
        private readonly string[] _mediaFiles = new[] { "c:\\root\\foldername\\30.rock.v01c01.ext".AsOsAgnostic() };

        private TrackedDownload _trackedDownload;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenDownloadImport(grabbed: true);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetSeriesMatch(It.IsAny<string>()))
                  .Returns(new FindSeriesResult(null, SeriesMatchType.Unknown));

            Mocker.GetMock<IDiskScanService>().Setup(c => c.GetMediaFiles(It.IsAny<string>(), It.IsAny<bool>()))
                  .Returns(_mediaFiles);

            Mocker.GetMock<IDiskScanService>().Setup(c => c.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns<string, IEnumerable<string>, bool>((b, s, c) => s.ToList());

            Mocker.GetMock<IDiskProvider>().Setup(c => c.GetDirectories(It.IsAny<string>()))
                  .Returns(_subFolders);

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto))
                  .Returns(new List<ImportResult>());

            Mocker.SetConstant<IRejectedFileExtensionService>(Mocker.Resolve<RejectedFileExtensionService>());

            var downloadItem = Builder<DownloadClientItem>.CreateNew()
                .With(v => v.DownloadId = "sab1")
                .With(v => v.Status = DownloadItemStatus.Downloading)
                .Build();

            var remoteWork = Builder<RemoteWork>.CreateNew()
                .With(v => v.Series = new Series())
                .Build();

            _trackedDownload = new TrackedDownload
            {
                DownloadItem = downloadItem,
                RemoteWork = remoteWork,
                State = TrackedDownloadState.Downloading
            };
        }

        private void GivenValidSeries()
        {
            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetSeriesMatch(It.IsAny<string>()))
                  .Returns(new FindSeriesResult(Builder<Series>.CreateNew().Build(), SeriesMatchType.Title));
        }

        private void GivenSuccessfulImport()
        {
            var localWork = new LocalWork();

            var imported = new List<ImportDecision>();
            imported.Add(new ImportDecision(localWork));

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), null, true, true))
                  .Returns(imported);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Returns(imported.Select(i => new ImportResult(i)).ToList())
                  .Callback(() => WasImportedResponse());
        }

        private void WasImportedResponse()
        {
            Mocker.GetMock<IDiskScanService>().Setup(c => c.GetMediaFiles(It.IsAny<string>(), It.IsAny<bool>()))
                  .Returns(Array.Empty<string>());
        }

        [Test]
        public void should_search_for_series_using_folder_name()
        {
            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IParsingService>().Verify(c => c.GetSeriesMatch("foldername"), Times.Once());
        }

        [Test]
        public void should_skip_if_file_is_in_use_by_another_process()
        {
            GivenValidSeries();

            Mocker.GetMock<IDiskProvider>().Setup(c => c.IsFileLocked(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(_mediaFiles[0]))
                  .Returns(false);

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            VerifyNoImport();
        }

        [Test]
        public void should_skip_if_no_series_found()
        {
            Mocker.GetMock<IParsingService>().Setup(c => c.GetSeriesMatch("foldername")).Returns(new FindSeriesResult((Series)null, SeriesMatchType.Title));

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(c => c.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<bool>(), true),
                    Times.Never());

            VerifyNoImport();
        }

        [Test]
        public void should_not_import_if_folder_is_a_series_path()
        {
            GivenValidSeries();

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.SeriesPathExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskScanService>()
                  .Setup(c => c.GetMediaFiles(It.IsAny<string>(), It.IsAny<bool>()))
                  .Returns(Array.Empty<string>());

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IDiskScanService>()
                  .Verify(v => v.GetMediaFiles(It.IsAny<string>(), true), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_delete_folder_if_no_files_were_imported()
        {
            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), false, null, ImportMode.Auto))
                  .Returns(new List<ImportResult>());

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.GetFolderSize(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_not_delete_folder_if_files_were_imported_and_video_files_remain()
        {
            GivenValidSeries();

            var localWork = new LocalWork();

            var imported = new List<ImportDecision>();
            imported.Add(new ImportDecision(localWork));

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), null, true, true))
                  .Returns(imported);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto))
                  .Returns(imported.Select(i => new ImportResult(i)).ToList());

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFolder(It.IsAny<string>(), true), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_delete_folder_if_files_were_imported_and_only_sample_files_remain()
        {
            GivenValidSeries();

            var localWork = new LocalWork();

            var imported = new List<ImportDecision>();
            imported.Add(new ImportDecision(localWork));

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), null, true, true))
                  .Returns(imported);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto))
                  .Returns(imported.Select(i => new ImportResult(i)).ToList());

            Mocker.GetMock<IDetectSample>()
                  .Setup(s => s.IsSample(It.IsAny<Series>(),
                      It.IsAny<string>(),
                      It.IsAny<bool>()))
                  .Returns(DetectSampleResult.Sample);

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFolder(It.IsAny<string>(), true), Times.Once());
        }

        [Test]
        public void should_not_delete_folder_if_numbered_special_remains()
        {
            GivenValidSeries();

            var imported = new List<ImportDecision> { new ImportDecision(new LocalWork()) };

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), null, true, true))
                  .Returns(imported);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto))
                  .Returns(imported.Select(i => new ImportResult(i)).ToList());

            Mocker.GetMock<IDetectSample>()
                  .Setup(s => s.IsSample(It.IsAny<Series>(), It.IsAny<string>(), It.IsAny<bool>()))
                  .Returns<Series, string, bool>((_, _, isSpecial) => isSpecial ? DetectSampleResult.NotSample : DetectSampleResult.Sample);

            Mocker.GetMock<IDiskScanService>().Setup(c => c.GetMediaFiles(It.IsAny<string>(), It.IsAny<bool>()))
                  .Returns(new[] { @"C:\Test\Unsorted\Series Title - SP05.cbz".AsOsAgnostic() });

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFolder(It.IsAny<string>(), true), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_delete_folder_if_split_parts_remain()
        {
            GivenValidSeries();

            var localWork = new LocalWork();

            var imported = new List<ImportDecision>();
            imported.Add(new ImportDecision(localWork));

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), null, true, true))
                  .Returns(imported);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto))
                  .Returns(imported.Select(i => new ImportResult(i)).ToList());

            Mocker.GetMock<IDetectSample>()
                  .Setup(s => s.IsSample(It.IsAny<Series>(),
                      It.IsAny<string>(),
                      It.IsAny<bool>()))
                  .Returns(DetectSampleResult.Sample);

            Mocker.GetMock<IDiskScanService>().Setup(c => c.GetMediaFiles(It.IsAny<string>(), It.IsAny<bool>()))
                  .Returns(new[] { @"C:\Test\Unsorted\Series Title v01 Ch.001.Part.2.of.2.cbz".AsOsAgnostic() });

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFolder(It.IsAny<string>(), true), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase("_UNPACK_")]
        [TestCase("_FAILED_")]
        public void should_remove_unpack_from_folder_name(string prefix)
        {
            var folderName = "30.rock.s01e01.pilot.hdtv-lol";
            var folders = new[] { string.Format(@"C:\Test\Unsorted\{0}{1}", prefix, folderName).AsOsAgnostic() };

            Mocker.GetMock<IDiskProvider>()
                  .Setup(c => c.GetDirectories(It.IsAny<string>()))
                  .Returns(folders);

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IParsingService>()
                .Verify(v => v.GetSeriesMatch(folderName), Times.Once());

            Mocker.GetMock<IParsingService>()
                .Verify(v => v.GetSeriesMatch(It.Is<string>(s => s.StartsWith(prefix))), Times.Never());
        }

        [Test]
        public void should_return_importresult_on_unknown_series()
        {
            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(It.IsAny<string>()))
                  .Returns(false);

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FileExists(It.IsAny<string>()))
                  .Returns(true);

            var fileName = @"C:\folder\file.mkv".AsOsAgnostic();

            var result = Subject.ProcessPath(fileName);

            result.Should().HaveCount(1);
            result.First().ImportDecision.Should().NotBeNull();
            result.First().ImportDecision.LocalWork.Should().NotBeNull();
            result.First().ImportDecision.LocalWork.Path.Should().Be(fileName);
            result.First().Result.Should().Be(ImportResultType.Rejected);
        }

        [Test]
        public void should_not_delete_if_there_is_large_rar_file()
        {
            GivenValidSeries();

            var localWork = new LocalWork();

            var imported = new List<ImportDecision>();
            imported.Add(new ImportDecision(localWork));

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), null, true, true))
                  .Returns(imported);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto))
                  .Returns(imported.Select(i => new ImportResult(i)).ToList());

            Mocker.GetMock<IDetectSample>()
                  .Setup(s => s.IsSample(It.IsAny<Series>(),
                      It.IsAny<string>(),
                      It.IsAny<bool>()))
                  .Returns(DetectSampleResult.Sample);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(It.IsAny<string>(), true))
                  .Returns(new[] { _mediaFiles.First().Replace(".ext", ".rar") });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFileSize(It.IsAny<string>()))
                  .Returns(15.Megabytes());

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFolder(It.IsAny<string>(), true), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_use_folder_if_folder_import()
        {
            GivenValidSeries();

            var folderName = @"C:\media\ba09030e-1234-1234-1234-123456789abc\[HorribleSubs] Maria the Virgin Witch - 09 [720p]".AsOsAgnostic();
            var fileName = @"C:\media\ba09030e-1234-1234-1234-123456789abc\[HorribleSubs] Maria the Virgin Witch - 09 [720p]\[HorribleSubs] Maria the Virgin Witch - 09 [720p].mkv".AsOsAgnostic();

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(folderName))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>().Setup(c => c.GetFiles(folderName, false))
                  .Returns(new[] { fileName });

            var localWork = new LocalWork();

            var imported = new List<ImportDecision>();
            imported.Add(new ImportDecision(localWork));

            Subject.ProcessPath(fileName);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.Is<ParsedWorkInfo>(v => v.AbsoluteChapterNumbers.First() == 9), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
        }

        [Test]
        public void should_not_use_folder_if_file_import()
        {
            GivenValidSeries();

            var fileName = @"C:\media\ba09030e-1234-1234-1234-123456789abc\Torrents\[HorribleSubs] Maria the Virgin Witch - 09 [720p].cbz".AsOsAgnostic();

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(fileName))
                  .Returns(false);

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FileExists(fileName))
                  .Returns(true);

            var localWork = new LocalWork();

            var imported = new List<ImportDecision>();
            imported.Add(new ImportDecision(localWork));

            var result = Subject.ProcessPath(fileName);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), null, true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
        }

        [Test]
        public void should_not_process_if_file_and_folder_do_not_exist()
        {
            var folderName = @"C:\media\ba09030e-1234-1234-1234-123456789abc\[HorribleSubs] Maria the Virgin Witch - 09 [720p]".AsOsAgnostic();

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(folderName))
                  .Returns(false);

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FileExists(folderName))
                  .Returns(false);

            Subject.ProcessPath(folderName).Should().BeEmpty();

            Mocker.GetMock<IParsingService>()
                .Verify(v => v.GetSeriesMatch(It.IsAny<string>()), Times.Never());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_not_delete_if_no_files_were_imported()
        {
            GivenValidSeries();

            var localWork = new LocalWork();

            var imported = new List<ImportDecision>();
            imported.Add(new ImportDecision(localWork));

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), null, true, true))
                  .Returns(imported);

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto))
                  .Returns(new List<ImportResult>());

            Mocker.GetMock<IDetectSample>()
                  .Setup(s => s.IsSample(It.IsAny<Series>(),
                      It.IsAny<string>(),
                      It.IsAny<bool>()))
                  .Returns(DetectSampleResult.Sample);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFileSize(It.IsAny<string>()))
                  .Returns(15.Megabytes());

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFolder(It.IsAny<string>(), true), Times.Never());
        }

        [Test]
        public void should_not_delete_folder_after_import()
        {
            GivenValidSeries();

            GivenSuccessfulImport();

            _trackedDownload.DownloadItem.CanMoveFiles = false;

            Subject.ProcessPath(_droneFactory, ImportMode.Auto, _trackedDownload.RemoteWork.Series, _trackedDownload.DownloadItem);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFolder(It.IsAny<string>(), true), Times.Never());
        }

        [Test]
        public void should_delete_folder_if_importmode_move()
        {
            GivenValidSeries();

            GivenSuccessfulImport();

            _trackedDownload.DownloadItem.CanMoveFiles = false;

            Subject.ProcessPath(_droneFactory, ImportMode.Move, _trackedDownload.RemoteWork.Series, _trackedDownload.DownloadItem);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFolder(It.IsAny<string>(), true), Times.Once());
        }

        [Test]
        public void should_not_delete_folder_if_importmode_copy()
        {
            GivenValidSeries();

            GivenSuccessfulImport();

            _trackedDownload.DownloadItem.CanMoveFiles = true;

            Subject.ProcessPath(_droneFactory, ImportMode.Copy, _trackedDownload.RemoteWork.Series, _trackedDownload.DownloadItem);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFolder(It.IsAny<string>(), true), Times.Never());
        }

        [Test]
        public void should_return_rejection_if_nothing_imported_and_contains_executable_file()
        {
            GivenValidSeries();

            var path = @"C:\Test\Unsorted\Series.Title.S01E01.abc-Ocularr".AsOsAgnostic();
            var imported = new List<ImportDecision>();

            Mocker.GetMock<IMakeImportDecision>()
                .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), null, true, true))
                .Returns(imported);

            Mocker.GetMock<IImportApprovedChapters>()
                .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto))
                .Returns(imported.Select(i => new ImportResult(i)).ToList());

            Mocker.GetMock<IDiskProvider>()
                .Setup(s => s.GetFiles(It.IsAny<string>(), true))
                .Returns(new[] { _mediaFiles.First().Replace(".ext", ".exe") });

            var result = Subject.ProcessPath(path);

            result.Count.Should().Be(1);
            result.First().Result.Should().Be(ImportResultType.Rejected);
        }

        [Test]
        public void should_process_multi_volume_download()
        {
            GivenValidSeries();

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Returns(new List<ImportResult>());

            _trackedDownload.DownloadItem.Title = "Series Title V01-V11";

            var folderName = @"C:\media\ba09030e-1234-1234-1234-123456789abc\[HorribleSubs] Maria the Virgin Witch - 09 [720p]".AsOsAgnostic();

            Mocker.GetMock<IDiskProvider>().Setup(c => c.FolderExists(folderName))
                .Returns(true);

            Subject.ProcessPath(folderName, ImportMode.Auto, _trackedDownload.RemoteWork.Series, _trackedDownload.DownloadItem);

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(c => c.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()),
                    Times.Once());
        }

        private void VerifyNoImport()
        {
            Mocker.GetMock<IImportApprovedChapters>().Verify(c => c.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto),
                Times.Never());
        }

        private void VerifyImport()
        {
            Mocker.GetMock<IImportApprovedChapters>().Verify(c => c.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto),
                Times.Once());
        }

        private ArchivePackExtraction GivenPack(string error = null, string packPath = null)
        {
            packPath ??= _mediaFiles[0];
            GivenValidSeries();

            var staging = "c:\\temp\\ocularr_unpack\\pack".AsOsAgnostic();
            var extraction = new ArchivePackExtraction
            {
                PackPath = packPath,
                StagingFolder = staging,
                Error = error
            };

            if (error == null)
            {
                extraction.Files.Add(Path.Combine(staging, "30.rock.v01.cbz"));
                extraction.Files.Add(Path.Combine(staging, "30.rock.v02.cbz"));
            }

            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.IsPack(packPath)).Returns(true);
            Mocker.GetMock<IArchivePackExtractor>().Setup(s => s.Extract(packPath)).Returns(extraction);

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()))
                  .Returns(new List<ImportDecision>());

            return extraction;
        }

        [Test]
        public void should_import_comics_unpacked_from_pack_instead_of_pack()
        {
            var extraction = GivenPack();

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(extraction.Files)), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());

            Mocker.GetMock<IArchivePackExtractor>().Verify(v => v.Cleanup(extraction), Times.Once());
        }

        [Test]
        public void should_reject_pack_that_cannot_be_unpacked()
        {
            var extraction = GivenPack("Archive is encrypted");

            var results = Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            results.Should().ContainSingle(r => r.ImportDecision.Rejections.Single().Reason == ImportRejectionReason.UnpackFailed);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 0), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());

            Mocker.GetMock<IArchivePackExtractor>().Verify(v => v.Cleanup(extraction), Times.Once());
        }

        [Test]
        public void should_clean_up_unpacked_pack_when_import_fails()
        {
            var extraction = GivenPack();

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Throws(new IOException("disk full"));

            Assert.Throws<IOException>(() => Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory)));

            Mocker.GetMock<IArchivePackExtractor>().Verify(v => v.Cleanup(extraction), Times.Once());
        }

        [Test]
        public void should_unpack_single_pack_file()
        {
            var packPath = "c:\\root\\30.rock.pack.zip".AsOsAgnostic();
            var extraction = GivenPack(packPath: packPath);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(packPath)).Returns(false);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(packPath)).Returns(true);

            Subject.ProcessPath(packPath, ImportMode.Auto, new Series(), null);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(extraction.Files)), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());

            Mocker.GetMock<IArchivePackExtractor>().Verify(v => v.Cleanup(extraction), Times.Once());
        }

        private void GivenImported(ArchivePackExtraction extraction, int count)
        {
            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Returns(extraction.Files.Take(count).Select(f => new ImportResult(new ImportDecision(new LocalWork { Path = f }))).ToList());
        }

        [Test]
        public void should_delete_pack_after_moving_all_its_comics()
        {
            var extraction = GivenPack();
            GivenImported(extraction, 2);

            Subject.ProcessPath(_subFolders[0], ImportMode.Move, new Series(), null);
            ExceptionVerification.IgnoreWarns();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(extraction.PackPath), Times.Once());
        }

        [Test]
        public void should_keep_pack_when_not_all_comics_were_imported()
        {
            var extraction = GivenPack();
            GivenImported(extraction, 1);

            Subject.ProcessPath(_subFolders[0], ImportMode.Move, new Series(), null);
            ExceptionVerification.IgnoreWarns();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_keep_pack_when_download_is_still_seeding()
        {
            var extraction = GivenPack();
            GivenImported(extraction, 2);
            _trackedDownload.DownloadItem.CanMoveFiles = false;

            Subject.ProcessPath(_subFolders[0], ImportMode.Auto, new Series(), _trackedDownload.DownloadItem);

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_filter_unpacked_comics_like_folder_imports()
        {
            var extraction = GivenPack();
            var kept = extraction.Files[0];

            Mocker.GetMock<IDiskScanService>()
                  .Setup(c => c.FilterPaths(extraction.StagingFolder, It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns(new List<string> { kept });

            Subject.ProcessRootFolder(new DirectoryInfo(_droneFactory));

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(new[] { kept })), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
        }

        [Test]
        public void should_keep_pack_when_every_comic_was_filtered_out()
        {
            var extraction = GivenPack();
            GivenImported(extraction, 0);

            Mocker.GetMock<IDiskScanService>()
                  .Setup(c => c.FilterPaths(extraction.StagingFolder, It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns(new List<string>());

            Subject.ProcessPath(_subFolders[0], ImportMode.Move, new Series(), null);
            ExceptionVerification.IgnoreWarns();

            Mocker.GetMock<IDiskProvider>().Verify(v => v.DeleteFile(It.IsAny<string>()), Times.Never());
        }

        [TestCase("")]
        [TestCase("/")]
        public void should_import_comic_folder_given_with_or_without_trailing_separator(string suffix)
        {
            GivenValidSeries();

            var folder = "c:\\drop\\Series c001".AsOsAgnostic();

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(folder + suffix)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(folder)).Returns(true);
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(folder, true))
                  .Returns(new[] { Path.Combine(folder, "001.jpg"), Path.Combine(folder, "002.jpg") });

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()))
                  .Returns(new List<ImportDecision>());

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), It.IsAny<bool>(), It.IsAny<DownloadClientItem>(), It.IsAny<ImportMode>()))
                  .Returns(new List<ImportResult>());

            Subject.ProcessPath(folder + suffix, ImportMode.Copy, new Series(), null);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1 && l[0].TrimEnd('/', '\\') == folder), It.IsAny<Series>(), It.IsAny<DownloadClientItem>(), It.IsAny<ParsedWorkInfo>(), It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()), Times.Once());
        }
    }
}
