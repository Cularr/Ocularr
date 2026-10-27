using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource.Credits;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Credits
{
    [TestFixture]
    public class SourceCreditRepositoryFixture : DbTest<SourceCreditRepository, SourceCredit>
    {
        [Test]
        public void should_store_source_credit()
        {
            Subject.Insert(new SourceCredit { Code = "mangadex", Title = "MangaDex", Text = "Uses data from [MangaDex](https://mangadex.org).", Icon = "/v1/sources/mangadex/icon" });

            Subject.All().Should().ContainSingle().Which.Should().BeEquivalentTo(new { Code = "mangadex", Title = "MangaDex", Text = "Uses data from [MangaDex](https://mangadex.org).", Icon = "/v1/sources/mangadex/icon" });
        }

        [Test]
        public void should_not_store_duplicate_code()
        {
            Subject.Insert(new SourceCredit { Code = "mangadex", Title = "MangaDex" });

            Assert.That(() => Subject.Insert(new SourceCredit { Code = "mangadex", Title = "Other" }), Throws.Exception);
        }
    }
}
