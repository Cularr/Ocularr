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
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class TranslationTokenFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _chapter;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Title = "Series Title").Build();
            _chapter = Builder<Work>.CreateNew().With(e => e.Title = "City").With(e => e.VolumeNumber = 7).With(e => e.Number = 59).With(e => e.NumberLabel = null).Build();
            _workFile = new WorkFile { Quality = new QualityModel(Quality.ScanHQ), ReleaseGroup = "OcularrTest" };

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;
            _namingConfig.HierarchicalChapterFormat = "{Series Title} {ComicInfo Translation }C{chapter:00}";

            Mocker.GetMock<INamingConfigService>().Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                  .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                  .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>().Setup(v => v.All()).Returns(new List<CustomFormat>());
        }

        private string Name()
        {
            return Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile);
        }

        [TestCase(TranslationType.Fan, "Series Title Fan TL C59")]
        [TestCase(TranslationType.Machine, "Series Title MTL C59")]
        [TestCase(TranslationType.Unknown, "Series Title C59")]
        public void should_name_translation_type(TranslationType translation, string expected)
        {
            _workFile.MediaInfo = new ComicMediaInfoModel { TranslationType = translation };

            Name().Should().Be(expected);
        }

        [Test]
        public void should_be_empty_without_media_info()
        {
            Name().Should().Be("Series Title C59");
        }

        [TestCase(TranslationType.Fan)]
        [TestCase(TranslationType.Machine)]
        public void should_parse_named_translation_type_back(TranslationType translation)
        {
            _workFile.MediaInfo = new ComicMediaInfoModel { TranslationType = translation };

            NzbDrone.Core.Parser.TranslationParser.ParseTranslationType(Name()).Should().Be(translation);
        }
    }
}
