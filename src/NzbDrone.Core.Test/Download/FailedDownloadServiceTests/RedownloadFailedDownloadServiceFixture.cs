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

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.AutoRedownloadFailed)
                  .Returns(true);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWork(It.IsAny<int>()))
                  .Returns<int>(id => _volumeWorks.First(w => w.Id == id));

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByVolume(1, 1))
                  .Returns(() => _volumeWorks);
        }

        private Command Retry(params int[] ids)
        {
            Subject.Handle(new DownloadFailedEvent { SeriesId = 1, ChapterIds = ids.ToList() });

            return Mocker.GetMock<IManageCommandQueue>().Invocations
                         .Where(i => i.Method.Name == nameof(IManageCommandQueue.Push))
                         .Select(i => (Command)i.Arguments[0])
                         .Should().ContainSingle().Which;
        }

        [Test]
        public void should_search_volume_when_all_chapters_of_volume_failed()
        {
            Retry(Enumerable.Range(1, 9).ToArray()).Should().BeOfType<VolumeSearchCommand>().Which.VolumeNumber.Should().Be(1);
        }

        [Test]
        public void should_search_chapters_when_only_some_chapters_of_volume_failed()
        {
            Retry(1, 2).Should().BeOfType<ChapterSearchCommand>().Which.ChapterIds.Should().Equal(1, 2);
        }

        [Test]
        public void should_search_chapter_when_single_chapter_failed()
        {
            Retry(1).Should().BeOfType<ChapterSearchCommand>().Which.ChapterIds.Should().Equal(1);
        }
    }
}
