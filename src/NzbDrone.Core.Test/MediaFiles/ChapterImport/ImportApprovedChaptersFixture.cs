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
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class ImportApprovedChaptersFixture : CoreTest<ImportApprovedChapters>
    {
        private List<ImportDecision> _rejectedDecisions;
        private List<ImportDecision> _approvedDecisions;

        private DownloadClientItem _downloadClientItem;

        [SetUp]
        public void Setup()
        {
            _rejectedDecisions = new List<ImportDecision>();
            _approvedDecisions = new List<ImportDecision>();

            var outputPath = @"C:\Test\Unsorted\Manga\30.Rock.V01C01".AsOsAgnostic();

            var series = Builder<Series>.CreateNew()
                                        .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                                        .With(s => s.Path = @"C:\Test\Comic\30 Rock".AsOsAgnostic())
                                        .Build();

            var chapters = Builder<Chapter>.CreateListOfSize(5)
                                           .Build();

            _rejectedDecisions.Add(new ImportDecision(new LocalChapter(), new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")));
            _rejectedDecisions.Add(new ImportDecision(new LocalChapter(), new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")));
            _rejectedDecisions.Add(new ImportDecision(new LocalChapter(), new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")));
            _rejectedDecisions.ForEach(r => r.LocalChapter.FileChapterInfo = new ParsedChapterInfo());

            foreach (var chapter in chapters)
            {
                _approvedDecisions.Add(new ImportDecision(
                                           new LocalChapter
                                           {
                                               Series = series,
                                               Chapters = new List<Chapter> { chapter },
                                               Path = Path.Combine(series.Path, "30 Rock - V01S01 - Pilot.pdf"),
                                               Quality = new QualityModel(Quality.HybridMQ),
                                               ReleaseGroup = "DRONE",
                                               FileChapterInfo = new ParsedChapterInfo()
                                           }));
            }

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Setup(s => s.UpgradeChapterFile(It.IsAny<ChapterFile>(), It.IsAny<LocalChapter>(), It.IsAny<bool>()))
                  .Returns(new ChapterFileMoveResult());

            Mocker.GetMock<IHistoryService>()
                .Setup(x => x.FindByDownloadId(It.IsAny<string>()))
                .Returns(new List<ChapterHistory>());

            Mocker.SetConstant<ISplitChapterGroupingService>(new SplitChapterGroupingService(TestLogger));

            _downloadClientItem = Builder<DownloadClientItem>.CreateNew()
                .With(d => d.OutputPath = new OsPath(outputPath))
                .Build();
        }

        private void GivenNewDownload()
        {
            _approvedDecisions.ForEach(a => a.LocalChapter.Path = Path.Combine(_downloadClientItem.OutputPath.ToString(), Path.GetFileName(a.LocalChapter.Path)));
        }

        private void GivenExistingFileOnDisk()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(new List<ChapterFile>());
        }

        [Test]
        public void should_not_import_any_if_there_are_no_approved_decisions()
        {
            Subject.Import(_rejectedDecisions, false).Where(i => i.Result == ImportResultType.Imported).Should().BeEmpty();

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.IsAny<ChapterFile>()), Times.Never());
        }

        [Test]
        public void should_import_each_approved()
        {
            GivenExistingFileOnDisk();

            Subject.Import(_approvedDecisions, false).Should().HaveCount(5);
        }

        [Test]
        public void should_only_import_approved()
        {
            GivenExistingFileOnDisk();

            var all = new List<ImportDecision>();
            all.AddRange(_rejectedDecisions);
            all.AddRange(_approvedDecisions);

            var result = Subject.Import(all, false);

            result.Should().HaveCount(all.Count);
            result.Where(i => i.Result == ImportResultType.Imported).Should().HaveCount(_approvedDecisions.Count);
        }

        [Test]
        public void should_only_import_each_chapter_once()
        {
            GivenExistingFileOnDisk();

            var all = new List<ImportDecision>();
            all.AddRange(_approvedDecisions);
            all.Add(new ImportDecision(_approvedDecisions.First().LocalChapter));

            var result = Subject.Import(all, false);

            result.Where(i => i.Result == ImportResultType.Imported).Should().HaveCount(_approvedDecisions.Count);
        }

        [Test]
        public void should_move_new_downloads()
        {
            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeChapterFile(It.IsAny<ChapterFile>(), _approvedDecisions.First().LocalChapter, false),
                          Times.Once());
        }

        [Test]
        public void should_publish_ChapterImportedEvent_for_new_downloads()
        {
            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true);

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.IsAny<ChapterImportedEvent>()), Times.Once());
        }

        [Test]
        public void should_not_move_existing_files()
        {
            GivenExistingFileOnDisk();

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, false);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeChapterFile(It.IsAny<ChapterFile>(), _approvedDecisions.First().LocalChapter, false),
                          Times.Never());
        }

        [Test]
        public void should_import_larger_files_first()
        {
            GivenExistingFileOnDisk();

            var fileDecision = _approvedDecisions.First();
            fileDecision.LocalChapter.Size = 1.Gigabytes();

            var sampleDecision = new ImportDecision(
                new LocalChapter
                {
                    Series = fileDecision.LocalChapter.Series,
                    Chapters = new List<Chapter> { fileDecision.LocalChapter.Chapters.First() },
                    Path = @"C:\Test\Series\30 Rock\30 Rock - Vol.01Ch.01 - Pilot.cb7".AsOsAgnostic(),
                    Quality = new QualityModel(Quality.HybridMQ),
                    Size = 80.Megabytes()
                });

            var all = new List<ImportDecision>();
            all.Add(fileDecision);
            all.Add(sampleDecision);

            var results = Subject.Import(all, false);

            results.Should().HaveCount(all.Count);
            results.Should().ContainSingle(d => d.Result == ImportResultType.Imported);
            results.Should().ContainSingle(d => d.Result == ImportResultType.Imported && d.ImportDecision.LocalChapter.Size == fileDecision.LocalChapter.Size);
        }

        [Test]
        public void should_copy_when_cannot_move_files_downloads()
        {
            GivenNewDownload();
            _downloadClientItem.Title = "30.Rock.V01C01";
            _downloadClientItem.CanMoveFiles = false;

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeChapterFile(It.IsAny<ChapterFile>(), _approvedDecisions.First().LocalChapter, true), Times.Once());
        }

        [Test]
        public void should_use_override_importmode()
        {
            GivenNewDownload();
            _downloadClientItem.Title = "30.Rock.V01C01";
            _downloadClientItem.CanMoveFiles = false;

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem, ImportMode.Move);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeChapterFile(It.IsAny<ChapterFile>(), _approvedDecisions.First().LocalChapter, false), Times.Once());
        }

        [Test]
        public void should_use_file_name_only_for_download_client_item_without_a_job_folder()
        {
            var fileName = "Series.Title.V01C01.720p.HDTV.x264-Sonarr.epub";
            var path = Path.Combine(@"C:\Test\Unsorted\Manga\".AsOsAgnostic(), fileName);

            _downloadClientItem.OutputPath = new OsPath(path);
            _approvedDecisions.First().LocalChapter.Path = path;

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<ChapterFile>(c => c.OriginalFilePath == fileName)));
        }

        [Test]
        public void should_use_folder_and_file_name_only_for_download_client_item_with_a_job_folder()
        {
            var name = "Series.Title.V01C01.720p.HDTV.x264-Sonarr";
            var outputPath = Path.Combine(@"C:\Test\Unsorted\Manga\".AsOsAgnostic(), name);

            _downloadClientItem.OutputPath = new OsPath(outputPath);
            _approvedDecisions.First().LocalChapter.Path = Path.Combine(outputPath, name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<ChapterFile>(c => c.OriginalFilePath == $"{name}\\{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_include_intermediate_folders_for_download_client_item_with_a_job_folder()
        {
            var name = "Series.Title.V01C01.720p.HDTV.x264-Sonarr";
            var outputPath = Path.Combine(@"C:\Test\Unsorted\Comic\".AsOsAgnostic(), name);

            _downloadClientItem.OutputPath = new OsPath(outputPath);
            _approvedDecisions.First().LocalChapter.Path = Path.Combine(outputPath, "subfolder", name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<ChapterFile>(c => c.OriginalFilePath == $"{name}\\subfolder\\{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_use_folder_info_release_title_to_find_relative_path()
        {
            var name = "Series.Title.V01C01.720p.HDTV.x264-Sonarr";
            var outputPath = Path.Combine(@"C:\Test\Unsorted\Manga\".AsOsAgnostic(), name);
            var localChapter = _approvedDecisions.First().LocalChapter;

            localChapter.FolderChapterInfo = new ParsedChapterInfo { ReleaseTitle = name };
            localChapter.Path = Path.Combine(outputPath, "subfolder", name + ".cbr");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, null);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<ChapterFile>(c => c.OriginalFilePath == $"{name}\\subfolder\\{name}.cbr".AsOsAgnostic())));
        }

        [Test]
        public void should_get_relative_path_when_there_is_no_grandparent_windows()
        {
            WindowsOnly();

            var name = "Series.Title.V01C01.720p.HDTV.x264-Sonarr";
            var outputPath = @"C:\";
            var localChapter = _approvedDecisions.First().LocalChapter;

            localChapter.FolderChapterInfo = new ParsedChapterInfo { ReleaseTitle = name };
            localChapter.Path = Path.Combine(outputPath, name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, null);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<ChapterFile>(c => c.OriginalFilePath == $"{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_get_relative_path_when_there_is_no_grandparent_mono()
        {
            PosixOnly();

            var name = "Series.Title.V01C01.720p.HDTV.x264-Sonarr";
            var outputPath = "/";
            var localChapter = _approvedDecisions.First().LocalChapter;

            localChapter.FolderChapterInfo = new ParsedChapterInfo { ReleaseTitle = name };
            localChapter.Path = Path.Combine(outputPath, name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, null);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<ChapterFile>(c => c.OriginalFilePath == $"{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_get_relative_path_when_there_is_no_grandparent_for_UNC_path()
        {
            WindowsOnly();

            var name = "Series.Title.V01C01.720p.HDTV.x264-Sonarr";
            var outputPath = @"\\server\share";
            var localChapter = _approvedDecisions.First().LocalChapter;

            localChapter.FolderChapterInfo = new ParsedChapterInfo { ReleaseTitle = name };
            localChapter.Path = Path.Combine(outputPath, name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, null);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<ChapterFile>(c => c.OriginalFilePath == $"{name}.epub")));
        }

        [Test]
        public void should_use_folder_info_release_title_to_find_relative_path_when_file_is_not_in_download_client_item_output_directory()
        {
            var name = "Series.Title.V01C01.720p.HDTV.x264-Sonarr";
            var outputPath = Path.Combine(@"C:\Test\Unsorted\Manga\".AsOsAgnostic(), name);
            var localChapter = _approvedDecisions.First().LocalChapter;

            _downloadClientItem.OutputPath = new OsPath(Path.Combine(@"C:\Test\Unsorted\Comic-Other\".AsOsAgnostic(), name));
            localChapter.FolderChapterInfo = new ParsedChapterInfo { ReleaseTitle = name };
            localChapter.Path = Path.Combine(outputPath, "subfolder", name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<ChapterFile>(c => c.OriginalFilePath == $"{name}\\subfolder\\{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_delete_existing_metadata_files_with_the_same_path()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(Builder<ChapterFile>.CreateListOfSize(1).BuildList());

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, false);

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Delete(It.IsAny<ChapterFile>(), DeleteMediaFileReason.ManualOverride), Times.Once());
        }

        [Test]
        public void should_use_folder_info_release_title_to_find_relative_path_when_download_client_item_has_an_empty_output_path()
        {
            var name = "Series.Title.V01C01.720p.HDTV.x264-Sonarr";
            var outputPath = Path.Combine(@"C:\Test\Unsorted\Manga\".AsOsAgnostic(), name);
            var localChapter = _approvedDecisions.First().LocalChapter;

            _downloadClientItem.OutputPath = default(OsPath);
            localChapter.FolderChapterInfo = new ParsedChapterInfo { ReleaseTitle = name };
            localChapter.Path = Path.Combine(outputPath, "subfolder", name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<ChapterFile>(c => c.OriginalFilePath == $"{name}\\subfolder\\{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_include_scene_name_with_new_downloads()
        {
            var firstDecision = _approvedDecisions.First();
            firstDecision.LocalChapter.SceneName = "Series.Title.V01C01.dvdrip-DRONE";

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeChapterFile(It.Is<ChapterFile>(e => e.SceneName == firstDecision.LocalChapter.SceneName), _approvedDecisions.First().LocalChapter, false),
                      Times.Once());
        }

        [Test]
        public void should_skip_import_for_incomplete_split_group()
        {
            GivenExistingFileOnDisk();

            var splitDecision = _approvedDecisions.First();
            splitDecision.LocalChapter.Path = @"C:\Test\Comic\30 Rock\30 Rock - V01C01 - Part 1.cbz".AsOsAgnostic();
            splitDecision.LocalChapter.FileChapterInfo = new ParsedChapterInfo
            {
                IsSplitChapter = true,
                SplitPart = 1,
                SplitTotal = 2,
                ChapterNumbers = [1]
            };

            var results = Subject.Import(new List<ImportDecision> { splitDecision }, false);

            results.Should().ContainSingle();
            results.Single().Result.Should().Be(ImportResultType.Skipped);
            results.Single().Errors.Should().Contain("Incomplete split chapter group — not all parts are present");

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.IsAny<ChapterFile>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_import_complete_split_group()
        {
            GivenExistingFileOnDisk();

            var splitPart1 = _approvedDecisions[0];
            splitPart1.LocalChapter.Path = @"C:\Test\Comic\30 Rock\30 Rock - V01C01 - Part 1.cbz".AsOsAgnostic();
            splitPart1.LocalChapter.FileChapterInfo = new ParsedChapterInfo
            {
                IsSplitChapter = true,
                SplitPart = 1,
                SplitTotal = 2,
                ChapterNumbers = [1],
                ReleaseGroup = "DRONE"
            };
            splitPart1.LocalChapter.ReleaseGroup = "DRONE";

            var splitPart2 = _approvedDecisions[1];
            splitPart2.LocalChapter.Path = @"C:\Test\Comic\30 Rock\30 Rock - V01C01 - Part 2.cbz".AsOsAgnostic();
            splitPart2.LocalChapter.FileChapterInfo = new ParsedChapterInfo
            {
                IsSplitChapter = true,
                SplitPart = 2,
                SplitTotal = 2,
                ChapterNumbers = [1],
                ReleaseGroup = "DRONE"
            };
            splitPart2.LocalChapter.ReleaseGroup = "DRONE";

            splitPart1.LocalChapter.Chapters = [new Chapter { Id = 1001, ChapterNumber = 1 }];
            splitPart2.LocalChapter.Chapters = [new Chapter { Id = 1001, ChapterNumber = 1 }];

            var results = Subject.Import(new List<ImportDecision> { splitPart1, splitPart2 }, false);

            results.Where(r => r.Result == ImportResultType.Imported).Should().HaveCount(1);
            results.Where(r => r.Result == ImportResultType.Skipped).Should().ContainSingle();
            results.Single(r => r.Result == ImportResultType.Skipped).Errors.Should().Contain("Chapter has already been imported");

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<ChapterFile>(c => c.IsSplitPart && c.SplitPart == 1 && c.SplitTotal == 2)), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<ChapterFile>(c => c.IsSplitPart && c.SplitPart == 2 && c.SplitTotal == 2)), Times.Never());
        }
    }
}
