using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicInfo;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras.Metadata.Consumers.ComicInfo
{
    [TestFixture]
    public class ComicInfoMetadataFixture : CoreTest<ComicInfoMetadata>
    {
        private Series _series;
        private WorkFile _workFile;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\Manga\Series Title".AsOsAgnostic())
                                     .With(s => s.Title = "SERIES TITLE")
                                     .Build();

            _workFile = new WorkFile
            {
                Id = 3,
                SeriesId = _series.Id,
                RelativePath = Path.Combine("Volume 01", "Series Title v01.cbz")
            };

            Mocker.SetConstant<IComicInfoXmlWriter>(new ComicInfoXmlWriter());
            Mocker.SetConstant<IMarkdownTextConverter>(new MarkdownTextConverter());
            Mocker.SetConstant<IComicTagMapper>(Mocker.Resolve<ComicTagMapper>());

            Subject.Definition = new MetadataDefinition { Settings = new ComicInfoMetadataSettings() };

            var tagSeries = new ComicTagSeries(_series, _series, new List<string>());

            Mocker.GetMock<IComicTagBuilder>()
                  .Setup(s => s.GetTagSeries(_workFile))
                  .Returns(tagSeries);

            Mocker.GetMock<IComicTagBuilder>()
                  .Setup(s => s.BuildTag(_workFile, tagSeries))
                  .Returns(new ComicTag { Series = "SERIES TITLE", Number = "1", Volume = 1 });
        }

        [Test]
        public void should_write_comic_info_next_to_file()
        {
            var result = Subject.ChapterMetadata(_series, _workFile);

            result.RelativePath.Should().Be(Path.Combine("Volume 01", "Series Title v01.xml"));
            result.Contents.Should().Be(new ComicInfoXmlWriter().Write(new ComicInfoModel { Series = "SERIES TITLE", Number = "1", Volume = 1 }));
            result.Contents.Should().Contain("<ComicInfo").And.Contain("<Series>SERIES TITLE</Series>");
        }

        [Test]
        public void should_write_same_contents_for_unchanged_file()
        {
            var contents = Subject.ChapterMetadata(_series, _workFile).Contents;

            contents.Should().NotBeNullOrWhiteSpace();
            Subject.ChapterMetadata(_series, _workFile).Contents.Should().Be(contents);
        }

        [Test]
        public void should_not_write_for_folder_work()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(Path.Combine(_series.Path, _workFile.RelativePath)))
                  .Returns(true);

            Subject.ChapterMetadata(_series, _workFile).Should().BeNull();

            Mocker.GetMock<IComicTagBuilder>().Verify(s => s.BuildTag(It.IsAny<WorkFile>(), It.IsAny<ComicTagSeries>()), Times.Never());
        }

        [Test]
        public void should_not_write_when_disabled()
        {
            ((ComicInfoMetadataSettings)Subject.Definition.Settings).ChapterMetadata = false;

            Subject.ChapterMetadata(_series, _workFile).Should().BeNull();
        }

        [Test]
        public void should_not_write_without_metadata()
        {
            Mocker.GetMock<IComicTagBuilder>()
                  .Setup(s => s.GetTagSeries(_workFile))
                  .Returns((ComicTagSeries)null);

            Subject.ChapterMetadata(_series, _workFile).Should().BeNull();
        }

        [Test]
        public void should_not_write_series_metadata_or_images()
        {
            Subject.SeriesMetadata(_series, SeriesMetadataReason.Scan).Should().BeNull();
            Subject.SeriesImages(_series).Should().BeEmpty();
            Subject.ChapterImages(_series, _workFile).Should().BeEmpty();
        }

        [TestCase("Series Title v01.xml", "Series Title v01.cbz")]
        [TestCase("Series Title Ch 001.XML", "Series Title Ch 001.pdf")]
        [TestCase("Series Title v01.xml", "Series Title v01.CBZ")]
        public void should_find_own_metadata_files(string file, string workFile)
        {
            GivenFileExists(Path.Combine(_series.Path, "Volume 01", workFile));

            var metadata = Subject.FindMetadataFile(_series, Path.Combine(_series.Path, "Volume 01", file));

            metadata.Type.Should().Be(MetadataType.ChapterMetadata);
            metadata.RelativePath.Should().Be(Path.Combine("Volume 01", file));
        }

        [Test]
        public void should_find_own_metadata_file_named_by_folder()
        {
            GivenFileExists(Path.Combine(_series.Path, "Series Title v04 Ch.008", "abc.cbz"));

            var metadata = Subject.FindMetadataFile(_series, Path.Combine(_series.Path, "Series Title v04 Ch.008", "abc.xml"));

            metadata.Type.Should().Be(MetadataType.ChapterMetadata);
        }

        [Test]
        public void should_ignore_xml_without_matching_work_file()
        {
            GivenFileExists(Path.Combine(_series.Path, "Series Title v04 Ch.008", "abc.cbz"));

            Subject.FindMetadataFile(_series, Path.Combine(_series.Path, "Series Title v04 Ch.008", "notes.xml")).Should().BeNull();
            Subject.FindMetadataFile(_series, Path.Combine(_series.Path, "Volume 01", "Series Title v01.xml")).Should().BeNull();
        }

        [TestCase("Series Title v01.nfo")]
        [TestCase("Series Title v01.cbz")]
        [TestCase("ComicInfo.xml")]
        [TestCase("MetronInfo.xml")]
        [TestCase("cover.xml")]
        public void should_ignore_other_files(string file)
        {
            Subject.FindMetadataFile(_series, Path.Combine(_series.Path, "Volume 01", file)).Should().BeNull();
        }

        private void GivenFileExists(string path)
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(Path.GetDirectoryName(path), false))
                  .Returns(new[] { path, Path.Combine(Path.GetDirectoryName(path), "cover.jpg") });
        }
    }
}
