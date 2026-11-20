using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.WorkFiles;

namespace NzbDrone.Api.Test.WorkFiles
{
    [TestFixture]
    public class RetagWorkControllerFixture : TestBase<RetagWorkController>
    {
        [Test]
        public void should_preview_series()
        {
            Mocker.GetMock<IComicTagService>()
                  .Setup(s => s.GetRetagPreviewsBySeries(1))
                  .Returns(new List<RetagWorkFilePreview>());

            Subject.GetChapters(1);

            Mocker.GetMock<IComicTagService>().Verify(v => v.GetRetagPreviewsBySeries(1), Times.Once());
        }

        [Test]
        public void should_preview_volume_by_work_id()
        {
            Mocker.GetMock<IComicTagService>()
                  .Setup(s => s.GetRetagPreviews(1, 30))
                  .Returns(new List<RetagWorkFilePreview>());

            Subject.GetChapters(1, volumeWorkId: 30);

            Mocker.GetMock<IComicTagService>().Verify(v => v.GetRetagPreviews(1, 30), Times.Once());
        }

        [Test]
        public void should_preview_year_by_volume_number()
        {
            Mocker.GetMock<IComicTagService>()
                  .Setup(s => s.GetYearRetagPreviews(1, 2025))
                  .Returns(new List<RetagWorkFilePreview>());

            Subject.GetChapters(1, volumeNumber: 2025);

            Mocker.GetMock<IComicTagService>().Verify(v => v.GetYearRetagPreviews(1, 2025), Times.Once());
        }

        [Test]
        public void should_preview_single_file()
        {
            Mocker.GetMock<IComicTagService>()
                  .Setup(s => s.GetRetagPreview(1, 7))
                  .Returns(new List<RetagWorkFilePreview>());

            Subject.GetChapters(1, workFileId: 7);

            Mocker.GetMock<IComicTagService>().Verify(v => v.GetRetagPreview(1, 7), Times.Once());
        }

        [Test]
        public void should_use_work_file_id_as_resource_id()
        {
            new RetagWorkFilePreview { WorkFileId = 7 }.ToResource().Id.Should().Be(7);
        }
    }
}
