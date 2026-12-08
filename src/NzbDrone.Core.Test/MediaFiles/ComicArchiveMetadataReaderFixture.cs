using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicArchiveMetadataReaderFixture : ComicArchiveFixtureBase<ComicArchiveMetadataReader>
    {
        [Test]
        public void should_extract_metadata_of_folder_regardless_of_file_name_case()
        {
            GivenRealParsers();
            var folder = GivenComicFolder();
            File.WriteAllText(Path.Combine(folder, "comicinfo.xml"), "<ComicInfo><Series>Lower</Series></ComicInfo>");
            File.WriteAllText(Path.Combine(folder, "metroninfo.xml"), "<MetronInfo><Number>7</Number></MetronInfo>");

            var metadata = Subject.ExtractMetadata(folder);

            metadata.ComicInfo.Series.Should().Be("Lower");
            metadata.MetronInfo.Number.Should().Be("7");
        }

        [Test]
        public void should_use_first_comicinfo_entry_of_archive()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("ComicInfo.xml", "<ComicInfo><Series>First</Series></ComicInfo>"), ("extra/ComicInfo.xml", "<ComicInfo><Series>Second</Series></ComicInfo>"), ("001.jpg", "page"));

            Subject.ExtractMetadata(path).ComicInfo.Series.Should().Be(Subject.ExtractComicInfo(path).Series);
        }

        [Test]
        public void should_fall_back_to_comet_of_archive()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("Series Title 001/CoMet.xml", "<comet><series>Series Title</series><issue>1</issue><writer>Cedar Meadow</writer></comet>"), ("Series Title 001/001.jpg", "page"));

            var metadata = Subject.ExtractMetadata(path);

            metadata.ComicInfo.Series.Should().Be("Series Title");
            metadata.ComicInfo.Number.Should().Be("1");
            metadata.ComicInfo.Writer.Should().Be("Cedar Meadow");
        }

        [Test]
        public void should_not_treat_comet_as_existing_comicinfo()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("CoMet.xml", "<comet><series>Series Title</series></comet>"), ("001.jpg", "page"));
            var folder = GivenComicFolder();
            File.WriteAllText(Path.Combine(folder, "CoMet.xml"), "<comet><series>Series Title</series></comet>");

            Subject.ExtractComicInfo(path).Should().BeNull();
            Subject.ExtractComicInfo(folder).Should().BeNull();
        }

        [Test]
        public void should_prefer_comicinfo_over_comet()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("comet.xml", "<comet><series>CoMet</series></comet>"), ("ComicInfo.xml", "<ComicInfo><Series>ComicInfo</Series></ComicInfo>"), ("001.jpg", "page"));

            Subject.ExtractMetadata(path).ComicInfo.Series.Should().Be("ComicInfo");
            Subject.ExtractComicInfo(path).Series.Should().Be("ComicInfo");
        }

        [Test]
        public void should_fall_back_to_comet_of_folder()
        {
            GivenRealParsers();
            var folder = GivenComicFolder();
            File.WriteAllText(Path.Combine(folder, "comet.xml"), "<comet><series>Series Title</series></comet>");

            Subject.ExtractMetadata(folder).ComicInfo.Series.Should().Be("Series Title");
        }

        [Test]
        public void should_prefer_root_comicinfo_over_nested_entry()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("old/ComicInfo.xml", "<ComicInfo><Series>Other Series</Series></ComicInfo>"), ("old/MetronInfo.xml", "<MetronInfo><Number>2</Number></MetronInfo>"), ("ComicInfo.xml", "<ComicInfo><Series>Series Title</Series></ComicInfo>"), ("MetronInfo.xml", "<MetronInfo><Number>1</Number></MetronInfo>"), ("001.jpg", "page"));

            var metadata = Subject.ExtractMetadata(path);

            metadata.ComicInfo.Series.Should().Be("Series Title");
            metadata.MetronInfo.Number.Should().Be("1");
            Subject.ExtractComicInfo(path).Series.Should().Be("Series Title");
            Subject.ExtractMetronInfo(path).Number.Should().Be("1");
        }

        [Test]
        public void should_read_nested_comicinfo_without_root_entry()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("old/ComicInfo.xml", "<ComicInfo><Series>Series Title</Series></ComicInfo>"), ("001.jpg", "page"));

            Subject.ExtractMetadata(path).ComicInfo.Series.Should().Be("Series Title");
            Subject.ExtractComicInfo(path).Series.Should().Be("Series Title");
        }

        [Test]
        public void should_read_metron_info_of_comic_folder()
        {
            GivenRealParsers();
            var folder = GivenComicFolder();

            Writer.WriteMetadata(folder, null, new MetronInfoModel { Number = "7" });

            Subject.ExtractMetronInfo(folder).Number.Should().Be("7");
        }

        [TestCase(".cbz")]
        [TestCase(".cbr")]
        public void should_fall_back_to_comicbookinfo_comment(string extension)
        {
            GivenRealParsers();
            var path = TestArchives.SetComment(GivenZip(extension, ("001.jpg", "page")), ReadAllText("Files/Comics/ComicBookInfo/comictagger-full.json"));

            var metadata = Subject.ExtractMetadata(path);

            metadata.ComicInfo.Series.Should().Be("Ocularr Test");
            metadata.ComicInfo.Number.Should().Be("12");
            metadata.ComicInfo.Writer.Should().Be("Teal Theater");
            Subject.ExtractComicInfo(path).Should().BeNull();
        }

        [Test]
        public void should_read_unicode_comicbookinfo_comment()
        {
            GivenRealParsers();
            var path = TestArchives.SetComment(GivenZip(".cbz", ("001.jpg", "page")), ReadAllText("Files/Comics/ComicBookInfo/comictagger-unicode.json"));

            Subject.ExtractMetadata(path).ComicInfo.Series.Should().Be("シリーズタイトル");
        }

        [Test]
        public void should_fall_back_to_comicbookinfo_file()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("comic-book-info.json", ReadAllText("Files/Comics/ComicBookInfo/comicbox-full.json")), ("001.jpg", "page"));

            var metadata = Subject.ExtractMetadata(path);

            metadata.ComicInfo.Series.Should().Be("Ocularr Test");
            metadata.ComicInfo.Day.Should().Be(9);
        }

        [Test]
        public void should_prefer_comicinfo_over_comicbookinfo()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", ("ComicInfo.xml", "<ComicInfo><Series>ComicInfo</Series></ComicInfo>"), ("001.jpg", "page"));
            TestArchives.SetComment(path, ReadAllText("Files/Comics/ComicBookInfo/comictagger-full.json"));

            Subject.ExtractMetadata(path).ComicInfo.Series.Should().Be("ComicInfo");
        }

        [Test]
        public void should_read_comicinfo_sidecar_of_archive_without_comicinfo()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", new TestZipEntry("001.jpg", "page"));
            File.WriteAllText(Path.ChangeExtension(path, "xml"), "<ComicInfo><Series>Series Title</Series><Number>1</Number></ComicInfo>");

            var metadata = Subject.ExtractMetadata(path);

            metadata.ComicInfo.Series.Should().Be("Series Title");
            metadata.ComicInfo.Number.Should().Be("1");
        }

        [Test]
        public void should_prefer_embedded_comicinfo_over_sidecar()
        {
            GivenRealParsers();
            var path = GivenZip(".cbz", new TestZipEntry("ComicInfo.xml", "<ComicInfo><Series>Embedded</Series></ComicInfo>"), new TestZipEntry("001.jpg", "page"));
            File.WriteAllText(Path.ChangeExtension(path, "xml"), "<ComicInfo><Series>Sidecar</Series></ComicInfo>");

            Subject.ExtractMetadata(path).ComicInfo.Series.Should().Be("Embedded");
        }

        [Test]
        public void should_read_comicinfo_sidecar_of_book()
        {
            GivenRealParsers();
            var path = Path.Combine(TempFolder, "Series Title 001.pdf");
            File.WriteAllText(Path.ChangeExtension(path, "xml"), "<ComicInfo><Series>Series Title</Series></ComicInfo>");

            Subject.ExtractSidecarComicInfo(path).Series.Should().Be("Series Title");
        }

        [Test]
        public void should_return_null_without_comicinfo_sidecar()
        {
            GivenRealParsers();

            Subject.ExtractSidecarComicInfo(Path.Combine(TempFolder, "Series Title 001.pdf")).Should().BeNull();
        }

        [Test]
        public void should_ignore_comment_that_is_not_comicbookinfo()
        {
            GivenRealParsers();
            var path = TestArchives.SetComment(GivenZip(".cbz", ("001.jpg", "page")), "Scanned by Example Group");

            Subject.ExtractMetadata(path).HasMetadata.Should().BeFalse();
        }
    }
}
