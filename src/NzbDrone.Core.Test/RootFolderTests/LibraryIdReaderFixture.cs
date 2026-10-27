using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.RootFolderTests
{
    [TestFixture]
    public class LibraryIdReaderFixture : CoreTest<LibraryIdReader>
    {
        private readonly string _folder = "/library/Saga".AsOsAgnostic();
        private List<string> _files;
        private Dictionary<string, string> _contents;

        [SetUp]
        public void Setup()
        {
            _files = new List<string>();
            _contents = new Dictionary<string, string>();

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_folder)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(_folder, false)).Returns(() => _files);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns<string>(p => _files.Contains(p) && _contents.ContainsKey(p));
        }

        private string GivenFile(string name, string content = null)
        {
            var path = Path.Combine(_folder, name);
            _files.Add(path);

            if (content != null)
            {
                _contents[path] = content;
                Mocker.GetMock<IDiskProvider>().Setup(s => s.ReadAllText(path)).Returns(content);
            }

            return path;
        }

        private void GivenComicInfo(string name, string web)
        {
            var path = GivenFile(name);
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.ExtractMetadata(path)).Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { Web = web } });
        }

        private void GivenMetronInfo(string name, string source, string seriesId, bool primary = true)
        {
            var path = GivenFile(name);
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.ExtractMetadata(path)).Returns(new ComicMetadata
            {
                MetronInfo = new MetronInfoModel
                {
                    Ids = new List<MetronInfoId> { new MetronInfoId { Source = source, Value = "999", IsPrimary = primary } },
                    Series = new MetronInfoSeries { Id = seriesId }
                }
            });
        }

        [Test]
        public void should_read_comicvine_id_from_mylar_series_json()
        {
            GivenFile("series.json", @"{ ""version"": ""1.0.2"", ""metadata"": { ""type"": ""comicSeries"", ""name"": ""Saga"", ""cid"": 49901 } }");

            Subject.Read(_folder).Should().ContainSingle().Which.Should().BeEquivalentTo(new { Name = "ComicVine", ExternalId = "49901" });
        }

        [Test]
        public void should_read_comicvine_id_from_mylar_comicid()
        {
            GivenFile("series.json", @"{ ""version"": ""1.0.2"", ""metadata"": { ""type"": ""comicSeries"", ""publisher"": ""Quillmark Press"", ""name"": ""Series Title"", ""comicid"": 49901, ""year"": 2020, ""booktype"": ""Print"" } }");

            Subject.Read(_folder).Should().ContainSingle().Which.Should().BeEquivalentTo(new { Name = "ComicVine", ExternalId = "49901" });
        }

        [Test]
        public void should_skip_placeholder_comicid()
        {
            GivenFile("series.json", @"{ ""version"": ""1.0.2"", ""metadata"": { ""type"": ""comicSeries"", ""name"": ""Series Title"", ""comicid"": 0, ""booktype"": ""Print"" } }");

            Subject.Read(_folder).Should().BeEmpty();
        }

        [Test]
        public void should_skip_broken_series_json()
        {
            GivenFile("series.json", "{ not json");

            Subject.Read(_folder).Should().BeEmpty();
        }

        [Test]
        public void should_read_url_from_cvinfo()
        {
            GivenFile("cvinfo", "https://comicvine.gamespot.com/saga/4050-49901/\n");

            Subject.Read(_folder).Should().ContainSingle().Which.Url.Should().Be("https://comicvine.gamespot.com/saga/4050-49901/");
        }

        [Test]
        public void should_read_series_id_from_metron_info()
        {
            GivenMetronInfo("Saga 001.cbz", "Metron", "2185");

            Subject.Read(_folder).Should().ContainSingle().Which.Should().BeEquivalentTo(new { Name = "Metron", ExternalId = "2185" });
        }

        [Test]
        public void should_ignore_metron_series_id_without_primary_source()
        {
            GivenMetronInfo("Saga 001.cbz", "Comic Vine", "2185", primary: false);

            Subject.Read(_folder).Should().BeEmpty();
        }

        [Test]
        public void should_read_web_link_from_comic_info()
        {
            GivenComicInfo("Saga 001.cbz", "https://metron.cloud/issue/saga-2012-1/");

            Subject.Read(_folder).Should().ContainSingle().Which.Url.Should().Be("https://metron.cloud/issue/saga-2012-1/");
        }

        [Test]
        public void should_open_at_most_three_archives()
        {
            for (var i = 1; i <= 9; i++)
            {
                GivenFile($"Saga {i:000}.cbz");
            }

            Subject.Read(_folder);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.ExtractMetadata(It.IsAny<string>()), Times.Exactly(3));
            Mocker.GetMock<IComicArchiveService>().Verify(v => v.ExtractMetadata(Path.Combine(_folder, "Saga 001.cbz")), Times.Once());
            Mocker.GetMock<IComicArchiveService>().Verify(v => v.ExtractMetadata(Path.Combine(_folder, "Saga 009.cbz")), Times.Once());
            Mocker.GetMock<IComicArchiveService>().Verify(v => v.ExtractComicInfo(It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IComicArchiveService>().Verify(v => v.ExtractMetronInfo(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_only_sample_archives()
        {
            GivenFile("001.pdf");
            GivenFile("002.cbz");
            GivenFile("003.pdf");
            GivenFile("004.cbr");
            GivenFile("005.pdf");

            Subject.Read(_folder);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.ExtractMetadata(It.IsAny<string>()), Times.Exactly(2));
            Mocker.GetMock<IComicArchiveService>().Verify(v => v.ExtractMetadata(It.Is<string>(p => p.EndsWith(".pdf"))), Times.Never());
        }

        [Test]
        public void should_keep_distinct_links_only()
        {
            GivenComicInfo("Saga 001.cbz", "https://metron.cloud/series/saga-2012/");
            GivenComicInfo("Saga 002.cbz", "https://metron.cloud/series/saga-2012/");

            Subject.Read(_folder).Should().ContainSingle();
        }

        [Test]
        public void should_keep_folder_links_when_listing_archives_fails()
        {
            GivenFile("cvinfo", "https://comicvine.gamespot.com/saga/4050-49901/");
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(_folder, false)).Throws(new IOException("gone"));

            Subject.Read(_folder).Should().ContainSingle().Which.Url.Should().Be("https://comicvine.gamespot.com/saga/4050-49901/");
        }

        [Test]
        public void should_keep_links_that_differ_by_case()
        {
            GivenComicInfo("Saga 001.cbz", "https://example.org/series/AbC");
            GivenComicInfo("Saga 002.cbz", "https://example.org/series/abc");

            Subject.Read(_folder).Should().HaveCount(2);
        }

        [Test]
        public void should_return_nothing_for_folder_without_ids()
        {
            GivenFile("Saga 001.cbz");
            GivenFile("cover.jpg");

            Subject.Read(_folder).Should().BeEmpty();
        }

        [Test]
        public void should_return_nothing_for_missing_folder()
        {
            Subject.Read("/library/Missing".AsOsAgnostic()).Should().BeEmpty();
        }
    }
}
