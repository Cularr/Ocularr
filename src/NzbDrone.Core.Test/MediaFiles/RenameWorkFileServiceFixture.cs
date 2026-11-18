using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public class RenameWorkFileServiceFixture : CoreTest<RenameWorkFileService>
    {
        private Series _series;
        private List<WorkFile> _workFiles;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .Build();

            _workFiles = Builder<WorkFile>.CreateListOfSize(2)
                                                .All()
                                                .With(e => e.SeriesId = _series.Id)
                                                .With(e => e.VolumeNumber = 1)
                                                .Build()
                                                .ToList();

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(_series.Id))
                  .Returns(_series);
        }

        private void GivenNoWorkFiles()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkFile>());
        }

        private void GivenWorkFiles()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(_workFiles);
        }

        private void GivenMovedFiles()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(It.IsAny<WorkFile>(), _series));
        }

        [Test]
        public void should_preview_renames_of_volume_by_work_id()
        {
            var volumeWorks = new List<Work>
            {
                new Work { Id = 30, SeriesId = _series.Id, Kind = WorkKind.Volume, Number = 3, NumberLabel = "Special" },
                new Work { Id = 31, SeriesId = _series.Id, Kind = WorkKind.Chapter, Number = 3 }
            };

            _series.Path = @"C:\Test\Series".AsOsAgnostic();
            _workFiles[0].Works = new List<Work> { volumeWorks[0] };
            _workFiles[0].RelativePath = "old.cbz";

            Mocker.GetMock<IWorkService>().Setup(s => s.GetVolumeWorks(_series.Id, 30)).Returns(volumeWorks);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWorks(It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 30, 31 })))).Returns(new List<WorkFile> { _workFiles[0] });
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), _series, _workFiles[0], It.IsAny<string>(), null, null))
                  .Returns(Path.Combine(_series.Path, "new.cbz"));

            Subject.GetRenamePreviews(_series.Id, 30).Select(p => p.WorkFileId).Should().Equal(_workFiles[0].Id);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void should_not_preview_files_of_another_series(bool year)
        {
            var works = new List<Work> { new Work { Id = 31, SeriesId = _series.Id, Kind = WorkKind.Chapter, Number = 823 } };
            var other = new WorkFile { Id = 99, SeriesId = _series.Id + 1, RelativePath = "other.cbz", Works = works };

            _series.Path = @"C:\Test\Series".AsOsAgnostic();
            _workFiles[0].Works = works;
            _workFiles[0].RelativePath = "old.cbz";

            Mocker.GetMock<IWorkService>().Setup(s => s.GetVolumeWorks(_series.Id, 30)).Returns(works);
            Mocker.GetMock<IWorkService>().Setup(s => s.GetYearWorks(_series.Id, 2016)).Returns(works);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>())).Returns(new List<WorkFile> { _workFiles[0], other });
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Work>>(), _series, It.IsAny<WorkFile>(), It.IsAny<string>(), null, null))
                  .Returns(Path.Combine(_series.Path, "new.cbz"));

            var previews = year ? Subject.GetYearRenamePreviews(_series.Id, 2016) : Subject.GetRenamePreviews(_series.Id, 30);

            previews.Select(p => p.WorkFileId).Should().Equal(_workFiles[0].Id);
        }

        [Test]
        public void should_not_publish_event_if_no_files_to_rename()
        {
            GivenNoWorkFiles();

            Subject.Execute(new RenameFilesCommand(_series.Id, new List<int> { 1 }));

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<SeriesRenamedEvent>()), Times.Never());
        }

        [Test]
        public void should_not_publish_event_if_no_files_are_renamed()
        {
            GivenWorkFiles();

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.MoveWorkFile(It.IsAny<WorkFile>(), It.IsAny<Series>()))
                  .Throws(new SameFilenameException("Same file name", "Filename"));

            Subject.Execute(new RenameFilesCommand(_series.Id, new List<int> { 1 }));

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<SeriesRenamedEvent>()), Times.Never());
        }

        [Test]
        public void should_publish_event_if_files_are_renamed()
        {
            GivenWorkFiles();
            GivenMovedFiles();

            Subject.Execute(new RenameFilesCommand(_series.Id, new List<int> { 1 }));

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<SeriesRenamedEvent>()), Times.Once());
        }

        [Test]
        public void should_update_moved_files()
        {
            GivenWorkFiles();
            GivenMovedFiles();

            Subject.Execute(new RenameFilesCommand(_series.Id, new List<int> { 1 }));

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Update(It.IsAny<WorkFile>()), Times.Exactly(2));
        }

        [Test]
        public void should_get_chapterfiles_by_ids_only()
        {
            GivenWorkFiles();
            GivenMovedFiles();

            var files = new List<int> { 1 };

            Subject.Execute(new RenameFilesCommand(_series.Id, files));

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Get(files), Times.Once());
        }
    }
}
