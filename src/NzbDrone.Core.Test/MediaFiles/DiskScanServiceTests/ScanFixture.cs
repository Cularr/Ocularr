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
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.DiskScanServiceTests
{
    [TestFixture]
    public class ScanFixture : CoreTest<DiskScanService>
    {
        private Series _series;
        private string _rootFolder;
        private string _otherSeriesFolder;

        [SetUp]
        public void Setup()
        {
            _rootFolder = @"C:\Test\Series".AsOsAgnostic();
            _otherSeriesFolder = @"C:\Test\Series\OtherSeries".AsOsAgnostic();
            var seriesFolder = @"C:\Test\Series\Series".AsOsAgnostic();

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = seriesFolder)
                                     .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(false);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetParentFolder(It.IsAny<string>()))
                  .Returns((string path) => Directory.GetParent(path).FullName);

            Mocker.GetMock<IRootFolderService>()
                  .Setup(s => s.GetBestRootFolderPath(It.IsAny<string>()))
                  .Returns(_rootFolder);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesBySeries(It.IsAny<int>()))
                  .Returns(new List<WorkFile>());
        }

        private void GivenRootFolder(params string[] subfolders)
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_rootFolder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetDirectories(_rootFolder))
                  .Returns(subfolders);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderEmpty(_rootFolder))
                  .Returns(subfolders.Empty());

            foreach (var folder in subfolders)
            {
                Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(folder))
                  .Returns(true);
            }
        }

        private void GivenSeriesFolder()
        {
            GivenRootFolder(_series.Path);
        }

        private void GivenFiles(IEnumerable<string> files)
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(It.IsAny<string>(), true))
                  .Returns(files.ToArray());
        }

        [Test]
        public void should_publish_scan_skipped_when_interrupted_writes_cannot_be_recovered()
        {
            GivenSeriesFolder();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetDirectories(_series.Path))
                  .Throws(new UnauthorizedAccessException());

            Subject.Scan(_series);

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<SeriesScanSkippedEvent>(e => e.Reason == SeriesScanSkippedReason.InterruptedWritesNotRecovered)), Times.Once());
            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.GetFiles(_series.Path, true), Times.Never());
        }

        [Test]
        public void should_not_scan_if_root_folder_does_not_exist()
        {
            Subject.Scan(_series);

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.GetFiles(_series.Path, true), Times.Never());

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.CreateFolder(_series.Path), Times.Never());

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<Series>(), It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_not_scan_if_series_root_folder_is_empty()
        {
            GivenRootFolder();

            Subject.Scan(_series);

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.GetFiles(_series.Path, true), Times.Never());

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.CreateFolder(_series.Path), Times.Never());

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<Series>(), It.IsAny<List<string>>()), Times.Never());

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.IsAny<List<string>>(), _series, false), Times.Never());
        }

        [Test]
        public void should_create_if_series_folder_does_not_exist_but_create_folder_enabled()
        {
            GivenRootFolder(_otherSeriesFolder);

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.CreateEmptySeriesFolders)
                  .Returns(true);

            Subject.Scan(_series);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.CreateFolder(_series.Path), Times.Once());
        }

        [Test]
        public void should_not_create_if_series_folder_does_not_exist_and_create_folder_disabled()
        {
            GivenRootFolder(_otherSeriesFolder);

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.CreateEmptySeriesFolders)
                  .Returns(false);

            Subject.Scan(_series);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.CreateFolder(_series.Path), Times.Never());
        }

        [Test]
        public void should_clean_but_not_import_if_series_folder_does_not_exist()
        {
            GivenRootFolder(_otherSeriesFolder);

            Subject.Scan(_series);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.FolderExists(_series.Path), Times.Once());

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<Series>(), It.IsAny<List<string>>()), Times.Once());

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.IsAny<List<string>>(), _series, false), Times.Never());
        }

        [Test]
        public void should_not_scan_various_extras_subfolders()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, "Extras", "bonus-art.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "EXTRAS", "omake.cbr").AsOsAgnostic(),
                           Path.Combine(_series.Path, "extras", "interview.pdf").AsOsAgnostic(),
                           Path.Combine(_series.Path, "extrafanart", "cover-variant.cb7").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Extrafanart", "poster.epub").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Samples", "preview-pages.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "SAMPLES", "sample-chapter.cbr").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Series Title Chapter 01 (Digital).cbz").AsOsAgnostic(),
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _series, false), Times.Once());
        }

        [Test]
        public void should_not_scan_nested_extras_subfolders()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, "Volume 01", "Extras", "bonus-art.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 01", "EXTRAS", "omake.cbr").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 01", "Samples", "preview.pdf").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 01", "extrafanart", "cover-art.cb7").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 02", "extras", "author-notes.epub").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 02", "samples", "sample.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 01", "Chapter 01.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 02", "Chapter 05.cbr").AsOsAgnostic(),
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 2), _series, false), Times.Once());
        }

        [Test]
        public void should_clean_but_not_import_if_series_folder_does_not_exist_and_create_folder_enabled()
        {
            GivenRootFolder(_otherSeriesFolder);

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.CreateEmptySeriesFolders)
                  .Returns(true);

            Subject.Scan(_series);

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<Series>(), It.IsAny<List<string>>()), Times.Once());

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.IsAny<List<string>>(), _series, false), Times.Never());
        }

        [Test]
        public void should_find_files_at_root_of_series_folder()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, "file1.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Chapter 01.cbz").AsOsAgnostic()
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 2), _series, false), Times.Once());
        }

        [Test]
        public void should_not_scan_extras_subfolder()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, "EXTRAS", "file1.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Extras", "file2.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "EXTRAs", "file3.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "ExTrAs", "file4.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", "Chapter 01.cbz").AsOsAgnostic()
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.GetFiles(It.IsAny<string>(), true), Times.Exactly(2));

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _series, false), Times.Once());
        }

        [Test]
        public void should_not_scan_AppleDouble_subfolder()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, ".AppleDouble", "file1.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, ".appledouble", "file2.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", "Chapter 01.cbz").AsOsAgnostic()
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _series, false), Times.Once());
        }

        [Test]
        public void should_scan_extras_series_and_subfolders()
        {
            _series.Path = @"C:\Test\Series\Extras".AsOsAgnostic();

            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, "Extras", "file1.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, ".AppleDouble", "file2.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", "Chapter 01.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", "Chapter 02.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 2", "Chapter 03.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 2", "Chapter 04.cbz").AsOsAgnostic(),
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 4), _series, false), Times.Once());
        }

        [Test]
        public void should_not_scan_subfolders_that_start_with_period()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, ".@__thumb", "file1.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, ".@__THUMB", "file2.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, ".hidden", "file2.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", "Chapter 01.cbz").AsOsAgnostic()
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _series, false), Times.Once());
        }

        [Test]
        public void should_scan_files_that_start_with_period()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, "Volume 1", ".Chapter 01.cbz").AsOsAgnostic()
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _series, false), Times.Once());
        }

        [Test]
        public void should_not_scan_subfolder_of_volume_folder_that_starts_with_a_period()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, "Volume 1", ".@__thumb", "file1.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", ".@__THUMB", "file2.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", ".hidden", "file2.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", ".AppleDouble", "Chapter 01.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", "Chapter 01.cbz").AsOsAgnostic()
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _series, false), Times.Once());
        }

        [Test]
        public void should_not_scan_Synology_eaDir()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, "@eaDir", "file1.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", "Chapter 01.cbz").AsOsAgnostic()
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _series, false), Times.Once());
        }

        [Test]
        public void should_not_scan_thumb_folder()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, ".@__thumb", "file1.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", "Chapter 01.cbz").AsOsAgnostic()
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _series, false), Times.Once());
        }

        [Test]
        public void should_scan_dot_prefixed_folder()
        {
            _series.Path = @"C:\Test\Series\.series-title".AsOsAgnostic();

            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, "Volume 1", "file1.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Volume 1", "Chapter 01.cbz").AsOsAgnostic()
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 2), _series, false), Times.Once());
        }

        [Test]
        public void should_exclude_inline_extra_files()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, "Series Title Chapter 01.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "Bonus Art-other.cbz").AsOsAgnostic()
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _series, false), Times.Once());
        }

        [Test]
        public void should_exclude_osx_metadata_files()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_series.Path, "._The Status Quo Combustion Chapter 24.cbz").AsOsAgnostic(),
                           Path.Combine(_series.Path, "The Status Quo Combustion Chapter 24.cbz").AsOsAgnostic()
                       });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _series, false), Times.Once());
        }

        [Test]
        public void should_not_scan_excluded_files()
        {
            GivenSeriesFolder();

            GivenFiles(new List<string>
            {
                Path.Combine(_series.Path, ".DS_Store").AsOsAgnostic(),
                Path.Combine(_series.Path, ".unmanic").AsOsAgnostic(),
                Path.Combine(_series.Path, ".unmanic.part").AsOsAgnostic(),
                Path.Combine(_series.Path, "The Status Quo Combustion Chapter 24.cbz").AsOsAgnostic()
            });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.Count == 1), _series, false), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.Is<SeriesScannedEvent>(c => c.Series != null && c.PossibleExtraFiles.Count == 0)), Times.Once());
        }

        [Test]
        public void should_scan_comic_folders_as_media()
        {
            GivenSeriesFolder();

            var comicFolder = Path.Combine(_series.Path, "Volume 1", "Series c001");

            GivenFiles(new List<string>
            {
                Path.Combine(comicFolder, "001.jpg"),
                Path.Combine(comicFolder, "002.png"),
                Path.Combine(comicFolder, "ComicInfo.xml"),
                Path.Combine(comicFolder, "credits.txt"),
                Path.Combine(comicFolder, "bonus", "sketch.jpg"),
                Path.Combine(_series.Path, "Volume 1", "Series c002.cbz"),
                Path.Combine(_series.Path, "Volume 1", "cover.jpg"),
                Path.Combine(_series.Path, "poster.jpg")
            });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.OrderBy(p => p).SequenceEqual(new[] { Path.Combine(_series.Path, "Volume 1", "Series c002.cbz"), comicFolder }.OrderBy(p => p))), _series, false), Times.Once());
        }

        [Test]
        public void should_not_offer_comic_folder_contents_as_extra_files()
        {
            var comicFolder = Path.Combine(_series.Path, "Series c001");

            GivenFiles(new List<string>
            {
                Path.Combine(comicFolder, "001.jpg"),
                Path.Combine(comicFolder, "credits.txt"),
                Path.Combine(_series.Path, "Series c001.nfo")
            });

            Subject.GetNonMediaFiles(_series.Path).Should().Equal(Path.Combine(_series.Path, "Series c001.nfo"));
        }

        [Test]
        public void should_not_treat_folder_with_comics_below_as_comic_folder()
        {
            GivenSeriesFolder();

            var chapter = Path.Combine(_series.Path, "Volume 1", "Chapters", "Series c001.cbz");

            GivenFiles(new List<string>
            {
                Path.Combine(_series.Path, "Volume 1", "cover.jpg"),
                chapter
            });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(new[] { chapter })), _series, false), Times.Once());
        }

        [Test]
        public void should_prefer_named_comic_folders_over_parent_with_cover()
        {
            GivenSeriesFolder();

            var chapter = Path.Combine(_series.Path, "Volume 01", "Series c001.cbf");

            GivenFiles(new List<string>
            {
                Path.Combine(_series.Path, "Volume 01", "cover.jpg"),
                Path.Combine(chapter, "001.jpg"),
                Path.Combine(chapter, "002.jpg")
            });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(new[] { chapter })), _series, false), Times.Once());
        }

        [Test]
        public void should_keep_unnamed_subfolder_as_part_of_comic_folder()
        {
            GivenSeriesFolder();

            var comic = Path.Combine(_series.Path, "Series c001");

            GivenFiles(new List<string>
            {
                Path.Combine(comic, "001.jpg"),
                Path.Combine(comic, "bonus", "sketch.jpg")
            });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(new[] { comic })), _series, false), Times.Once());
        }

        [Test]
        public void should_keep_named_comic_folder_with_archive_extra()
        {
            GivenSeriesFolder();

            var chapter = Path.Combine(_series.Path, "Series c001.cbf");

            GivenFiles(new List<string>
            {
                Path.Combine(chapter, "001.jpg"),
                Path.Combine(chapter, "extras", "bonus.cbz")
            });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(new[] { chapter })), _series, false), Times.Once());
        }

        [Test]
        public void should_not_treat_parent_of_named_comic_folder_as_comic()
        {
            GivenSeriesFolder();

            var chapter = Path.Combine(_series.Path, "Volume 01", "Series c001.cbf");

            GivenFiles(new List<string>
            {
                Path.Combine(_series.Path, "Volume 01", "cover.jpg"),
                Path.Combine(chapter, "pages", "001.jpg")
            });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(new[] { chapter })), _series, false), Times.Once());
        }

        [Test]
        public void should_treat_metadata_folder_with_chapter_subfolders_as_one_comic()
        {
            GivenSeriesFolder();

            var volume = Path.Combine(_series.Path, "Vol 01");

            GivenFiles(new List<string>
            {
                Path.Combine(volume, "ComicInfo.xml"),
                Path.Combine(volume, "cover.jpg"),
                Path.Combine(volume, "Chapter 1", "001.jpg"),
                Path.Combine(volume, "Chapter 2", "001.jpg")
            });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(new[] { volume })), _series, false), Times.Once());
        }

        [Test]
        public void should_prefer_metadata_folder_over_parent_with_cover()
        {
            GivenSeriesFolder();

            var main = Path.Combine(_series.Path, "Vol 01", "Main");

            GivenFiles(new List<string>
            {
                Path.Combine(_series.Path, "Vol 01", "cover.jpg"),
                Path.Combine(main, "MetronInfo.xml"),
                Path.Combine(main, "001.jpg")
            });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(new[] { main })), _series, false), Times.Once());
        }

        [Test]
        public void should_not_treat_metadata_folder_with_comic_files_as_comic_folder()
        {
            GivenSeriesFolder();

            var chapter = Path.Combine(_series.Path, "Volume 01", "Series c001.cbz");

            GivenFiles(new List<string>
            {
                Path.Combine(_series.Path, "Volume 01", "ComicInfo.xml"),
                Path.Combine(_series.Path, "Volume 01", "cover.jpg"),
                chapter
            });

            Subject.Scan(_series);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(v => v.GetImportDecisions(It.Is<List<string>>(l => l.SequenceEqual(new[] { chapter })), _series, false), Times.Once());
        }

        private string GivenUpgradeBackup(string fileName, bool tracked, bool destinationExists)
        {
            GivenSeriesFolder();
            GivenFiles(new List<string>());

            var backupFolder = Path.Combine(_series.Path, ".ocularr-upgrade-0123456789abcdef0123456789abcdef");
            var source = Path.Combine(backupFolder, fileName);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetDirectories(_series.Path))
                  .Returns(new[] { backupFolder });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(backupFolder, false))
                  .Returns(new[] { source });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(Path.Combine(_series.Path, fileName)))
                  .Returns(destinationExists);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesBySeries(It.IsAny<int>()))
                  .Returns(tracked ? new List<WorkFile> { new WorkFile { RelativePath = fileName } } : new List<WorkFile>());

            return source;
        }

        [Test]
        public void should_restore_tracked_upgrade_backup()
        {
            var source = GivenUpgradeBackup("c001.cbz", true, false);

            Subject.Scan(_series);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.MoveFile(source, Path.Combine(_series.Path, "c001.cbz"), It.IsAny<bool>()), Times.Once());
        }

        [TestCase(true, true)]
        [TestCase(false, false)]
        public void should_keep_upgrade_backup_when_destination_is_taken_or_untracked(bool tracked, bool destinationExists)
        {
            GivenUpgradeBackup("c001.cbz", tracked, destinationExists);

            Subject.Scan(_series);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase(2, true)]
        [TestCase(0, false)]
        public void should_remove_only_stale_partial_files(int hoursOld, bool removed)
        {
            GivenSeriesFolder();
            GivenFiles(new List<string>());

            var partial = Path.Combine(_series.Path, "c001.cbz.0123456789abcdef0123456789abcdef.partial");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(_series.Path, false))
                  .Returns(new[] { partial, Path.Combine(_series.Path, "notes.partial") });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileGetLastWrite(partial))
                  .Returns(System.DateTime.UtcNow.AddHours(-hoursOld).AddMinutes(-1));

            Subject.Scan(_series);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFile(partial), removed ? Times.Once() : Times.Never());

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFile(Path.Combine(_series.Path, "notes.partial")), Times.Never());
        }

        [Test]
        public void should_skip_scan_when_recovery_fails()
        {
            var source = GivenUpgradeBackup("c001.cbz", true, false);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.MoveFile(source, It.IsAny<string>(), It.IsAny<bool>()))
                  .Throws(new IOException("Access denied"));

            Subject.Scan(_series);

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<Series>(), It.IsAny<List<string>>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
