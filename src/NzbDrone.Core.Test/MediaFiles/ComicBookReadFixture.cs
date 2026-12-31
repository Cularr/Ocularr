using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using Moq;
using Newtonsoft.Json;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.MediaFiles.BookMetadata;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicBookReadFixture : CoreTest<EvidenceReader>
    {
        private const string Opf = @"<?xml version=""1.0""?>
<package xmlns=""http://www.idpf.org/2007/opf"" version=""2.0"" unique-identifier=""id"">
  <metadata xmlns:dc=""http://purl.org/dc/elements/1.1/"" xmlns:opf=""http://www.idpf.org/2007/opf"">
    <dc:title>Series Title Vol. 3</dc:title>
    <dc:creator>Pebble</dc:creator>
    <dc:publisher>Seven Oasis</dc:publisher>
    <dc:language>en</dc:language>
    <dc:date>2014-06-17</dc:date>
    <dc:identifier id=""id"">urn:isbn:9781626920484</dc:identifier>
    <meta name=""calibre:series"" content=""Series Title""/>
    <meta name=""calibre:series_index"" content=""3""/>
  </metadata>
  <manifest>
    <item id=""ncx"" href=""toc.ncx"" media-type=""application/x-dtbncx+xml""/>
    <item id=""p1"" href=""p1.xhtml"" media-type=""application/xhtml+xml""/>
    <item id=""p2"" href=""p2.xhtml"" media-type=""application/xhtml+xml""/>
    <item id=""i1"" href=""i1.jpg"" media-type=""image/jpeg""/>
    <item id=""i2"" href=""i2.jpg"" media-type=""image/jpeg""/>
  </manifest>
  <spine toc=""ncx""><itemref idref=""p1""/><itemref idref=""p2""/></spine>
</package>";

        private const string Toc = @"<?xml version=""1.0""?><ncx xmlns=""http://www.daisy.org/z3986/2005/ncx/"" version=""2005-1""><head/><docTitle><text>t</text></docTitle><navMap><navPoint id=""n1"" playOrder=""1""><navLabel><text>1</text></navLabel><content src=""p1.xhtml""/></navPoint></navMap></ncx>";

        private const string ExpectedEpubEvidence = @"{""links"":[],""isbns"":[""9781626920484""],""seriesTitle"":""Series Title"",""seriesTitleSource"":""Book metadata"",""alternativeSeriesTitles"":[],""workTitle"":""Series Title Vol. 3"",""number"":""3"",""creators"":[""Pebble""],""publisher"":""Seven Oasis"",""language"":""en"",""year"":2014,""month"":6,""format"":""epub"",""hasFileNameTitle"":true,""folderLinks"":[],""sources"":""ids, book, container, fileName, folder"",""consumerData"":{},""overrides"":""none"",""hasTagSeries"":true,""hasTags"":true,""isNumberless"":false}";
        private const string ExpectedEpubMediaInfo = @"{""schemaRevision"":1,""containerFormat"":""epub"",""isEncrypted"":false,""pageCount"":2,""imageFormat"":""JPEG"",""imageWidth"":140,""imageHeight"":200,""colorProfile"":""partialColor"",""jpegQuality"":75,""translationType"":""unknown"",""isUpscaled"":false,""isCoverToCover"":false,""qualitySource"":""digital"",""title"":""Series Title Vol. 3"",""languageISO"":""en"",""isRightToLeft"":false,""isWebtoon"":false,""isVector"":false,""writers"":""Pebble""}";
        private const string ExpectedMobiEvidence = @"{""links"":[],""isbns"":[""9781626920484""],""alternativeSeriesTitles"":[],""workTitle"":""Series Title Vol. 3"",""creators"":[""Pebble""],""publisher"":""Seven Oasis"",""language"":""en"",""year"":2014,""month"":6,""format"":""mobi"",""hasFileNameTitle"":true,""folderLinks"":[],""sources"":""ids, book, container, fileName, folder"",""consumerData"":{},""overrides"":""none"",""hasTagSeries"":false,""hasTags"":true,""isNumberless"":false}";
        private const string ExpectedMobiMediaInfo = @"{""schemaRevision"":1,""containerFormat"":""MOBI"",""isEncrypted"":false,""pageCount"":1,""imageFormat"":""JPEG"",""imageWidth"":140,""imageHeight"":200,""colorProfile"":""standardRGB"",""jpegQuality"":75,""translationType"":""unknown"",""isUpscaled"":false,""isCoverToCover"":false,""qualitySource"":""digital"",""title"":""Series Title 3"",""languageISO"":""en"",""publisher"":""Seven Oasis"",""isRightToLeft"":false,""isWebtoon"":false,""isVector"":false,""writers"":""Pebble""}";

        private readonly Dictionary<string, int> _opened = new();

        [SetUp]
        public void Setup()
        {
            Mocker.GivenPdfReader();
            Mocker.SetConstant<ICacheManager>(new CacheManager());
            Mocker.SetConstant<IComicReadCache>(Mocker.Resolve<ComicReadCache>());
            Mocker.GivenComicInfoReaders();

            _opened.Clear();

            var disk = Mocker.GetMock<IDiskProvider>();
            disk.Setup(s => s.FileExists(It.IsAny<string>())).Returns<string>(File.Exists);
            disk.Setup(s => s.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            disk.Setup(s => s.GetFileSize(It.IsAny<string>())).Returns<string>(p => new FileInfo(p).Length);
            disk.Setup(s => s.FileGetLastWrite(It.IsAny<string>())).Returns<string>(File.GetLastWriteTimeUtc);
            disk.Setup(s => s.FileGetCreationTime(It.IsAny<string>())).Returns<string>(File.GetCreationTimeUtc);
            disk.Setup(s => s.GetFiles(It.IsAny<string>(), It.IsAny<bool>())).Returns<string, bool>((p, r) => Directory.GetFiles(p, "*", r ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly));
            disk.Setup(s => s.FolderGetLastWrite(It.IsAny<string>())).Returns<string>(p => Directory.GetFiles(p, "*", SearchOption.AllDirectories).Select(File.GetLastWriteTimeUtc).DefaultIfEmpty(Directory.GetLastWriteTimeUtc(p)).Max());
            disk.Setup(s => s.OpenReadStream(It.IsAny<string>())).Returns<string>(p =>
            {
                _opened[p] = _opened.GetValueOrDefault(p) + 1;
                return File.OpenRead(p);
            });
        }

        private static byte[] Jpeg(byte red)
        {
            return MediaFixtureStore.ReadPage($"ImageFormats/Pages/rgb_{red}-40-80_140x200.jpg");
        }

        private static byte[] Page(string image)
        {
            return Encoding.UTF8.GetBytes($@"<?xml version=""1.0""?><html xmlns=""http://www.w3.org/1999/xhtml""><head><title>p</title></head><body><img src=""{image}""/></body></html>");
        }

        private string GivenEpub()
        {
            var path = Path.Combine(TempFolder, "Series Title v03.epub");
            File.WriteAllBytes(path, TestBooks.Epub(Opf, new EpubEntry("OEBPS/toc.ncx", Encoding.UTF8.GetBytes(Toc)), new EpubEntry("OEBPS/p1.xhtml", Page("i1.jpg")), new EpubEntry("OEBPS/p2.xhtml", Page("i2.jpg")), new EpubEntry("OEBPS/i1.jpg", Jpeg(220)), new EpubEntry("OEBPS/i2.jpg", Jpeg(30))));

            return path;
        }

        private string GivenMobi()
        {
            var path = Path.Combine(TempFolder, "Series Title v03.mobi");
            File.WriteAllBytes(path, TestBooks.Mobi("Series Title 3", new[] { (100, "Pebble"), (101, "Seven Oasis"), (104, "9781626920484"), (106, "2014-06-17"), (503, "Series Title Vol. 3"), (524, "en") }, Jpeg(220)));

            return path;
        }

        private static string Describe(LocalWorkEvidence evidence)
        {
            evidence.Path = null;
            evidence.FileVersion = null;
            evidence.FolderTitle = null;
            evidence.FileInfo = null;

            return evidence.ToJson(Formatting.None);
        }

        private (string Evidence, string MediaInfo) Import(string path)
        {
            var evidence = Subject.ReadForImport(new[] { path }).Single();
            var mediaInfo = Mocker.Resolve<ComicFileInfoReader>().GetComicInfo(path);

            return (Describe(evidence), mediaInfo.ToJson(Formatting.None));
        }

        [Test]
        public void should_keep_epub_evidence_and_media_info()
        {
            var (evidence, mediaInfo) = Import(GivenEpub());

            evidence.Should().Be(ExpectedEpubEvidence);
            mediaInfo.Should().Be(ExpectedEpubMediaInfo);
        }

        [Test]
        public void should_keep_mobi_evidence_and_media_info()
        {
            var (evidence, mediaInfo) = Import(GivenMobi());

            evidence.Should().Be(ExpectedMobiEvidence);
            mediaInfo.Should().Be(ExpectedMobiMediaInfo);
        }

        [Test]
        public void should_open_epub_once_per_import()
        {
            var path = GivenEpub();

            Import(path);

            _opened[path].Should().Be(1);
        }

        [Test]
        public void should_open_mobi_once_per_import()
        {
            var path = GivenMobi();

            Import(path);

            _opened[path].Should().Be(1);
        }

        [Test]
        public void should_read_comic_folder_metadata_once_per_import()
        {
            var folder = Path.Combine(TempFolder, "Series Title 001");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "001.jpg"), Jpeg(220));
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetadata(folder)).Returns(new ComicMetadata { ComicInfo = new ComicInfoModel { Series = "Series Title" } });

            Import(folder);

            Mocker.GetMock<IComicArchiveMetadataReader>().Verify(s => s.ExtractMetadata(folder), Times.Once());
        }

        [TestCase("Series Title v03.epub", "epub")]
        [TestCase("Series Title v03.mobi", "MOBI")]
        public void should_read_unreadable_book_as_book_without_pages(string name, string format)
        {
            var path = Path.Combine(TempFolder, name);
            File.WriteAllBytes(path, new byte[] { 1, 2, 3 });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(path)).Throws(new UnauthorizedAccessException("denied"));

            var mediaInfo = Mocker.Resolve<ComicFileInfoReader>().GetComicInfo(path);

            mediaInfo.Should().NotBeNull();
            mediaInfo.ContainerFormat.Should().Be(format);
            mediaInfo.PageCount.Should().Be(0);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_read_book_again_after_it_became_readable()
        {
            var path = GivenEpub();
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(path)).Throws(new UnauthorizedAccessException("denied"));
            Mocker.Resolve<ComicFileInfoReader>().GetComicInfo(path);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(path)).Returns<string>(File.OpenRead);

            Mocker.Resolve<ComicFileInfoReader>().GetComicInfo(path).PageCount.Should().Be(2);
            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase(".azw.res")]
        [TestCase(".azw6")]
        public void should_read_kindle_book_again_after_hd_companion_was_added(string companion)
        {
            var path = GivenMobi();
            var reader = Mocker.Resolve<ComicFileInfoReader>();

            reader.GetComicInfo(path);
            File.WriteAllBytes(Path.ChangeExtension(path, companion), File.ReadAllBytes(path));
            reader.GetComicInfo(path);

            _opened[path].Should().Be(2);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_sample_comic_folder_again_after_pages_became_readable()
        {
            var folder = Path.Combine(TempFolder, "Series Title 002");
            var page = Path.Combine(folder, "001.jpg");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(page, Jpeg(220));
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetadata(folder)).Returns(new ComicMetadata());
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(page)).Throws(new UnauthorizedAccessException("denied"));
            var reader = Mocker.Resolve<ComicFileInfoReader>();

            reader.GetComicInfo(folder);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(page)).Returns<string>(File.OpenRead);

            reader.GetComicInfo(folder).ImageWidth.Should().Be(140);
        }
    }
}
