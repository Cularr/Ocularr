using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats
{
    [TestFixture]
    public class SeriesReleaseGroupServiceFixture : CoreTest<SeriesReleaseGroupService>
    {
        private void GivenFiles(params WorkFile[] files)
        {
            Mocker.GetMock<IMediaFileRepository>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(new List<WorkFile>(files));
        }

        [Test]
        public void should_return_release_group_of_latest_file()
        {
            GivenFiles(new WorkFile { SeriesId = 1, ReleaseGroup = "1r0n", DateAdded = new DateTime(2024, 1, 1) },
                       new WorkFile { SeriesId = 1, ReleaseGroup = "MangaRead", DateAdded = new DateTime(2025, 1, 1) });

            Subject.GetReleaseGroup(1).Should().Be("MangaRead");
        }

        [Test]
        public void should_return_null_when_latest_file_has_no_release_group()
        {
            GivenFiles(new WorkFile { SeriesId = 1, ReleaseGroup = "MangaRead", DateAdded = new DateTime(2025, 1, 1) },
                       new WorkFile { SeriesId = 1, ReleaseGroup = null, DateAdded = new DateTime(2026, 1, 1) });

            Subject.GetReleaseGroup(1).Should().BeNull();
        }

        [Test]
        public void should_return_null_without_files()
        {
            GivenFiles();

            Subject.GetReleaseGroup(1).Should().BeNull();
        }

        [Test]
        public void should_query_files_once_per_series()
        {
            GivenFiles(new WorkFile { SeriesId = 1, ReleaseGroup = "MangaRead", DateAdded = new DateTime(2025, 1, 1) });

            Subject.GetReleaseGroup(1);
            Subject.GetReleaseGroup(1);

            Mocker.GetMock<IMediaFileRepository>().Verify(s => s.GetFilesBySeries(1), Moq.Times.Once());
        }
    }
}
