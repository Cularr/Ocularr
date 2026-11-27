using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicArchiveEncryptedFixture : CoreTest<ComicArchiveMetadataReader>
    {
        private static string Archive(string name) => Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Archives", name);

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IComicArchiveService>(new ComicArchiveService(Mocker.Resolve<IDiskProvider>(), Mocker.Resolve<IComicContainerInspector>(), TestLogger));
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns((string path) => File.Exists(path));
        }

        [TestCase("encrypted.cbz")]
        [TestCase("encrypted.cb7")]
        [TestCase("encrypted-headers.cb7")]
        public void should_flag_password_protected_archive(string name)
        {
            Subject.ExtractMetadata(Archive(name)).IsEncrypted.Should().BeTrue();
        }

        [Test]
        public void should_not_flag_plain_archive()
        {
            Subject.ExtractMetadata(Archive("solid.cb7")).IsEncrypted.Should().BeFalse();
        }
    }
}
