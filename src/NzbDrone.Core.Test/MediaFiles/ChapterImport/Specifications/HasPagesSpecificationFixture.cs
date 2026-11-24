using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class HasPagesSpecificationFixture : CoreTest<HasPagesSpecification>
    {
        [Test]
        public void should_reject_password_protected_file()
        {
            var localWork = new LocalWork { MediaInfo = new ComicMediaInfoModel { IsEncrypted = true } };

            var decision = Subject.IsSatisfiedBy(localWork, null);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(ImportRejectionReason.PasswordProtected);
        }

        [Test]
        public void should_accept_file_with_pages()
        {
            var localWork = new LocalWork { MediaInfo = new ComicMediaInfoModel { PageCount = 20 } };

            Subject.IsSatisfiedBy(localWork, null).Accepted.Should().BeTrue();
        }
    }
}
