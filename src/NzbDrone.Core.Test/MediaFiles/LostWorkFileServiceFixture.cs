using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class LostWorkFileServiceFixture : CoreTest<LostWorkFileService>
    {
        private Series _series;
        private List<Series> _others;
        private WorkFile _workFile;
        private List<WorkFileWork> _fileWorks;
        private List<WorkLink> _links;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Manga".AsOsAgnostic(), SeriesType = SeriesType.Manga };
            _others = new List<Series>
            {
                new Series { Id = 2, Path = @"C:\Test\Magazine".AsOsAgnostic(), SeriesType = SeriesType.Magazine, Monitored = true, Added = new DateTime(2021, 1, 1) },
                new Series { Id = 3, Path = @"C:\Test\Other".AsOsAgnostic(), SeriesType = SeriesType.Manga, Monitored = true, Added = new DateTime(2020, 1, 1) },
                new Series { Id = 4, Path = @"C:\Test\Older".AsOsAgnostic(), SeriesType = SeriesType.Manga, Monitored = true, Added = new DateTime(2019, 1, 1) }
            };

            _workFile = new WorkFile { Id = 20, SeriesId = _series.Id, RelativePath = "Manga - c179.cbz" };
            _fileWorks = new List<WorkFileWork> { new WorkFileWork { Id = 5, WorkFileId = 20, WorkId = 179 } };
            _links = new List<WorkLink> { new WorkLink { SeriesId = 2, WorkId = 179, Monitored = true } };

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns(() => new List<WorkFile> { _workFile });

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(_workFile.Id))
                  .Returns(() => _fileWorks);

            Mocker.GetMock<IWorkLinkRepository>()
                  .Setup(s => s.GetByWorkIds(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _links.Where(l => ids.Contains(l.WorkId)).ToList());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => _others.Where(s => ids.Contains(s.Id)).ToList());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns<int, IEnumerable<int>>((seriesId, ids) => ids.Select(id => new Work { Id = id, SeriesId = seriesId, VolumeNumber = 2016 }).ToList());

            Mocker.GetMock<IMetadataFileService>().Setup(s => s.GetFilesByWorkFile(It.IsAny<int>())).Returns(new List<MetadataFile>());
            Mocker.GetMock<IOtherExtraFileService>().Setup(s => s.GetFilesByWorkFile(It.IsAny<int>())).Returns(new List<OtherExtraFile>());
            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(It.IsAny<int>())).Returns(new SeriesWorks());
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_series.Path)).Returns(true);

            Mocker.SetConstant<ISharedWorkFileTransfer>(Mocker.Resolve<SharedWorkFileTransfer>());
        }

        private void GivenFilesOnDisk()
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetParentFolder(It.IsAny<string>())).Returns<string>(p => Path.GetDirectoryName(p));
        }

        private void Refresh(params int[] removedIds)
        {
            var removed = removedIds.Select(id => new Work { Id = id, SeriesId = _series.Id }).ToList();

            Subject.Handle(new WorkInfoRefreshedEvent(_series, new List<Work>(), new List<Work>(), removed));
        }

        private void VerifyMovedTo(int seriesId)
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Verify(v => v.MoveWorkFile(It.Is<WorkFile>(f => f.Path == Path.Combine(_series.Path, "Manga - c179.cbz")), It.Is<Series>(s => s.Id == seriesId)), Times.Once());

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Update(It.Is<WorkFile>(f => f.Id == 20 && f.SeriesId == seriesId)), Times.Once());
        }

        private bool StagedInTarget(string path)
        {
            var folder = Path.GetFileName(Path.GetDirectoryName(path));

            return Path.GetDirectoryName(Path.GetDirectoryName(path)) == _others[0].Path &&
                   folder.StartsWith(".ocularr-move-") &&
                   Path.GetFileName(path) == "Manga - c179.xml";
        }

        private void VerifyNotMoved()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Verify(v => v.MoveWorkFile(It.IsAny<WorkFile>(), It.IsAny<Series>()), Times.Never());

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Update(It.IsAny<WorkFile>()), Times.Never());
        }

        [Test]
        public void should_move_file_to_magazine_that_still_links_the_work()
        {
            Refresh(179);

            VerifyMovedTo(2);

            Mocker.GetMock<IWorkFileStateService>().Verify(v => v.Recalculate(1), Times.Once());
            Mocker.GetMock<IWorkFileStateService>().Verify(v => v.Recalculate(2), Times.Once());
        }

        [Test]
        public void should_publish_rename_events_for_moved_file()
        {
            Refresh(179);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<WorkFileRenamedEvent>(e => e.Series.Id == 2 && e.OriginalPath == Path.Combine(_series.Path, "Manga - c179.cbz") && e.OriginalRelativePath == "Manga - c179.cbz")), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<SeriesRenamedEvent>(e => e.Series.Id == 2 && e.RenamedFiles.Single().PreviousRelativePath == "Manga - c179.cbz")), Times.Once());
        }

        [Test]
        public void should_publish_one_series_renamed_event_per_target()
        {
            var second = new WorkFile { Id = 21, SeriesId = _series.Id, RelativePath = "Manga - c178.cbz" };
            _links.Add(new WorkLink { SeriesId = 2, WorkId = 178, Monitored = true });

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => new[] { (File: _workFile, WorkId: 179), (File: second, WorkId: 178) }.Where(x => ids.Contains(x.WorkId)).Select(x => x.File).ToList());

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(second.Id))
                  .Returns(new List<WorkFileWork> { new WorkFileWork { Id = 7, WorkFileId = 21, WorkId = 178 } });

            Refresh(178, 179);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<SeriesRenamedEvent>(e => e.Series.Id == 2 && e.RenamedFiles.Count == 2)), Times.Once());

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.RemoveEmptySubfolders(_series.Path), Times.Once());
        }

        [Test]
        public void should_take_volume_number_from_target_series()
        {
            _workFile.VolumeNumber = 18;

            Refresh(179);

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Update(It.Is<WorkFile>(f => f.Id == 20 && f.VolumeNumber == 2016)), Times.Once());
        }

        [Test]
        public void should_keep_extra_file_in_source_series_when_its_move_fails()
        {
            var metadata = new MetadataFile { Id = 3, SeriesId = _series.Id, WorkFileId = 20, RelativePath = "Manga - c179.xml" };

            Mocker.GetMock<IMetadataFileService>()
                  .Setup(s => s.GetFilesByWorkFile(20))
                  .Returns(new List<MetadataFile> { metadata });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(Path.Combine(_series.Path, "Manga - c179.xml")))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()))
                  .Throws(new IOException("destination exists"));

            Refresh(179);

            metadata.SeriesId.Should().Be(_series.Id);

            Mocker.GetMock<IMetadataFileService>()
                  .Verify(v => v.Upsert(It.IsAny<List<MetadataFile>>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_move_file_whose_other_works_were_deleted_entirely()
        {
            _fileWorks.Add(new WorkFileWork { Id = 6, WorkFileId = 20, WorkId = 181 });

            Refresh(179, 181);

            VerifyMovedTo(2);

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Verify(v => v.DeleteMany(It.Is<List<WorkFileWork>>(l => l.Single().WorkId == 181)), Times.Once());
        }

        [Test]
        public void should_keep_batch_when_saving_extra_files_fails()
        {
            Mocker.GetMock<IMetadataFileService>()
                  .Setup(s => s.GetFilesByWorkFile(20))
                  .Throws(new InvalidOperationException("db"));

            Refresh(179);

            VerifyMovedTo(2);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<SeriesRenamedEvent>(e => e.Series.Id == 2)), Times.Once());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_move_extra_file_from_the_series_that_still_owns_it()
        {
            var owner = new Series { Id = 5, Path = @"C:\Test\Earlier".AsOsAgnostic() };
            var metadata = new MetadataFile { Id = 3, SeriesId = owner.Id, WorkFileId = 20, RelativePath = "Manga - c179.xml" };

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(owner.Id)).Returns(owner);

            Mocker.GetMock<IMetadataFileService>()
                  .Setup(s => s.GetFilesByWorkFile(20))
                  .Returns(new List<MetadataFile> { metadata });

            GivenFilesOnDisk();

            Refresh(179);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.MoveFile(Path.Combine(owner.Path, "Manga - c179.xml"), It.Is<string>(p => StagedInTarget(p)), false), Times.Once());
        }

        [Test]
        public void should_move_extra_files_into_target_series()
        {
            var metadata = new MetadataFile { Id = 3, SeriesId = _series.Id, WorkFileId = 20, RelativePath = "Manga - c179.xml" };

            Mocker.GetMock<IMetadataFileService>()
                  .Setup(s => s.GetFilesByWorkFile(20))
                  .Returns(new List<MetadataFile> { metadata });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(Path.Combine(_series.Path, "Manga - c179.xml")))
                  .Returns(true);

            Refresh(179);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.MoveFile(Path.Combine(_series.Path, "Manga - c179.xml"), It.Is<string>(p => StagedInTarget(p)), false), Times.Once());

            Mocker.GetMock<IMetadataFileService>()
                  .Verify(v => v.Upsert(It.Is<List<MetadataFile>>(l => l.Single().SeriesId == 2 && StagedInTarget(Path.Combine(_others[0].Path, l.Single().RelativePath)))), Times.Once());

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.RemoveEmptySubfolders(_others[0].Path), Times.Once());
        }

        [Test]
        public void should_prefer_series_over_magazine()
        {
            _links.Add(new WorkLink { SeriesId = 4, WorkId = 179, Monitored = true });

            Refresh(179);

            VerifyMovedTo(4);
        }

        [Test]
        public void should_delete_file_when_another_series_already_holds_its_own()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns(() => new List<WorkFile> { _workFile, new WorkFile { Id = 21, SeriesId = 2, RelativePath = "Series Title Magazine 179.cbz", Works = new List<Work> { new Work { Id = 179 } } } });

            GivenFilesOnDisk();
            Refresh(179);
            VerifyNotMoved();

            Mocker.GetMock<IRecycleBinProvider>()
                  .Verify(v => v.DeleteMedia(Path.Combine(_series.Path, "Manga - c179.cbz"), It.IsAny<string>()), Times.Once());

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Delete(_workFile, DeleteMediaFileReason.NoLinkedChapters), Times.Once());

            Mocker.GetMock<IDiskProvider>().Verify(v => v.RemoveEmptySubfolders(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_prefer_earliest_added_series_without_magazine()
        {
            _links = new List<WorkLink>
            {
                new WorkLink { SeriesId = 3, WorkId = 179, Monitored = true },
                new WorkLink { SeriesId = 4, WorkId = 179, Monitored = true }
            };

            Refresh(179);

            VerifyMovedTo(4);
        }

        [Test]
        public void should_only_drop_links_to_removed_works_when_file_keeps_other_works()
        {
            _fileWorks.Add(new WorkFileWork { Id = 6, WorkFileId = 20, WorkId = 180 });

            Refresh(179);

            VerifyNotMoved();

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Verify(v => v.DeleteMany(It.Is<List<WorkFileWork>>(l => l.Single().Id == 5)), Times.Once());
        }

        [Test]
        public void should_not_move_when_no_other_series_links_the_work()
        {
            _links.Clear();

            Refresh(179);

            VerifyNotMoved();
        }

        [Test]
        public void should_not_move_when_target_does_not_link_every_work_of_the_file()
        {
            _fileWorks.Add(new WorkFileWork { Id = 6, WorkFileId = 20, WorkId = 181 });
            _links.Add(new WorkLink { SeriesId = 3, WorkId = 181, Monitored = true });

            Refresh(179, 181);

            VerifyNotMoved();
        }

        [Test]
        public void should_ignore_files_of_other_series()
        {
            _workFile.SeriesId = 2;

            Refresh(179);

            VerifyNotMoved();
        }

        [Test]
        public void should_move_other_files_when_one_move_fails()
        {
            var failing = new WorkFile { Id = 21, SeriesId = _series.Id, RelativePath = "Manga - c178.cbz" };
            _links.Add(new WorkLink { SeriesId = 2, WorkId = 178, Monitored = true });

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns(() => new List<WorkFile> { failing, _workFile });

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(failing.Id))
                  .Returns(new List<WorkFileWork> { new WorkFileWork { Id = 7, WorkFileId = 21, WorkId = 178 } });

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(failing, It.IsAny<Series>()))
                  .Throws(new IOException("destination exists"));

            Refresh(178, 179);

            VerifyMovedTo(2);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_warn_when_file_is_missing_on_disk()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(It.IsAny<WorkFile>(), It.IsAny<Series>()))
                  .Throws(new FileNotFoundException("missing"));

            Refresh(179);

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Update(It.IsAny<WorkFile>()), Times.Never());

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
