using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.MediaFileServiceTests
{
    [TestFixture]
    public class GetFilesGroupedByWorkFixture : CoreTest<MediaFileService>
    {
        [Test]
        public void should_group_files_by_their_linked_works()
        {
            var first = new WorkFile { Id = 3, SeriesId = 1 };
            var second = new WorkFile { Id = 2, SeriesId = 2 };

            Mocker.GetMock<IMediaFileRepository>()
                  .Setup(s => s.GetFilesWithWorkIds(It.IsAny<List<int>>()))
                  .Returns(new List<WorkFileAssociation> { new(10, first), new(10, second), new(11, second) });

            var result = Subject.GetFilesGroupedByWork(new List<int> { 10, 11, 12 });

            result[10].Select(f => f.Id).Should().Equal(2, 3);
            result[11].Should().ContainSingle().Which.Should().BeSameAs(second);
            result[12].Should().BeEmpty();
        }
    }
}
