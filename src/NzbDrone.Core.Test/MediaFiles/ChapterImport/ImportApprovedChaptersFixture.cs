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
using NzbDrone.Core.Works;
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
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWork(It.IsAny<int>()))
                  .Returns(new List<WorkFile>());

            _rejectedDecisions = new List<ImportDecision>();
            _approvedDecisions = new List<ImportDecision>();

            var outputPath = @"C:\Test\Unsorted\Manga\30.Series.Title.V01C01".AsOsAgnostic();

            var series = Builder<Series>.CreateNew()
                                        .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                                        .With(s => s.Path = @"C:\Test\Comic\30 Series Title".AsOsAgnostic())
                                        .Build();

            var chapters = Builder<Work>.CreateListOfSize(5)
                                        .Build();

            _rejectedDecisions.Add(new ImportDecision(new LocalWork(), new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")));
            _rejectedDecisions.Add(new ImportDecision(new LocalWork(), new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")));
            _rejectedDecisions.Add(new ImportDecision(new LocalWork(), new ImportRejection(ImportRejectionReason.Unknown, "Rejected!")));
            _rejectedDecisions.ForEach(r => r.LocalWork.FileChapterInfo = new ParsedWorkInfo());

            foreach (var chapter in chapters)
            {
                _approvedDecisions.Add(new ImportDecision(
                                           new LocalWork
                                           {
                                               Series = series,
                                               Works = new List<Work> { chapter },
                                               Path = Path.Combine(series.Path, "30 Series Title - V01S01 - Pilot.pdf"),
                                               Quality = new QualityModel(Quality.HybridMQ),
                                               ReleaseGroup = "DRONE",
                                               FileChapterInfo = new ParsedWorkInfo()
                                           }));
            }

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Setup(s => s.UpgradeWorkFile(It.IsAny<WorkFile>(), It.IsAny<LocalWork>(), It.IsAny<bool>()))
                  .Returns(new WorkFileMoveResult());

            Mocker.GetMock<IHistoryService>()
                .Setup(x => x.FindByDownloadId(It.IsAny<string>()))
                .Returns(new List<WorkHistory>());

            Mocker.SetConstant<IChapterPartGroupingService>(new ChapterPartGroupingService(TestLogger));

            _downloadClientItem = Builder<DownloadClientItem>.CreateNew()
                .With(d => d.OutputPath = new OsPath(outputPath))
                .Build();
        }

        private void GivenNewDownload()
        {
            _approvedDecisions.ForEach(a => a.LocalWork.Path = Path.Combine(_downloadClientItem.OutputPath.ToString(), Path.GetFileName(a.LocalWork.Path)));
        }

        private void GivenExistingFileOnDisk()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(new List<WorkFile>());
        }

        [Test]
        public void should_not_import_any_if_there_are_no_approved_decisions()
        {
            Subject.Import(_rejectedDecisions, false).Where(i => i.Result == ImportResultType.Imported).Should().BeEmpty();

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.IsAny<WorkFile>()), Times.Never());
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
            all.Add(new ImportDecision(_approvedDecisions.First().LocalWork));

            var result = Subject.Import(all, false);

            result.Where(i => i.Result == ImportResultType.Imported).Should().HaveCount(_approvedDecisions.Count);
        }

        [Test]
        public void should_move_new_downloads()
        {
            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeWorkFile(It.IsAny<WorkFile>(), _approvedDecisions.First().LocalWork, false),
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
        public void should_report_failure_when_adding_upgraded_file_fails()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Add(It.IsAny<WorkFile>()))
                  .Throws(new IOException("database is locked"));

            var result = Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true);

            result.Should().ContainSingle(r => r.Result == ImportResultType.Skipped && r.Errors.Contains("Failed to import chapter"));

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeWorkFile(It.IsAny<WorkFile>(), _approvedDecisions.First().LocalWork, false), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<ChapterImportedEvent>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_move_existing_files()
        {
            GivenExistingFileOnDisk();

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, false);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeWorkFile(It.IsAny<WorkFile>(), _approvedDecisions.First().LocalWork, false),
                          Times.Never());
        }

        [Test]
        public void should_import_larger_files_first()
        {
            GivenExistingFileOnDisk();

            var fileDecision = _approvedDecisions.First();
            fileDecision.LocalWork.Size = 1.Gigabytes();

            var sampleDecision = new ImportDecision(
                new LocalWork
                {
                    Series = fileDecision.LocalWork.Series,
                    Works = new List<Work> { fileDecision.LocalWork.Works.First() },
                    Path = @"C:\Test\Series\30 Series Title\30 Series Title - Vol.01Ch.01 - Pilot.cb7".AsOsAgnostic(),
                    Quality = new QualityModel(Quality.HybridMQ),
                    Size = 80.Megabytes()
                });

            var all = new List<ImportDecision>();
            all.Add(fileDecision);
            all.Add(sampleDecision);

            var results = Subject.Import(all, false);

            results.Should().HaveCount(all.Count);
            results.Should().ContainSingle(d => d.Result == ImportResultType.Imported);
            results.Should().ContainSingle(d => d.Result == ImportResultType.Imported && d.ImportDecision.LocalWork.Size == fileDecision.LocalWork.Size);
        }

        [Test]
        public void should_copy_when_cannot_move_files_downloads()
        {
            GivenNewDownload();
            _downloadClientItem.Title = "30.Series.Title.V01C01";
            _downloadClientItem.CanMoveFiles = false;

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeWorkFile(It.IsAny<WorkFile>(), _approvedDecisions.First().LocalWork, true), Times.Once());
        }

        [Test]
        public void should_use_override_importmode()
        {
            GivenNewDownload();
            _downloadClientItem.Title = "30.Series.Title.V01C01";
            _downloadClientItem.CanMoveFiles = false;

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem, ImportMode.Move);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeWorkFile(It.IsAny<WorkFile>(), _approvedDecisions.First().LocalWork, false), Times.Once());
        }

        [Test]
        public void should_use_file_name_only_for_download_client_item_without_a_job_folder()
        {
            var fileName = "Series.Title.V01C01.720p.HDTV.x264-Ocularr.epub";
            var path = Path.Combine(@"C:\Test\Unsorted\Manga\".AsOsAgnostic(), fileName);

            _downloadClientItem.OutputPath = new OsPath(path);
            _approvedDecisions.First().LocalWork.Path = path;

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.OriginalFilePath == fileName)));
        }

        [Test]
        public void should_use_folder_and_file_name_only_for_download_client_item_with_a_job_folder()
        {
            var name = "Series.Title.V01C01.720p.HDTV.x264-Ocularr";
            var outputPath = Path.Combine(@"C:\Test\Unsorted\Manga\".AsOsAgnostic(), name);

            _downloadClientItem.OutputPath = new OsPath(outputPath);
            _approvedDecisions.First().LocalWork.Path = Path.Combine(outputPath, name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.OriginalFilePath == $"{name}\\{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_include_intermediate_folders_for_download_client_item_with_a_job_folder()
        {
            var name = "Series.Title.V01C01.720p.HDTV.x264-Ocularr";
            var outputPath = Path.Combine(@"C:\Test\Unsorted\Comic\".AsOsAgnostic(), name);

            _downloadClientItem.OutputPath = new OsPath(outputPath);
            _approvedDecisions.First().LocalWork.Path = Path.Combine(outputPath, "subfolder", name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.OriginalFilePath == $"{name}\\subfolder\\{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_use_folder_info_release_title_to_find_relative_path()
        {
            var name = "Series.Title.V01C01.720p.HDTV.x264-Ocularr";
            var outputPath = Path.Combine(@"C:\Test\Unsorted\Manga\".AsOsAgnostic(), name);
            var localWork = _approvedDecisions.First().LocalWork;

            localWork.FolderChapterInfo = new ParsedWorkInfo { ReleaseTitle = name };
            localWork.Path = Path.Combine(outputPath, "subfolder", name + ".cbr");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, null);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.OriginalFilePath == $"{name}\\subfolder\\{name}.cbr".AsOsAgnostic())));
        }

        [Test]
        public void should_get_relative_path_when_there_is_no_grandparent_windows()
        {
            WindowsOnly();

            var name = "Series.Title.V01C01.720p.HDTV.x264-Ocularr";
            var outputPath = @"C:\";
            var localWork = _approvedDecisions.First().LocalWork;

            localWork.FolderChapterInfo = new ParsedWorkInfo { ReleaseTitle = name };
            localWork.Path = Path.Combine(outputPath, name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, null);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.OriginalFilePath == $"{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_get_relative_path_when_there_is_no_grandparent_mono()
        {
            PosixOnly();

            var name = "Series.Title.V01C01.720p.HDTV.x264-Ocularr";
            var outputPath = "/";
            var localWork = _approvedDecisions.First().LocalWork;

            localWork.FolderChapterInfo = new ParsedWorkInfo { ReleaseTitle = name };
            localWork.Path = Path.Combine(outputPath, name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, null);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.OriginalFilePath == $"{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_get_relative_path_when_there_is_no_grandparent_for_UNC_path()
        {
            WindowsOnly();

            var name = "Series.Title.V01C01.720p.HDTV.x264-Ocularr";
            var outputPath = @"\\server\share";
            var localWork = _approvedDecisions.First().LocalWork;

            localWork.FolderChapterInfo = new ParsedWorkInfo { ReleaseTitle = name };
            localWork.Path = Path.Combine(outputPath, name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, null);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.OriginalFilePath == $"{name}.epub")));
        }

        [Test]
        public void should_use_folder_info_release_title_to_find_relative_path_when_file_is_not_in_download_client_item_output_directory()
        {
            var name = "Series.Title.V01C01.720p.HDTV.x264-Ocularr";
            var outputPath = Path.Combine(@"C:\Test\Unsorted\Manga\".AsOsAgnostic(), name);
            var localWork = _approvedDecisions.First().LocalWork;

            _downloadClientItem.OutputPath = new OsPath(Path.Combine(@"C:\Test\Unsorted\Comic-Other\".AsOsAgnostic(), name));
            localWork.FolderChapterInfo = new ParsedWorkInfo { ReleaseTitle = name };
            localWork.Path = Path.Combine(outputPath, "subfolder", name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.OriginalFilePath == $"{name}\\subfolder\\{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_delete_existing_metadata_files_with_the_same_path()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(Builder<WorkFile>.CreateListOfSize(1).BuildList());

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, false);

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Delete(It.IsAny<WorkFile>(), DeleteMediaFileReason.ManualOverride), Times.Once());
        }

        [Test]
        public void should_use_folder_info_release_title_to_find_relative_path_when_download_client_item_has_an_empty_output_path()
        {
            var name = "Series.Title.V01C01.720p.HDTV.x264-Ocularr";
            var outputPath = Path.Combine(@"C:\Test\Unsorted\Manga\".AsOsAgnostic(), name);
            var localWork = _approvedDecisions.First().LocalWork;

            _downloadClientItem.OutputPath = default(OsPath);
            localWork.FolderChapterInfo = new ParsedWorkInfo { ReleaseTitle = name };
            localWork.Path = Path.Combine(outputPath, "subfolder", name + ".epub");

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true, _downloadClientItem);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.OriginalFilePath == $"{name}\\subfolder\\{name}.epub".AsOsAgnostic())));
        }

        [Test]
        public void should_include_scene_name_with_new_downloads()
        {
            var firstDecision = _approvedDecisions.First();
            firstDecision.LocalWork.SceneName = "Series.Title.V01C01.dvdrip-DRONE";

            Subject.Import(new List<ImportDecision> { _approvedDecisions.First() }, true);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeWorkFile(It.Is<WorkFile>(e => e.SceneName == firstDecision.LocalWork.SceneName), _approvedDecisions.First().LocalWork, false),
                      Times.Once());
        }

        [Test]
        public void should_import_lone_chapter_part_with_known_total()
        {
            GivenExistingFileOnDisk();

            var chapterPartDecision = _approvedDecisions.First();
            chapterPartDecision.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part 1.cbz".AsOsAgnostic();
            chapterPartDecision.LocalWork.FileChapterInfo = new ParsedWorkInfo
            {
                IsChapterPart = true,
                ChapterPart = 1,
                ChapterPartTotal = 2,
                ChapterNumbers = [1]
            };

            var results = Subject.Import(new List<ImportDecision> { chapterPartDecision }, false);

            results.Should().ContainSingle().Which.Result.Should().Be(ImportResultType.Imported);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.IsChapterPart && c.ChapterPart == 1 && c.ChapterPartTotal == 2)), Times.Once());
        }

        [Test]
        public void should_import_incomplete_chapter_part_group_already_in_series_folder()
        {
            GivenExistingFileOnDisk();

            var chapterPartDecision = _approvedDecisions.First();
            chapterPartDecision.LocalWork.ExistingFile = true;
            chapterPartDecision.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part 1.cbz".AsOsAgnostic();
            chapterPartDecision.LocalWork.FileChapterInfo = new ParsedWorkInfo
            {
                IsChapterPart = true,
                ChapterPart = 1,
                ChapterPartTotal = 2,
                ChapterNumbers = [1]
            };

            var results = Subject.Import(new List<ImportDecision> { chapterPartDecision }, false);

            results.Should().ContainSingle();
            results.Single().Result.Should().Be(ImportResultType.Imported);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.IsChapterPart && c.ChapterPart == 1 && c.ChapterPartTotal == 2)), Times.Once());
        }

        [Test]
        public void should_import_incomplete_chapter_part_group_from_series_folder_for_new_download()
        {
            GivenExistingFileOnDisk();

            var chapterPartDecision = _approvedDecisions.First();
            chapterPartDecision.LocalWork.ExistingFile = true;
            chapterPartDecision.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part 1.cbz".AsOsAgnostic();
            chapterPartDecision.LocalWork.FileChapterInfo = new ParsedWorkInfo
            {
                IsChapterPart = true,
                ChapterPart = 1,
                ChapterPartTotal = 2,
                ChapterNumbers = [1]
            };

            var results = Subject.Import(new List<ImportDecision> { chapterPartDecision }, true);

            results.Single().Result.Should().Be(ImportResultType.Imported);
        }

        [Test]
        public void should_import_complete_chapter_part_group()
        {
            GivenExistingFileOnDisk();

            var chapterPart1 = _approvedDecisions[0];
            chapterPart1.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part 1.cbz".AsOsAgnostic();
            chapterPart1.LocalWork.FileChapterInfo = new ParsedWorkInfo
            {
                IsChapterPart = true,
                ChapterPart = 1,
                ChapterPartTotal = 2,
                ChapterNumbers = [1],
                ReleaseGroup = "DRONE"
            };
            chapterPart1.LocalWork.ReleaseGroup = "DRONE";

            var chapterPart2 = _approvedDecisions[1];
            chapterPart2.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part 2.cbz".AsOsAgnostic();
            chapterPart2.LocalWork.FileChapterInfo = new ParsedWorkInfo
            {
                IsChapterPart = true,
                ChapterPart = 2,
                ChapterPartTotal = 2,
                ChapterNumbers = [1],
                ReleaseGroup = "DRONE"
            };
            chapterPart2.LocalWork.ReleaseGroup = "DRONE";

            chapterPart1.LocalWork.Works = [new Work { Id = 1001, Number = 1 }];
            chapterPart2.LocalWork.Works = [new Work { Id = 1001, Number = 1 }];

            var results = Subject.Import(new List<ImportDecision> { chapterPart1, chapterPart2 }, false);

            results.Should().HaveCount(2);
            results.Should().OnlyContain(r => r.Result == ImportResultType.Imported);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.IsChapterPart && c.ChapterPart == 1 && c.ChapterPartTotal == 2)), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.Is<WorkFile>(c => c.IsChapterPart && c.ChapterPart == 2 && c.ChapterPartTotal == 2)), Times.Once());
        }

        [Test]
        public void should_import_single_chapter_part_when_other_parts_are_in_library()
        {
            GivenExistingFileOnDisk();

            var chapterPart = _approvedDecisions[0];
            chapterPart.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part 1.cbz".AsOsAgnostic();
            chapterPart.LocalWork.FileChapterInfo = new ParsedWorkInfo
            {
                IsChapterPart = true,
                ChapterPart = 1,
                ChapterPartTotal = 2,
                ChapterNumbers = [1],
                ReleaseGroup = "DRONE"
            };
            chapterPart.LocalWork.ReleaseGroup = "DRONE";
            chapterPart.LocalWork.Works = [new Work { Id = 1001, Number = 1 }];

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWork(1001))
                  .Returns(new List<WorkFile> { new WorkFile { IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 2, ReleaseGroup = "DRONE" } });

            var results = Subject.Import(new List<ImportDecision> { chapterPart }, false);

            results.Should().ContainSingle().Which.Result.Should().Be(ImportResultType.Imported);
        }

        [Test]
        public void should_import_part_next_to_library_part_of_unknown_total()
        {
            GivenExistingFileOnDisk();

            var chapterPart = _approvedDecisions[0];
            chapterPart.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part 1.cbz".AsOsAgnostic();
            chapterPart.LocalWork.FileChapterInfo = new ParsedWorkInfo
            {
                IsChapterPart = true,
                ChapterPart = 1,
                ChapterPartTotal = 2,
                ChapterNumbers = [1],
                ReleaseGroup = "DRONE"
            };
            chapterPart.LocalWork.ReleaseGroup = "DRONE";
            chapterPart.LocalWork.Works = [new Work { Id = 1001, Number = 1 }];

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWork(1001))
                  .Returns(new List<WorkFile> { new WorkFile { IsChapterPart = true, ChapterPart = 2, ReleaseGroup = "DRONE" } });

            var results = Subject.Import(new List<ImportDecision> { chapterPart }, false);

            results.Should().ContainSingle().Which.Result.Should().Be(ImportResultType.Imported);
        }

        [Test]
        public void should_not_complete_replacement_set_with_old_library_parts()
        {
            GivenExistingFileOnDisk();

            var chapterPart = _approvedDecisions[0];
            chapterPart.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part 1.cbz".AsOsAgnostic();
            chapterPart.LocalWork.FileChapterInfo = new ParsedWorkInfo
            {
                IsChapterPart = true,
                ChapterPart = 1,
                ChapterPartTotal = 2,
                ChapterNumbers = [1],
                ReleaseGroup = "DRONE"
            };
            chapterPart.LocalWork.ReleaseGroup = "DRONE";
            chapterPart.LocalWork.Works = [new Work { Id = 1001, Number = 1 }];

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWork(1001))
                  .Returns(new List<WorkFile>
                  {
                      new WorkFile { IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2, ReleaseGroup = "OLD" },
                      new WorkFile { IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 2, ReleaseGroup = "OLD" }
                  });

            var results = Subject.Import(new List<ImportDecision> { chapterPart }, false);

            results.Should().ContainSingle().Which.Result.Should().NotBe(ImportResultType.Imported);
        }

        [Test]
        public void should_not_count_chapter_parts_of_another_series()
        {
            GivenExistingFileOnDisk();

            var chapterPart = _approvedDecisions[0];
            chapterPart.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part 1.cbz".AsOsAgnostic();
            chapterPart.LocalWork.FileChapterInfo = new ParsedWorkInfo
            {
                IsChapterPart = true,
                ChapterPart = 1,
                ChapterPartTotal = 2,
                ChapterNumbers = [1],
                ReleaseGroup = "DRONE"
            };
            chapterPart.LocalWork.ReleaseGroup = "DRONE";
            chapterPart.LocalWork.Works = [new Work { Id = 1001, Number = 1, SeriesId = 5 }];

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWork(1001))
                  .Returns(new List<WorkFile>
                  {
                      new WorkFile { SeriesId = 6, IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2, ReleaseGroup = "OLD" },
                      new WorkFile { SeriesId = 6, IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 2, ReleaseGroup = "OLD" }
                  });

            var results = Subject.Import(new List<ImportDecision> { chapterPart }, false);

            results.Should().ContainSingle().Which.Result.Should().Be(ImportResultType.Imported);
        }

        [Test]
        public void should_skip_lone_chapter_part_without_total()
        {
            GivenExistingFileOnDisk();

            var chapterPart = _approvedDecisions[0];
            chapterPart.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - Chapter 1.1.cbz".AsOsAgnostic();
            chapterPart.LocalWork.FileChapterInfo = new ParsedWorkInfo { IsChapterPart = true, IsDecimalChapterPart = true, ChapterPart = 1, ChapterNumbers = [1] };
            chapterPart.LocalWork.Works = [new Work { Id = 1001, Number = 1 }];

            var results = Subject.Import(new List<ImportDecision> { chapterPart }, true);

            results.Should().ContainSingle().Which.Result.Should().Be(ImportResultType.Skipped);
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.IsAny<WorkFile>()), Times.Never());
        }

        [Test]
        public void should_import_chapter_part_without_total_when_other_part_is_in_library()
        {
            GivenExistingFileOnDisk();

            var chapterPart = _approvedDecisions[0];
            chapterPart.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - Chapter 1.2.cbz".AsOsAgnostic();
            chapterPart.LocalWork.FileChapterInfo = new ParsedWorkInfo { IsChapterPart = true, IsDecimalChapterPart = true, ChapterPart = 2, ChapterNumbers = [1] };
            chapterPart.LocalWork.Works = [new Work { Id = 1001, Number = 1 }];

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWork(1001))
                  .Returns(new List<WorkFile> { new WorkFile { IsChapterPart = true, ChapterPart = 1 } });

            var results = Subject.Import(new List<ImportDecision> { chapterPart }, true);

            results.Should().ContainSingle().Which.Result.Should().Be(ImportResultType.Imported);
        }

        [Test]
        public void should_not_mix_chapter_parts_from_different_releases()
        {
            GivenExistingFileOnDisk();

            var part1 = _approvedDecisions[0];
            part1.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part 1 [A].cbz".AsOsAgnostic();
            part1.LocalWork.FileChapterInfo = new ParsedWorkInfo { IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2, ChapterNumbers = [1], ReleaseGroup = "A" };
            part1.LocalWork.ReleaseGroup = "A";
            part1.LocalWork.Works = [new Work { Id = 1001, Number = 1 }];

            var part2 = _approvedDecisions[1];
            part2.LocalWork.Path = @"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part 2 [B].cbz".AsOsAgnostic();
            part2.LocalWork.FileChapterInfo = new ParsedWorkInfo { IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 2, ChapterNumbers = [1], ReleaseGroup = "B" };
            part2.LocalWork.ReleaseGroup = "B";
            part2.LocalWork.Works = [new Work { Id = 1001, Number = 1 }];

            var results = Subject.Import(new List<ImportDecision> { part1, part2 }, true);

            results.Count(r => r.Result == ImportResultType.Imported).Should().Be(1);
            results.Should().Contain(r => r.Errors.Contains("Chapter parts come from another release"));
        }

        [Test]
        public void should_import_preferred_complete_set_when_other_release_also_has_set()
        {
            GivenExistingFileOnDisk();

            var parts = new[] { ("A", 1), ("A", 2), ("B", 1), ("B", 2) }.Select((p, i) =>
            {
                var decision = _approvedDecisions[i];
                decision.LocalWork.Path = $@"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part {p.Item2} of 2 [{p.Item1}].cbz".AsOsAgnostic();
                decision.LocalWork.FileChapterInfo = new ParsedWorkInfo { IsChapterPart = true, ChapterPart = p.Item2, ChapterPartTotal = 2, ChapterNumbers = [1], ReleaseGroup = p.Item1 };
                decision.LocalWork.ReleaseGroup = p.Item1;
                decision.LocalWork.Works = [new Work { Id = 1001, Number = 1 }];
                return decision;
            }).ToList();

            var results = Subject.Import(parts, true);

            results.Where(r => r.Result == ImportResultType.Imported).Select(r => r.ImportDecision.LocalWork.ReleaseGroup).Should().Equal("A", "A");
        }

        [Test]
        public void should_prefer_valid_group_over_invalid_larger_group()
        {
            GivenExistingFileOnDisk();

            var parts = new[] { ("A", 1), ("A", 1), ("B", 1) }.Select((p, i) =>
            {
                var decision = _approvedDecisions[i];
                decision.LocalWork.Path = $@"C:\Test\Comic\30 Series Title\30 Series Title - V01C01 - Part {p.Item2} of 2 [{p.Item1}] {i}.cbz".AsOsAgnostic();
                decision.LocalWork.FileChapterInfo = new ParsedWorkInfo { IsChapterPart = true, ChapterPart = p.Item2, ChapterPartTotal = 2, ChapterNumbers = [1], ReleaseGroup = p.Item1 };
                decision.LocalWork.ReleaseGroup = p.Item1;
                decision.LocalWork.Works = [new Work { Id = 1001, Number = 1 }];
                return decision;
            }).ToList();

            var results = Subject.Import(parts, true);

            results.Where(r => r.Result == ImportResultType.Imported).Select(r => r.ImportDecision.LocalWork.ReleaseGroup).Should().Equal("B");
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
