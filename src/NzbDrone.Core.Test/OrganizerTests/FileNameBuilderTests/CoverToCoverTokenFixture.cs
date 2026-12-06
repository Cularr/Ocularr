using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class CoverToCoverTokenFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _chapter;
        private WorkFile _workFile;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Title = "Series Title").Build();
            _chapter = Builder<Work>.CreateNew().With(e => e.Title = "City").With(e => e.VolumeNumber = 7).With(e => e.Number = 59).With(e => e.NumberLabel = null).Build();
            _workFile = new WorkFile { Quality = new QualityModel(Quality.WebRipHQ), ReleaseGroup = "OcularrTest" };

            var namingConfig = NamingConfig.Default;
            namingConfig.RenameChapters = true;
            namingConfig.HierarchicalChapterFormat = "{Series Title} {ComicInfo C2C }C{chapter:00}";

            Mocker.GetMock<INamingConfigService>().Setup(c => c.GetConfig()).Returns(namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                  .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                  .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>().Setup(v => v.All()).Returns(new List<CustomFormat>());
        }

        private string Name()
        {
            return Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile);
        }

        [TestCase(true, "Series Title c2c C59")]
        [TestCase(false, "Series Title C59")]
        public void should_name_cover_to_cover(bool c2c, string expected)
        {
            _workFile.MediaInfo = new ComicMediaInfoModel { IsCoverToCover = c2c };

            Name().Should().Be(expected);
        }

        [Test]
        public void should_be_empty_without_media_info()
        {
            Name().Should().Be("Series Title C59");
        }

        [Test]
        public void should_parse_named_cover_to_cover_back()
        {
            _workFile.MediaInfo = new ComicMediaInfoModel { IsCoverToCover = true };

            CoverToCoverParser.IsCoverToCover(Name()).Should().BeTrue();
        }
    }
}
