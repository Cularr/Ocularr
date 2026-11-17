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
            _volumeWorks.Add(new Work { Id = 411, SeriesId = 1, Kind = WorkKind.PartialChapter, Number = 10.1m, InEdition = true });
            _volumeWorks.Add(new Work { Id = 412, SeriesId = 1, Kind = WorkKind.PartialChapter, Number = 10.2m, InEdition = true });

            var bindings = Enumerable.Range(1, 9)
                                     .SelectMany(id => new[]
                                     {
                                         new WorkBinding { SeriesId = 1, ParentWorkId = 100, ChildWorkId = id },
                                         new WorkBinding { SeriesId = 1, ParentWorkId = 300, ChildWorkId = id }
                                     })
                                     .Append(new WorkBinding { SeriesId = 1, ParentWorkId = 300, ChildWorkId = 200 })
                                     .Append(new WorkBinding { SeriesId = 1, ParentWorkId = 400, ChildWorkId = 401 })
                                     .Append(new WorkBinding { SeriesId = 1, ParentWorkId = 400, ChildWorkId = 402 })
                                     .Append(new WorkBinding { SeriesId = 1, ParentWorkId = 401, ChildWorkId = 411 })
                                     .Append(new WorkBinding { SeriesId = 1, ParentWorkId = 401, ChildWorkId = 412 })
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

        private List<Command> RetryAll(params int[] ids)
        {
            Subject.Handle(new DownloadFailedEvent { SeriesId = 1, WorkIds = ids.ToList() });

            return Mocker.GetMock<IManageCommandQueue>().Invocations
                         .Where(i => i.Method.Name == nameof(IManageCommandQueue.Push))
                         .Select(i => (Command)i.Arguments[0])
                         .ToList();
        }

        private Command Retry(params int[] ids)
        {
            return RetryAll(ids).Should().ContainSingle().Which;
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

        [Test]
        public void should_search_each_volume_when_all_chapters_of_several_volumes_failed()
        {
            var commands = RetryAll(Enumerable.Range(1, 9).Concat(new[] { 401, 402 }).ToArray());

            commands.OfType<VolumeSearchCommand>().Select(c => c.VolumeWorkId).Should().BeEquivalentTo(new[] { 100, 400 });
            commands.OfType<ChapterSearchCommand>().Should().BeEmpty();
        }

        [Test]
        public void should_search_chapters_of_partial_volumes_in_multi_volume_download()
        {
            var commands = RetryAll(Enumerable.Range(1, 9).Concat(new[] { 401 }).ToArray());

            commands.OfType<VolumeSearchCommand>().Should().ContainSingle().Which.VolumeWorkId.Should().Be(100);
            commands.OfType<ChapterSearchCommand>().Should().ContainSingle().Which.WorkIds.Should().Equal(401);
        }

        [Test]
        public void should_search_each_volume_of_failed_multi_volume_pack()
        {
            var commands = RetryAll(100, 400);

            commands.OfType<VolumeSearchCommand>().Select(c => c.VolumeWorkId).Should().BeEquivalentTo(new[] { 100, 400 });
            commands.OfType<ChapterSearchCommand>().Should().BeEmpty();
        }

        [Test]
        public void should_search_partial_chapters_instead_of_their_volume()
        {
            var commands = RetryAll(Enumerable.Range(1, 9).Concat(new[] { 411, 412 }).ToArray());

            commands.OfType<VolumeSearchCommand>().Should().ContainSingle().Which.VolumeWorkId.Should().Be(100);
            commands.OfType<ChapterSearchCommand>().Should().ContainSingle().Which.WorkIds.Should().Equal(411, 412);
        }

        [Test]
        public void should_retry_remaining_works_when_a_failed_work_was_removed()
        {
            var commands = RetryAll(Enumerable.Range(1, 9).Concat(new[] { 999 }).ToArray());

            commands.OfType<VolumeSearchCommand>().Should().ContainSingle().Which.VolumeWorkId.Should().Be(100);
        }
    }
}
