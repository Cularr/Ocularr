using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Moq;
using NLog;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Quality;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    [Category("MediaFiles")]
    [NonParallelizable]
    public class ComicFileInfoReaderFixture
    {
        private static readonly List<MediaFixtureCase> Catalog = MediaFixtureCatalog.Load();
        private readonly List<string> _sampledEntries = new();
        private LogFactory _logs;
        private Logger _logger;
        private ComicArchiveService _archive;
        private ComicArchiveMetadataReader _metadata;
        private ComicArchiveWriter _writer;
        private ComicFileInfoReader _reader;
        private string _root;

        public static IEnumerable<TestCaseData> MediaCases => Catalog.Select(c => new TestCaseData(c.Path).SetName("should_read_media(" + c.Path + ")"));

        [OneTimeSetUp]
        public async Task PrepareMedia()
        {
            _root = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Media");
            await MediaFixtureStore.EnsureAvailable(_root, Catalog.Select(c => c.Path).ToArray(), MediaFixtureStore.DownloadRelease);
            _logs = new LogFactory();
            _logger = _logs.GetLogger(nameof(ComicFileInfoReaderFixture));

            var disk = new Mock<IDiskProvider>(MockBehavior.Strict);
            disk.Setup(x => x.FileExists(It.IsAny<string>())).Returns((string p) => File.Exists(p));
            disk.Setup(x => x.FolderExists(It.IsAny<string>())).Returns((string p) => Directory.Exists(p));
            disk.Setup(x => x.GetFileSize(It.IsAny<string>())).Returns((string p) => new FileInfo(p).Length);
            disk.Setup(x => x.ReadAllText(It.IsAny<string>())).Returns((string p) => File.ReadAllText(p));
            disk.Setup(x => x.OpenReadStream(It.IsAny<string>())).Returns((string p) => File.OpenRead(p));
            disk.Setup(x => x.GetFiles(It.IsAny<string>(), It.IsAny<bool>())).Returns((string p, bool recursive) => Directory.GetFiles(p, "*", recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly));
            disk.Setup(x => x.ReplaceFile(It.IsAny<string>(), It.IsAny<string>())).Callback((string source, string destination) => File.Move(source, destination, true));
            disk.Setup(x => x.OpenWriteStream(It.IsAny<string>())).Returns((string p) => new FileStream(p, FileMode.Create));
            disk.Setup(x => x.DeleteFile(It.IsAny<string>())).Callback((string p) => File.Delete(p));
            var comic = new ComicInfoXmlParser(_logger);
            var metron = new MetronInfoXmlParser(_logger);
            var inspector = new ComicContainerInspector(disk.Object);
            _archive = new ComicArchiveService(disk.Object, inspector, _logger);
            _metadata = new ComicArchiveMetadataReader(_archive, comic, new CoMetXmlParser(_logger), metron, new ComicBookInfoParser(_logger), disk.Object, _logger);
            _writer = new ComicArchiveWriter(new ComicInfoXmlWriter(), new MetronInfoXmlWriter(), disk.Object, inspector, new Mock<IMediaFileAttributeService>().Object, _logger);
            var traced = new Mock<IComicArchiveService>(MockBehavior.Strict);
            traced.Setup(x => x.GetImageEntries(It.IsAny<string>())).Returns((string p) => _archive.GetImageEntries(p));
            traced.Setup(x => x.ReadEntries(It.IsAny<string>(), It.IsAny<IReadOnlyCollection<string>>())).Returns((string p, IReadOnlyCollection<string> entries) =>
                _archive.ReadEntries(p, entries).Select(e =>
                {
                    _sampledEntries.Add(e.Entry);
                    return e;
                }));
            var cache = new Mock<IComicReadCache>().Object;
            _reader = new ComicFileInfoReader(disk.Object, inspector, traced.Object, _metadata, new ComicTagReader(), new ComicEbookInfoReader(disk.Object, _logger), cache, new ComicPdfReader(disk.Object, cache, new PdfMetadataReader(_logger), new ComicPdfSafety(new ComicPdfStreamDecoder(), new ComicPdfTokenizer()), new ComicPdfPageSampler(new ComicPdfColor(new ComicPdfImageInspector(new ComicPdfStreamDecoder()))), _logger), _logger);
        }

        [OneTimeTearDown]
        public void DisposeLogging() => _logs?.Dispose();

        [TestCaseSource(nameof(MediaCases))]
        public void should_read_media(string relative)
        {
            var fixture = Catalog.Single(c => c.Path == relative);
            _sampledEntries.Clear();

            var actual = _reader.GetComicInfo(Path.Combine(_root, relative));
            var quality = new AugmentQualityFromMediaInfo(_logger).AugmentQuality(new LocalWork { MediaInfo = actual }, null);

            actual.Should().NotBeNull(relative);

            using (new AssertionScope(relative))
            {
                foreach (var expected in fixture.Expected)
                {
                    if (expected.Key == "SampleEntries")
                    {
                        _sampledEntries.Should().BeEquivalentTo(expected.Value.EnumerateArray().Select(x => x.GetString()), "these images should actually be opened for sampling");
                    }
                    else if (expected.Key == "MustSampleEntries")
                    {
                        foreach (var entry in expected.Value.EnumerateArray())
                        {
                            _sampledEntries.Should().Contain(entry.GetString(), "the story image must be sampled");
                        }
                    }
                    else if (expected.Key == "ResolutionTier")
                    {
                        (quality?.Resolution.ToString()).Should().Be(expected.Value.GetString(), expected.Key);
                    }
                    else
                    {
                        var property = actual.GetType().GetProperty(expected.Key);
                        property.Should().NotBeNull("the expectation {0} must name a model property", expected.Key);
                        var wanted = expected.Value.ValueKind == JsonValueKind.Null ? null : expected.Value.ToString();
                        var value = property?.GetValue(actual);
                        var text = value == null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
                        text.Should().BeEquivalentTo(wanted, expected.Key);
                    }
                }
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void should_round_trip_metadata_without_changing_pages(bool metron)
        {
            var copy = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".cbz");

            try
            {
                File.Copy(Path.Combine(_root, "ArchiveFormats/format_cbz.cbz"), copy);
                var before = PageHashes(copy);

                if (metron)
                {
                    _writer.WriteMetadata(copy, null, new MetronInfoModel { Series = new MetronInfoSeries { Name = "Round trip" }, PageCount = 3 });
                }
                else
                {
                    _writer.WriteMetadata(copy, new ComicInfoModel { Series = "Round trip", PageCount = 3 }, null);
                }

                var after = PageHashes(copy);

                using (new AssertionScope())
                {
                    after.Should().BeEquivalentTo(before, "metadata writing must preserve every page");

                    if (metron)
                    {
                        var metadata = _metadata.ExtractMetronInfo(copy);
                        (metadata?.Series?.Name).Should().Be("Round trip");
                        (metadata?.PageCount).Should().Be(3);
                    }
                    else
                    {
                        var metadata = _metadata.ExtractComicInfo(copy);
                        (metadata?.Series).Should().Be("Round trip");
                        (metadata?.PageCount).Should().Be(3);
                    }
                }
            }
            finally
            {
                File.Delete(copy);
            }
        }

        [TestCase("format_cbz.cbz", true)]
        [TestCase("format_zip.zip", true)]
        [TestCase("format_cbr.cbr", false)]
        [TestCase("format_cb7.cb7", false)]
        public void should_support_writing_only_to_writable_containers(string name, bool writable)
        {
            var path = Path.Combine(_root, "ArchiveFormats", name);

            var result = _writer.CanWrite(path);

            result.Should().Be(writable);
        }

        private Dictionary<string, string> PageHashes(string path)
        {
            return _archive.ReadEntries(path, _archive.GetImageEntries(path)).ToDictionary(e => e.Entry, e =>
            {
                using var stream = e.Data;
                return Convert.ToHexString(SHA256.HashData(stream));
            });
        }
    }
}
