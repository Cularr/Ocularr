using System.IO;
using System.IO.Compression;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicCbzPageWriterFixture : ComicArchiveFixtureBase<ComicCbzPageWriter>
    {
        [Test]
        public void should_copy_comet_when_converting()
        {
            var path = GivenZip(".cbz", ("comet.xml", "<comet><series>Captain Science</series></comet>"), ("001.jpg", "page"));

            using var buffer = new MemoryStream();

            using (var target = new ZipArchive(buffer, ZipArchiveMode.Create, true))
            {
                Subject.WritePages(path, target, long.MaxValue);
            }

            using var result = new ZipArchive(new MemoryStream(buffer.ToArray()));
            result.Entries.Select(e => e.FullName).Should().Contain("CoMet.xml");
        }
    }
}
