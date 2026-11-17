using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Download.FailedDownloadServiceTests
{
    [TestFixture]
    public class RedownloadFailedDownloadServiceFixture : CoreTest<RedownloadFailedDownloadService>
    {
        private List<Work> _volumeWorks;

        [SetUp]
        public void Setup()
        {
            _volumeWorks = Enumerable.Range(1, 9)
                                     .Select(id => new Work { Id = id, SeriesId = 1, Kind = WorkKind.Chapter, Number = id, VolumeNumber = 1, InEdition = true })
                                     .ToList();

            _volumeWorks.Add(new Work { Id = 100, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, VolumeNumber = 1, InEdition = true });
            _volumeWorks.Add(new Work { Id = 200, SeriesId = 1, Kind = WorkKind.Chapter, Number = 1, VolumeNumber = 1, InEdition = false });
            _volumeWorks.Add(new Work { Id = 300, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, VolumeNumber = 1, InEdition = false });
            _volumeWorks.Add(new Work { Id = 400, SeriesId = 1, Kind = WorkKind.Volume, Number = 2, NumberLabel = "Special", InEdition = true });
            _volumeWorks.Add(new Work { Id = 401, SeriesId = 1, Kind = WorkKind.Chapter, Number = 10, InEdition = true });
            _volumeWorks.Add(new Work { Id = 402, SeriesId = 1, Kind = WorkKind.Chapter, Number = 11, InEdition = true });

            var bindings = Enumerable.Range(1, 9)
                                     .SelectMany(id => new[]
                                     {
                                         new WorkBinding { SeriesId = 1, ParentWorkId = 100, ChildWorkId = id },
                                         new WorkBinding { SeriesId = 1, ParentWorkId = 300, ChildWorkId = id }
                                     })
                                     .Append(new WorkBinding { SeriesId = 1, ParentWorkId = 300, ChildWorkId = 200 })
                                     .Append(new WorkBinding { SeriesId = 1, ParentWorkId = 400, ChildWorkId = 401 })
                                     .Append(new WorkBinding { SeriesId = 1, ParentWorkId = 400, ChildWorkId = 402 })
                                     .ToList();

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.AutoRedownloadFailed)
                  .Returns(true);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWork(It.IsAny<int>()))
                  .Returns<int>(id => _volumeWorks.First(w => w.Id == id));

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(1))
                  .Returns(() => new SeriesWorks { Works = _volumeWorks, Bindings = bindings });
        }

        private Command Retry(params int[] ids)
        {
            Subject.Handle(new DownloadFailedEvent { SeriesId = 1, WorkIds = ids.ToList() });

            return Mocker.GetMock<IManageCommandQueue>().Invocations
                         .Where(i => i.Method.Name == nameof(IManageCommandQueue.Push))
                         .Select(i => (Command)i.Arguments[0])
                         .Should().ContainSingle().Which;
        }

        [Test]
        public void should_search_volume_when_all_chapters_of_volume_failed()
        {
            Retry(Enumerable.Range(1, 9).ToArray()).Should().BeOfType<VolumeSearchCommand>().Which.VolumeWorkId.Should().Be(100);
        }

        [Test]
        public void should_search_labeled_volume_by_work_id_when_all_its_chapters_failed()
        {
            Retry(401, 402).Should().BeOfType<VolumeSearchCommand>().Which.VolumeWorkId.Should().Be(400);
        }

        [Test]
        public void should_take_failed_work_from_the_series_it_failed_in()
        {
            Retry(401, 402);

            Mocker.GetMock<IWorkService>().Verify(v => v.GetWork(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_search_chapters_when_only_some_chapters_of_volume_failed()
        {
            var command = Retry(1, 2).Should().BeOfType<ChapterSearchCommand>().Which;

            command.WorkIds.Should().Equal(1, 2);
            command.SeriesId.Should().Be(1);
        }

        [Test]
        public void should_search_chapter_when_single_chapter_failed()
        {
            var command = Retry(1).Should().BeOfType<ChapterSearchCommand>().Which;

            command.WorkIds.Should().Equal(1);
            command.SeriesId.Should().Be(1);
        }
    }
}
