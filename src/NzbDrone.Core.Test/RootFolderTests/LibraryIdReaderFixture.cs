using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.RootFolderTests
{
    [TestFixture]
    public class LibraryIdReaderFixture : CoreTest<LibraryIdReader>
    {
        private readonly string _folder = "/library/Series Title".AsOsAgnostic();
        private List<string> _files;

        [SetUp]
        public void Setup()
        {
            _files = new List<string>();

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_folder)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns<string>(p => _files.Contains(p));
        }

        private void GivenFile(string name, string content)
        {
            var path = Path.Combine(_folder, name);
            _files.Add(path);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.ReadAllText(path)).Returns(content);
        }

        [Test]
        public void should_read_comicvine_id_from_mylar_series_json()
        {
            GivenFile("series.json", @"{ ""version"": ""1.0.2"", ""metadata"": { ""type"": ""comicSeries"", ""name"": ""Series Title"", ""cid"": 49901 } }");

            Subject.ReadSidecars(_folder).Should().ContainSingle().Which.Should().BeEquivalentTo(new { Name = "ComicVine", ExternalId = "49901" });
        }

        [Test]
        public void should_read_comicvine_id_from_mylar_comicid()
        {
            GivenFile("series.json", @"{ ""version"": ""1.0.2"", ""metadata"": { ""type"": ""comicSeries"", ""publisher"": ""Quillmark Press"", ""name"": ""Series Title"", ""comicid"": 49901, ""year"": 2020, ""booktype"": ""Print"" } }");

            Subject.ReadSidecars(_folder).Should().ContainSingle().Which.Should().BeEquivalentTo(new { Name = "ComicVine", ExternalId = "49901" });
        }

        [Test]
        public void should_skip_placeholder_comicid()
        {
            GivenFile("series.json", @"{ ""version"": ""1.0.2"", ""metadata"": { ""type"": ""comicSeries"", ""name"": ""Series Title"", ""comicid"": 0, ""booktype"": ""Print"" } }");

            Subject.ReadSidecars(_folder).Should().BeEmpty();
        }

        [Test]
        public void should_skip_broken_series_json()
        {
            GivenFile("series.json", "{ not json");

            Subject.ReadSidecars(_folder).Should().BeEmpty();
        }

        [Test]
        public void should_read_url_from_cvinfo()
        {
            GivenFile("cvinfo", "https://comicvine.gamespot.com/series-title/4050-49901/\n");

            Subject.ReadSidecars(_folder).Should().ContainSingle().Which.Url.Should().Be("https://comicvine.gamespot.com/series-title/4050-49901/");
        }

        [Test]
        public void should_return_nothing_for_folder_without_sidecars()
        {
            Subject.ReadSidecars(_folder).Should().BeEmpty();
        }

        [Test]
        public void should_return_nothing_for_missing_folder()
        {
            Subject.ReadSidecars("/library/Missing".AsOsAgnostic()).Should().BeEmpty();
        }
    }
}
