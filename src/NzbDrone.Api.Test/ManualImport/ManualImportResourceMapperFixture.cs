using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using Ocularr.Api.V1.ManualImport;

namespace NzbDrone.Api.Test.ManualImport
{
    [TestFixture]
    public class ManualImportResourceMapperFixture
    {
        [Test]
        public void should_map_split_part()
        {
            var resource = new ManualImportItem { Path = "/downloads/Series Title v01 Ch.001.Part.2.of.3.cbz", IsSplitPart = true, SplitPart = 2, SplitTotal = 3 }.ToResource();

            resource.IsSplitPart.Should().BeTrue();
            resource.SplitPart.Should().Be(2);
            resource.SplitTotal.Should().Be(3);
        }
    }
}
