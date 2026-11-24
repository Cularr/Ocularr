using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ChapterBatchImporterEncryptedFixture
    {
        [Test]
        public void should_reject_password_protected_pack_as_password_protected()
        {
            var result = ChapterBatchImporter.UnpackFailedResult(new ArchivePackExtraction { PackPath = "/downloads/pack.7z", Error = "Archive is encrypted", Encrypted = true });

            result.ImportDecision.Rejections.Should().ContainSingle().Which.Reason.Should().Be(ImportRejectionReason.PasswordProtected);
        }

        [Test]
        public void should_reject_broken_pack_as_unpack_failed()
        {
            var result = ChapterBatchImporter.UnpackFailedResult(new ArchivePackExtraction { PackPath = "/downloads/pack.7z", Error = "Unable to unpack archive" });

            result.ImportDecision.Rejections.Should().ContainSingle().Which.Reason.Should().Be(ImportRejectionReason.UnpackFailed);
        }
    }
}
