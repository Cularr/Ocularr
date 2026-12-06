using System.Collections.Generic;
using System.Xml.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicInfoLocalizedSeriesFixture : ComicTagFixtureBase<ComicTagService>
    {
        [SetUp]
        public void SetupFile()
        {
            _file = new WorkFile
            {
                Series = new Series { Title = "Series Title", OriginalTitle = "シリーズタイトル", MainTitle = "Series Title", OriginalLanguage = Language.Japanese },
                Works = new List<Work> { new Work { Number = 59 } },
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" },
                Path = @"C:\library\Series Title\Chapter 59.cbz".AsOsAgnostic()
            };
        }

        [Test]
        public void should_write_and_read_localized_series_once()
        {
            var writer = Mocker.Resolve<ComicInfoXmlWriter>();
            var parser = Mocker.Resolve<ComicInfoXmlParser>();

            var xml = writer.Write(new ComicInfoModel { Series = "Series Title", LocalizedSeries = "シリーズタイトル" });
            var parsed = parser.Parse(xml);

            parsed.LocalizedSeries.Should().Be("シリーズタイトル");
            parsed.OtherElements.Should().BeEmpty();
            XDocument.Parse(writer.Write(parsed)).Root.Elements("LocalizedSeries").Should().HaveCount(1);
        }

        [Test]
        public void should_not_write_empty_localized_series()
        {
            var xml = Mocker.Resolve<ComicInfoXmlWriter>().Write(new ComicInfoModel { Series = "Series Title" });

            XDocument.Parse(xml).Root.Elements("LocalizedSeries").Should().BeEmpty();
        }

        [TestCase("シリーズタイトル", "Alternate Title", "シリーズタイトル")]
        [TestCase("Series Title", "Alternate Title", "Alternate Title")]
        [TestCase("series title", "Series Title", null)]
        [TestCase(null, null, null)]
        public void should_use_title_that_differs_from_series_title(string originalTitle, string mainTitle, string expected)
        {
            _file.Series.Value.OriginalTitle = originalTitle;
            _file.Series.Value.MainTitle = mainTitle;

            BuildComicInfo(_file).LocalizedSeries.Should().Be(expected);
        }

        [Test]
        public void should_keep_existing_localized_series_when_none_is_known()
        {
            _file.Series.Value.OriginalTitle = null;
            var existing = BuildComicInfo(_file);
            existing.LocalizedSeries = "シリーズタイトル";

            GivenWritableFile(ComicTagTestFormat.ComicInfo, null, existing);

            Subject.WriteTags(_file, false, true);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.LocalizedSeries == "シリーズタイトル"), It.IsAny<MetronInfoModel>()), Times.Once());
        }
    }
}
