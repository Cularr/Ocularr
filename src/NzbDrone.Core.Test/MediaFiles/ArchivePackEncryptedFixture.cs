using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ArchivePackEncryptedFixture : ArchivePackExtractorTestBase
    {
        [Test]
        public void should_flag_password_protected_pack()
        {
            var path = DownloadPath("encrypted-pack.7z");
            File.Copy(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Archives", "encrypted-pack.7z"), path);

            var extraction = Subject.Extract(path);

            ExceptionVerification.ExpectedWarns(1);
            extraction.Success.Should().BeFalse();
            extraction.Encrypted.Should().BeTrue();
        }
    }
}
