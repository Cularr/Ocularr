using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class WorkFileReassignFixture : CoreTest<WorkFileEditionService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private List<WorkFileWork> _links;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 5, Path = @"C:\Test\Series Title".AsOsAgnostic() };
            _seriesWorks = new SeriesWorks
            {
                Collections = new List<WorkCollection> { new() { Id = 1 }, new() { Id = 2 } }
            };
            _links = new List<WorkFileWork>();

            GivenVolume(1, 1, 1);
            GivenVolume(2, 2, 1);
            GivenVolume(3, 1, 2);
            GivenVolume(4, 2, 2);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(5))
                  .Returns(_series);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(5))
                  .Returns(_seriesWorks);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => ids.Select(id => new WorkFile { Id = id, SeriesId = 5 }).ToList());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(5, It.IsAny<string>()))
                  .Returns(new List<WorkFile>());

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(It.IsAny<int>()))
                  .Returns<int>(id => _links.Where(l => l.WorkFileId == id).ToList());

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Setup(s => s.GetByWorkIds(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _links.Where(l => ids.Contains(l.WorkId)).ToList());
        }

        private void GivenVolume(int id, int collectionId, int number)
        {
            _seriesWorks.Works.Add(new Work { Id = id, SeriesId = 5, Kind = WorkKind.Volume, Number = number });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = collectionId, WorkId = id });
        }

        private void GivenChapter(int id, int number, int volumeId)
        {
            _seriesWorks.Works.Add(new Work { Id = id, SeriesId = 5, Kind = WorkKind.Chapter, Number = number });
            _seriesWorks.Bindings.Add(new WorkBinding { SeriesId = 5, ParentWorkId = volumeId, ChildWorkId = id });
        }

        private void GivenLinks(int workFileId, params int[] workIds)
        {
            _links.AddRange(workIds.Select(w => new WorkFileWork { Id = _links.Count + 1, WorkFileId = workFileId, WorkId = w }));
        }

        private ManualImportFile File(int? workFileId, string name, params int[] workIds)
        {
            return new ManualImportFile { SeriesId = 5, WorkFileId = workFileId, Path = Path.Combine(_series.Path, name), WorkIds = workIds.ToList() };
        }

        private void VerifyAdded(params int[] fileAndWork)
        {
            var expected = fileAndWork.Chunk(2).Select(p => $"{p[0]}:{p[1]}").OrderBy(s => s).ToList();

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Verify(v => v.ReplaceLinks(It.IsAny<List<WorkFileWork>>(), It.Is<List<WorkFileWork>>(l => l.Select(a => $"{a.WorkFileId}:{a.WorkId}").OrderBy(s => s).SequenceEqual(expected))), Times.Once());
        }

        private static void VerifyRefused(List<ManualImportFile> refused, params string[] names)
        {
            refused.Select(f => Path.GetFileName(f.Path)).Should().BeEquivalentTo(names);
            ExceptionVerification.ExpectedWarns(names.Length);
        }

        private void VerifyNothingChanged()
        {
            Mocker.GetMock<IWorkFileWorkRepository>().Verify(v => v.ReplaceLinks(It.IsAny<List<WorkFileWork>>(), It.IsAny<List<WorkFileWork>>()), Times.Never());
        }

        [Test]
        public void should_move_several_files_to_other_edition()
        {
            GivenLinks(100, 1);
            GivenLinks(300, 3);

            Subject.Reassign(new List<ManualImportFile> { File(100, "a.cbz", 2), File(300, "b.cbz", 4) });

            VerifyAdded(100, 2, 300, 4);
        }

        [Test]
        public void should_swap_two_files_of_one_batch()
        {
            GivenLinks(100, 1);
            GivenLinks(200, 2);

            Subject.Reassign(new List<ManualImportFile> { File(100, "a.cbz", 2), File(200, "b.cbz", 1) });

            VerifyAdded(100, 2, 200, 1);
        }

        [Test]
        public void should_refuse_when_target_keeps_its_file_and_change_nothing()
        {
            GivenLinks(100, 1);
            GivenLinks(200, 2);

            VerifyRefused(Subject.Reassign(new List<ManualImportFile> { File(100, "a.cbz", 2) }), "a.cbz");
            VerifyNothingChanged();
        }

        [Test]
        public void should_move_other_files_of_batch_when_one_is_refused()
        {
            GivenLinks(100, 1);
            GivenLinks(300, 3);
            GivenLinks(400, 4);

            VerifyRefused(Subject.Reassign(new List<ManualImportFile> { File(100, "a.cbz", 2), File(300, "b.cbz", 4) }), "b.cbz");
            VerifyAdded(100, 2);
        }

        [Test]
        public void should_refuse_whole_swap_when_one_side_cannot_move()
        {
            GivenLinks(100, 1);
            GivenLinks(200, 2);
            GivenLinks(300, 3);

            VerifyRefused(Subject.Reassign(new List<ManualImportFile> { File(100, "a.cbz", 2), File(200, "b.cbz", 1, 2), File(300, "c.cbz", 4) }), "a.cbz", "b.cbz");
            VerifyAdded(300, 4);
        }

        [Test]
        public void should_refuse_second_file_of_batch_for_same_volume()
        {
            GivenLinks(100, 1);
            GivenLinks(300, 3);

            VerifyRefused(Subject.Reassign(new List<ManualImportFile> { File(100, "a.cbz", 2), File(300, "b.cbz", 2) }), "b.cbz");
            VerifyAdded(100, 2);
        }

        [Test]
        public void should_keep_unchanged_file_when_other_file_wants_its_volume()
        {
            GivenLinks(100, 1);
            GivenLinks(200, 2);

            VerifyRefused(Subject.Reassign(new List<ManualImportFile> { File(100, "a.cbz", 2), File(200, "b.cbz", 2) }), "a.cbz");
            VerifyNothingChanged();
        }

        [Test]
        public void should_reject_same_volume_from_two_editions()
        {
            GivenLinks(100, 1);

            VerifyRefused(Subject.Reassign(new List<ManualImportFile> { File(100, "a.cbz", 1, 2) }), "a.cbz");
            VerifyNothingChanged();
        }

        [Test]
        public void should_reject_volume_with_its_own_chapter()
        {
            GivenChapter(11, 1, 1);
            GivenLinks(100, 3);

            VerifyRefused(Subject.Reassign(new List<ManualImportFile> { File(100, "a.cbz", 1, 11) }), "a.cbz");
            VerifyNothingChanged();
        }

        [Test]
        public void should_accept_volumes_of_one_edition_with_other_chapters()
        {
            GivenChapter(26, 26, 5);
            GivenChapter(27, 27, 5);
            GivenLinks(100, 2);

            Subject.Reassign(new List<ManualImportFile> { File(100, "a.cbz", 1, 3, 26, 27) });

            VerifyAdded(100, 1, 100, 3, 100, 26, 100, 27);
        }

        [Test]
        public void should_refuse_untracked_series_folder_file_into_taken_volume()
        {
            GivenLinks(200, 2);

            VerifyRefused(Subject.Reassign(new List<ManualImportFile> { File(null, "untracked.cbz", 2) }), "untracked.cbz");
            VerifyNothingChanged();
        }

        [Test]
        public void should_keep_tracked_series_folder_file_found_by_path()
        {
            GivenLinks(200, 2);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(5, "tracked.cbz"))
                  .Returns(new List<WorkFile> { new() { Id = 200, SeriesId = 5 } });

            Subject.Reassign(new List<ManualImportFile> { File(null, "tracked.cbz", 2) });

            VerifyNothingChanged();
        }

        [Test]
        public void should_allow_manual_import_into_taken_volume()
        {
            GivenLinks(200, 2);

            var file = File(null, "download.cbz", 2);
            file.Path = Path.Combine(@"C:\Test\Downloads".AsOsAgnostic(), "download.cbz");

            Subject.Reassign(new List<ManualImportFile> { file });

            VerifyNothingChanged();
        }
    }
}
