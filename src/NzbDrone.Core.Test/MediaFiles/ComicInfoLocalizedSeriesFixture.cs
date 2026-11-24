using System.Collections.Generic;
using System.Xml.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicInfoLocalizedSeriesFixture : CoreTest<ComicTagService>
    {
        private WorkFile _file;

        [SetUp]
        public void Setup()
        {
            GivenComicTagServices();

            _file = new WorkFile
            {
                Series = new Series { Title = "Choujin X", OriginalTitle = "超人X", MainTitle = "Choujin X", OriginalLanguage = Language.Japanese },
                Works = new List<Work> { new Work { Number = 59 } },
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" },
                Path = @"C:\library\Choujin X\Chapter 59.cbz".AsOsAgnostic()
            };
        }

        [Test]
        public void should_write_and_read_localized_series_once()
        {
            var writer = Mocker.Resolve<ComicInfoXmlWriter>();
            var parser = Mocker.Resolve<ComicInfoXmlParser>();

            var xml = writer.Write(new ComicInfoModel { Series = "Choujin X", LocalizedSeries = "超人X" });
            var parsed = parser.Parse(xml);

            parsed.LocalizedSeries.Should().Be("超人X");
            parsed.OtherElements.Should().BeEmpty();
            XDocument.Parse(writer.Write(parsed)).Root.Elements("LocalizedSeries").Should().HaveCount(1);
        }

        [Test]
        public void should_not_write_empty_localized_series()
        {
            var xml = Mocker.Resolve<ComicInfoXmlWriter>().Write(new ComicInfoModel { Series = "Choujin X" });

            XDocument.Parse(xml).Root.Elements("LocalizedSeries").Should().BeEmpty();
        }

        [TestCase("超人X", "Choujin Ekkusu", "超人X")]
        [TestCase("Choujin X", "Choujin Ekkusu", "Choujin Ekkusu")]
        [TestCase("choujin x", "Choujin X", null)]
        [TestCase(null, null, null)]
        public void should_use_title_that_differs_from_series_title(string originalTitle, string mainTitle, string expected)
        {
            _file.Series.Value.OriginalTitle = originalTitle;
            _file.Series.Value.MainTitle = mainTitle;

            Subject.GetChapterMetadata(_file).LocalizedSeries.Should().Be(expected);
        }

        [Test]
        public void should_keep_existing_localized_series_when_none_is_known()
        {
            _file.Series.Value.OriginalTitle = null;
            var existing = Subject.GetChapterMetadata(_file);
            existing.LocalizedSeries = "超人エックス";

            Mocker.SetConstant<IMetronInfoXmlWriter>(new MetronInfoXmlWriter());

            GivenComicTagServices();
            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTags).Returns(WriteComicTagsType.AllFiles);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTagsFormat).Returns(WriteComicTagsFormat.ComicInfo);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(_file.Path)).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>().Setup(s => s.CanWrite(_file.Path)).Returns(true);
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(existing);

            Subject.WriteTags(_file, false, true);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.LocalizedSeries == "超人エックス"), It.IsAny<MetronInfoModel>()), Times.Once());
        }
    }
}
