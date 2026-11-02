using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.AutoTagging.Specifications;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.AutoTagging
{
    [TestFixture]
    public class OrderingSpecificationFixture : CoreTest<OrderingSpecification>
    {
        [Test]
        public void should_be_named_ordering()
        {
            Subject.ImplementationName.Should().Be("Ordering");
        }
    }
}
