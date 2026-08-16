using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class RejectedFileExtensionServiceFixture : CoreTest<RejectedFileExtensionService>
    {
        private void GivenUserRejectedExtensions(string extensions)
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.UserRejectedExtensions)
                  .Returns(extensions);
        }

        [Test]
        public void should_not_return_rejection_for_media_files()
        {
            Subject.GetRejection(new[] { @"C:\Test\Series.Title.c001.cbz", @"C:\Test\Series.Title.c001.pdf" }).Should().BeNull();
        }

        [Test]
        public void should_not_return_rejection_for_files_without_an_extension()
        {
            Subject.GetRejection(new[] { @"C:\Test\Series.Title.c001" }).Should().BeNull();
        }

        [Test]
        public void should_return_rejection_for_dangerous_file()
        {
            var rejection = Subject.GetRejection(new[] { @"C:\Test\Series.Title.c001.cbz", @"C:\Test\Series.Title.c001.lnk" });

            rejection.Should().NotBeNull();
            rejection.Reason.Should().Be(ImportRejectionReason.DangerousFile);
            rejection.Message.Should().Contain(".lnk");
        }

        [Test]
        public void should_return_rejection_for_executable_file()
        {
            var rejection = Subject.GetRejection(new[] { "Series.Title.c001/Series.Title.c001.bat" });

            rejection.Should().NotBeNull();
            rejection.Reason.Should().Be(ImportRejectionReason.ExecutableFile);
            rejection.Message.Should().Contain(".bat");
        }

        [TestCase("iso")]
        [TestCase(".iso")]
        [TestCase("mp3, iso")]
        public void should_return_rejection_for_user_defined_extension(string userRejectedExtensions)
        {
            GivenUserRejectedExtensions(userRejectedExtensions);

            var rejection = Subject.GetRejection(new[] { @"C:\Test\Series.Title.c001.ISO" });

            rejection.Should().NotBeNull();
            rejection.Reason.Should().Be(ImportRejectionReason.UserRejectedExtension);
            rejection.Message.Should().Contain(".ISO");
        }

        [Test]
        public void should_not_return_rejection_when_user_defined_extensions_are_not_configured()
        {
            GivenUserRejectedExtensions(null);

            Subject.GetRejection(new[] { @"C:\Test\Series.Title.c001.iso" }).Should().BeNull();
        }
    }
}
