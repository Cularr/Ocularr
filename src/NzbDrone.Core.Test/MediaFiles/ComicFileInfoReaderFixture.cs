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
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Quality;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;
using NzbDrone.Test.Common.Categories;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    [DiskAccessTest]
    [NonParallelizable]
    public class ComicFileInfoReaderFixture : CoreTest<ComicFileInfoReader>
    {
        private static readonly List<MediaFixtureCase> Catalog = MediaFixtureCatalog.Load();
        private static readonly Dictionary<string, int> BrokenMediaWarns = new()
        {
            { "EdgeCases/corrupt_cbz.cbz", 3 },
            { "EdgeCases/corrupt_epub.epub", 1 },
            { "EdgeCases/corrupt_mobi.mobi", 1 },
            { "EdgeCases/corrupt_pdf.pdf", 1 },
            { "EdgeCases/invalid_xml.cbz", 1 },
            { "EdgeCases/oversized_metadata.cbz", 1 },
            { "MetadataFormats/metadata_invalid_metron_fallback.cbz", 1 }
        };

        private readonly List<string> _sampledEntries = new();
        private string _root;

        public static IEnumerable<TestCaseData> MediaCases => Catalog.Select(c => new TestCaseData(c.Path).SetName("should_read_media(" + c.Path + ")"));

        [OneTimeSetUp]
        public async Task PrepareMedia()
        {
            _root = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Media");
            await MediaFixtureStore.EnsureAvailable(_root, Catalog.Select(c => c.Path).ToArray(), MediaFixtureStore.DownloadRelease);
        }

        [SetUp]
        public void Setup()
        {
            Mocker.GivenRealDisk();
            Mocker.GetMock<IDiskProvider>().Setup(x => x.GetFileSize(It.IsAny<string>())).Returns((string p) => new FileInfo(p).Length);
            Mocker.GivenVipsImageService();

            Mocker.SetConstant<IComicContainerInspector>(Mocker.Resolve<ComicContainerInspector>());
            Mocker.SetConstant<IComicInfoXmlParser>(Mocker.Resolve<ComicInfoXmlParser>());
            Mocker.SetConstant<ICoMetXmlParser>(Mocker.Resolve<CoMetXmlParser>());
            Mocker.SetConstant<IMetronInfoXmlParser>(Mocker.Resolve<MetronInfoXmlParser>());
            Mocker.SetConstant<IComicBookInfoParser>(Mocker.Resolve<ComicBookInfoParser>());
            Mocker.SetConstant<IComicInfoXmlWriter>(Mocker.Resolve<ComicInfoXmlWriter>());
            Mocker.SetConstant<IMetronInfoXmlWriter>(Mocker.Resolve<MetronInfoXmlWriter>());
            Mocker.SetConstant<IComicTagReader>(Mocker.Resolve<ComicTagReader>());
            Mocker.SetConstant<IComicEbookInfoReader>(Mocker.Resolve<ComicEbookInfoReader>());
            Mocker.SetConstant<IComicBookReader>(Mocker.Resolve<ComicBookReader>());
            Mocker.SetConstant<IPdfMetadataReader>(Mocker.Resolve<PdfMetadataReader>());
            Mocker.SetConstant<IComicPdfStreamDecoder>(Mocker.Resolve<ComicPdfStreamDecoder>());
            Mocker.SetConstant<IComicPdfTokenizer>(Mocker.Resolve<ComicPdfTokenizer>());
            Mocker.SetConstant<IComicPdfSafety>(Mocker.Resolve<ComicPdfSafety>());
            Mocker.SetConstant<IComicPdfImageInspector>(Mocker.Resolve<ComicPdfImageInspector>());
            Mocker.SetConstant<IComicPdfColor>(Mocker.Resolve<ComicPdfColor>());
            Mocker.SetConstant<IComicPdfPageSampler>(Mocker.Resolve<ComicPdfPageSampler>());
            Mocker.SetConstant<IComicPdfReader>(Mocker.Resolve<ComicPdfReader>());

            var archive = Mocker.Resolve<ComicArchiveService>();
            Mocker.SetConstant<IComicArchiveService>(archive);
            Mocker.SetConstant<IComicArchiveMetadataReader>(Mocker.Resolve<ComicArchiveMetadataReader>());

            var traced = new Mock<IComicArchiveService>(MockBehavior.Strict);
            traced.Setup(x => x.GetImageEntries(It.IsAny<string>())).Returns((string p) => archive.GetImageEntries(p));
            traced.Setup(x => x.ReadEntries(It.IsAny<string>(), It.IsAny<IReadOnlyCollection<string>>())).Returns((string p, IReadOnlyCollection<string> entries) =>
                archive.ReadEntries(p, entries).Select(e =>
                {
                    _sampledEntries.Add(e.Entry);
                    return e;
                }));
            Mocker.SetConstant(traced.Object);
        }

        [TestCaseSource(nameof(MediaCases))]
        public void should_read_media(string relative)
        {
            var fixture = Catalog.Single(c => c.Path == relative);
            _sampledEntries.Clear();

            var actual = Subject.GetComicInfo(Path.Combine(_root, relative));
            var quality = new AugmentQualityFromMediaInfo(TestLogger).AugmentQuality(new LocalWork { MediaInfo = actual }, null);
            ExceptionVerification.ExpectedWarns(BrokenMediaWarns.GetValueOrDefault(relative));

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
                    Mocker.Resolve<ComicArchiveWriter>().WriteMetadata(copy, null, new MetronInfoModel { Series = new MetronInfoSeries { Name = "Round trip" }, PageCount = 3 });
                }
                else
                {
                    Mocker.Resolve<ComicArchiveWriter>().WriteMetadata(copy, new ComicInfoModel { Series = "Round trip", PageCount = 3 }, null);
                }

                var after = PageHashes(copy);

                using (new AssertionScope())
                {
                    after.Should().BeEquivalentTo(before, "metadata writing must preserve every page");

                    if (metron)
                    {
                        var metadata = Mocker.Resolve<IComicArchiveMetadataReader>().ExtractMetronInfo(copy);
                        (metadata?.Series?.Name).Should().Be("Round trip");
                        (metadata?.PageCount).Should().Be(3);
                    }
                    else
                    {
                        var metadata = Mocker.Resolve<IComicArchiveMetadataReader>().ExtractComicInfo(copy);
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

            var result = Mocker.Resolve<ComicArchiveWriter>().CanWrite(path);

            result.Should().Be(writable);
        }

        private Dictionary<string, string> PageHashes(string path)
        {
            var archive = Mocker.Resolve<ComicArchiveService>();

            return archive.ReadEntries(path, archive.GetImageEntries(path)).ToDictionary(e => e.Entry, e =>
            {
                using var stream = e.Data;
                return SHA256.HashData(stream).ToHexString();
            });
        }
    }
}
