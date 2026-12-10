using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class WorkFileEditionSwapFixture : CoreTest<WorkFileEditionService>
    {
        private SeriesWorks _seriesWorks;
        private List<WorkFile> _files;
        private List<WorkFileWork> _links;

        [SetUp]
        public void Setup()
        {
            _seriesWorks = new SeriesWorks
            {
                Collections = new List<WorkCollection> { new() { Id = 1 }, new() { Id = 2 } }
            };

            _files = new List<WorkFile>();
            _links = new List<WorkFileWork>();

            GivenVolume(1, 1, 1);
            GivenVolume(2, 2, 1);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => _files.Where(f => ids.Contains(f.Id)).ToList());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(5))
                  .Returns(_seriesWorks);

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

        private void GivenFile(int id, params int[] volumeIds)
        {
            _files.Add(new WorkFile { Id = id, SeriesId = 5, RelativePath = $"Series Title {id}.cbz" });
            _links.AddRange(volumeIds.Select(v => new WorkFileWork { Id = _links.Count + 1, WorkFileId = id, WorkId = v }));
        }

        private void VerifyLinks(params int[] fileAndWork)
        {
            var expected = fileAndWork.Chunk(2).Select(p => $"{p[0]}:{p[1]}").ToList();

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Verify(v => v.ReplaceLinks(It.IsAny<List<WorkFileWork>>(), It.Is<List<WorkFileWork>>(l => l.Select(a => $"{a.WorkFileId}:{a.WorkId}").OrderBy(s => s).SequenceEqual(expected.OrderBy(s => s)))), Times.Once());
        }

        [Test]
        public void should_move_file_into_empty_volume()
        {
            GivenFile(100, 1);

            Subject.MoveToEdition(new List<int> { 100 }, 2);

            VerifyLinks(100, 2);
        }

        [Test]
        public void should_swap_with_file_of_target_volume()
        {
            GivenFile(100, 1);
            GivenFile(200, 2);

            Subject.MoveToEdition(new List<int> { 100 }, 2);

            VerifyLinks(100, 2, 200, 1);
            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Verify(v => v.ReplaceLinks(It.Is<List<WorkFileWork>>(l => l.Select(r => r.Id).OrderBy(i => i).SequenceEqual(new[] { 1, 2 })), It.IsAny<List<WorkFileWork>>()), Times.Once());
        }

        [Test]
        public void should_swap_every_file_of_the_volumes_of_a_pack()
        {
            GivenVolume(3, 1, 2);
            GivenVolume(4, 2, 2);
            GivenFile(100, 1, 3);
            GivenFile(200, 2);
            GivenFile(300, 4);

            Subject.MoveToEdition(new List<int> { 100 }, 2);

            VerifyLinks(100, 2, 100, 4, 200, 1, 300, 3);
        }

        [Test]
        public void should_swap_single_volume_file_with_pack_and_its_other_volume_file()
        {
            GivenVolume(3, 1, 2);
            GivenVolume(4, 2, 2);
            GivenFile(100, 1);
            GivenFile(200, 2, 4);
            GivenFile(300, 3);

            Subject.MoveToEdition(new List<int> { 100 }, 2);

            VerifyLinks(100, 2, 200, 1, 200, 3, 300, 4);
        }

        [Test]
        public void should_refuse_swap_when_target_file_has_no_matching_volume_and_change_nothing()
        {
            GivenVolume(4, 2, 2);
            GivenFile(100, 1);
            GivenFile(200, 2, 4);

            Action move = () => Subject.MoveToEdition(new List<int> { 100 }, 2);

            move.Should().Throw<NzbDroneClientException>().WithMessage("*Series Title 200.cbz*");
            Mocker.GetMock<IWorkFileWorkRepository>().Verify(v => v.ReplaceLinks(It.IsAny<List<WorkFileWork>>(), It.IsAny<List<WorkFileWork>>()), Times.Never());
        }

        [Test]
        public void should_name_file_without_matching_volume()
        {
            GivenVolume(3, 1, 2);
            GivenFile(100, 3);

            Action move = () => Subject.MoveToEdition(new List<int> { 100 }, 2);

            move.Should().Throw<NzbDroneClientException>().WithMessage("*Series Title 100.cbz*");
        }
    }
}
