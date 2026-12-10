using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class WorkFileEditionServiceFixture : CoreTest<WorkFileEditionService>
    {
        private SeriesWorks _seriesWorks;
        private Work _englishVolume;
        private Work _germanVolume;
        private Work _chapter1;
        private Work _chapter2;
        private List<WorkFileWork> _links;

        [SetUp]
        public void Setup()
        {
            _englishVolume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            _germanVolume = new Work { Id = 2, Kind = WorkKind.Volume, Number = 1 };
            _chapter1 = new Work { Id = 11, Kind = WorkKind.Chapter, Number = 1 };
            _chapter2 = new Work { Id = 12, Kind = WorkKind.Chapter, Number = 2 };

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { _englishVolume, _germanVolume, _chapter1, _chapter2 },
                Collections = new List<WorkCollection> { new WorkCollection { Id = 1 }, new WorkCollection { Id = 2 } },
                Members = new List<WorkCollectionMember>
                {
                    new WorkCollectionMember { CollectionId = 1, WorkId = _englishVolume.Id },
                    new WorkCollectionMember { CollectionId = 2, WorkId = _germanVolume.Id }
                },
                Bindings = new List<WorkBinding>
                {
                    new WorkBinding { ParentWorkId = _englishVolume.Id, ChildWorkId = _chapter1.Id },
                    new WorkBinding { ParentWorkId = _englishVolume.Id, ChildWorkId = _chapter2.Id },
                    new WorkBinding { ParentWorkId = _germanVolume.Id, ChildWorkId = _chapter1.Id },
                    new WorkBinding { ParentWorkId = _germanVolume.Id, ChildWorkId = _chapter2.Id }
                }
            };

            _links = new List<WorkFileWork>
            {
                new WorkFileWork { Id = 1, WorkFileId = 100, WorkId = _englishVolume.Id },
                new WorkFileWork { Id = 2, WorkFileId = 100, WorkId = 13 }
            };

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkFile> { new WorkFile { Id = 100, SeriesId = 5 } });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(5))
                  .Returns(_seriesWorks);

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(100))
                  .Returns(() => _links);

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Setup(s => s.GetByWorkIds(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _links.Where(l => ids.Contains(l.WorkId)).ToList());
        }

        [Test]
        public void should_only_drop_link_when_file_is_already_linked_to_target_volume()
        {
            _links.Add(new WorkFileWork { Id = 3, WorkFileId = 100, WorkId = _germanVolume.Id });

            Subject.MoveToEdition(new List<int> { 100 }, 2);

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Verify(v => v.ReplaceLinks(It.Is<List<WorkFileWork>>(l => l.Single().Id == 1), It.Is<List<WorkFileWork>>(l => l.Empty())), Times.Once());
        }

        [Test]
        public void should_relink_volume_to_matching_volume_of_other_edition()
        {
            Subject.MoveToEdition(new List<int> { 100 }, 2);

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Verify(v => v.ReplaceLinks(It.Is<List<WorkFileWork>>(l => l.Single().Id == 1), It.Is<List<WorkFileWork>>(l => l.Single().WorkFileId == 100 && l.Single().WorkId == _germanVolume.Id)), Times.Once());
        }

        [Test]
        public void should_take_volume_number_of_new_volume()
        {
            _englishVolume.VolumeNumber = 1;
            _germanVolume.VolumeNumber = 2;

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(() => new List<WorkFile> { new WorkFile { Id = 100, SeriesId = 5, VolumeNumber = 1 } });

            Subject.MoveToEdition(new List<int> { 100 }, 2);

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Update(It.Is<List<WorkFile>>(l => l.Single().Id == 100 && l.Single().VolumeNumber == 2)), Times.Once());
        }

        [Test]
        public void should_drop_chapter_links_covered_by_new_volume()
        {
            _seriesWorks.Works.Add(new Work { Id = 13, Kind = WorkKind.Chapter, Number = 3 });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = _germanVolume.Id, ChildWorkId = 13 });

            Subject.MoveToEdition(new List<int> { 100 }, 2);

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Verify(v => v.ReplaceLinks(It.Is<List<WorkFileWork>>(l => l.Select(r => r.Id).OrderBy(id => id).SequenceEqual(new[] { 1, 2 })), It.Is<List<WorkFileWork>>(l => l.Single().WorkId == _germanVolume.Id)), Times.Once());
        }

        [Test]
        public void should_match_volume_by_number_when_chapters_differ()
        {
            _seriesWorks.Bindings.RemoveAll(b => b.ParentWorkId == _germanVolume.Id && b.ChildWorkId == _chapter2.Id);

            Subject.MoveToEdition(new List<int> { 100 }, 2);

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Verify(v => v.ReplaceLinks(It.IsAny<List<WorkFileWork>>(), It.Is<List<WorkFileWork>>(l => l.Single().WorkId == _germanVolume.Id)), Times.Once());
        }

        [Test]
        public void should_refuse_edition_without_matching_volume()
        {
            _germanVolume.Number = 2;
            _seriesWorks.Bindings.RemoveAll(b => b.ParentWorkId == _germanVolume.Id);

            Action move = () => Subject.MoveToEdition(new List<int> { 100 }, 2);

            move.Should().Throw<NzbDroneClientException>();
            Mocker.GetMock<IWorkFileWorkRepository>().Verify(v => v.ReplaceLinks(It.IsAny<List<WorkFileWork>>(), It.IsAny<List<WorkFileWork>>()), Times.Never());
        }

        [Test]
        public void should_refuse_two_files_of_the_request_landing_on_the_same_volume()
        {
            GivenSecondFile(new Work { Id = 3, Kind = WorkKind.Volume, Number = 1 }, 3);

            Action move = () => Subject.MoveToEdition(new List<int> { 100, 101 }, 2);

            move.Should().Throw<NzbDroneClientException>();
            Mocker.GetMock<IWorkFileWorkRepository>().Verify(v => v.ReplaceLinks(It.IsAny<List<WorkFileWork>>(), It.IsAny<List<WorkFileWork>>()), Times.Never());
        }

        [Test]
        public void should_refuse_file_of_the_request_landing_on_a_volume_kept_by_another_file_of_the_request()
        {
            GivenSecondFile(_germanVolume, 2);

            Action move = () => Subject.MoveToEdition(new List<int> { 100, 101 }, 2);

            move.Should().Throw<NzbDroneClientException>();
            Mocker.GetMock<IWorkFileWorkRepository>().Verify(v => v.ReplaceLinks(It.IsAny<List<WorkFileWork>>(), It.IsAny<List<WorkFileWork>>()), Times.Never());
        }

        [Test]
        public void should_recalculate_file_states_after_move()
        {
            Subject.MoveToEdition(new List<int> { 100 }, 2);

            Mocker.GetMock<IWorkFileStateService>().Verify(v => v.Recalculate(5), Times.Once());
        }

        private void GivenSecondFile(Work volume, int collectionId)
        {
            if (!_seriesWorks.Works.Contains(volume))
            {
                _seriesWorks.Works.Add(volume);
                _seriesWorks.Collections.Add(new WorkCollection { Id = collectionId });
                _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = collectionId, WorkId = volume.Id });
            }

            var links = new List<WorkFileWork> { new WorkFileWork { Id = 4, WorkFileId = 101, WorkId = volume.Id } };

            _links.AddRange(links);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkFile> { new WorkFile { Id = 100, SeriesId = 5 }, new WorkFile { Id = 101, SeriesId = 5 } });

            Mocker.GetMock<IWorkFileWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(101))
                  .Returns(links);
        }
    }
}
