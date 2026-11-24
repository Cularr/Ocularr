using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Works;
using Ocularr.Api.V1.Works;

namespace NzbDrone.Api.Test.Works
{
    [TestFixture]
    public class WorkResourceMapperFixture
    {
        [Test]
        public void should_map_isbn()
        {
            new Work { Isbn = "9784088725093" }.ToResource().Isbn.Should().Be("9784088725093");
        }
    }
}
