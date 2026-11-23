using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicArchiveReadEntriesFixture : CoreTest<ComicArchiveService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns((string path) => File.Exists(path));
        }

        [Test]
        public void should_read_requested_entries_in_one_pass()
        {
            var path = TestArchives.CreateZip(GetTempFilePath() + ".cbz", ("p1.jpg", "one"), ("p2.jpg", "two"), ("p3.jpg", "three"));

            var entries = Subject.ReadEntries(path, ["p3.jpg", "p1.jpg"]).ToDictionary(e => e.Entry, e => new StreamReader(e.Data).ReadToEnd());

            entries.Should().BeEquivalentTo(new Dictionary<string, string> { ["p1.jpg"] = "one", ["p3.jpg"] = "three" });
        }
    }
}
