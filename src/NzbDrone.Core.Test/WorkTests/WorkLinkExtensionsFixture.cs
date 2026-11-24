using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkLinkExtensionsFixture : CoreTest
    {
        [Test]
        public void should_not_be_volume_file_without_works()
        {
            new WorkFile().IsVolumeFile().Should().BeFalse();
            new WorkFile { Works = new List<Work>() }.IsVolumeFile().Should().BeFalse();
        }

        [Test]
        public void should_not_be_volume_file_with_chapter()
        {
            var file = new WorkFile { Works = new List<Work> { new Work { Kind = WorkKind.Volume }, new Work { Kind = WorkKind.Chapter } } };

            file.IsVolumeFile().Should().BeFalse();
        }

        [Test]
        public void should_be_volume_file_when_all_works_are_volumes()
        {
            var file = new WorkFile { Works = new List<Work> { new Work { Kind = WorkKind.Volume }, new Work { Kind = WorkKind.Volume } } };

            file.IsVolumeFile().Should().BeTrue();
        }
    }
}
