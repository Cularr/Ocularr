using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ImportFileCheckFixture : CoreTest<ImportFileCheck>
    {
        [Test]
        public void should_reject_unsupported_extension_as_invalid_media_file()
        {
            var result = Subject.Check(new FileInfo(@"C:\Downloads\Series Title\notes.txt".AsOsAgnostic()), null);

            result.ImportDecision.Rejections.Single().Message.Should().Be("Invalid media file, unsupported extension: '.txt'");
        }
    }
}
