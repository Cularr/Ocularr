using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class CleanTitleTheYearFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _chapter;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .Build();

            _chapter = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "Chapter Title")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.Number = 6)
                            .With(e => e.AbsoluteNumber = 100)
                            .Build();

            _workFile = new WorkFile { Quality = new QualityModel(Quality.ScanMQ), ReleaseGroup = "OcularrTest" };

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [TestCase("The Series Title", 2018, "Series Title, The 2018")]
        [TestCase("The Series Title (A&E)", 1999, "Series Title, The AandE 1999")]
        [TestCase("The Series Title: I (Nearly) Chapter Title (2016)", 2016, "Series Title I Nearly Chapter Title, The 2016")]
        [TestCase("The Series Title: I (Nearly) Chapter Title (2016)", 0, "Series Title I Nearly Chapter Title, The 2016")]
        [TestCase("The Series Title: I (Nearly) Chapter Title", 0, "Series Title I Nearly Chapter Title, The")]
        [TestCase("A", 2017, "A 2017")]
        public void should_get_expected_title_back(string title, int year, string expected)
        {
            _series.Title = title;
            _series.Year = year;
            _namingConfig.HierarchicalChapterFormat = "{Series CleanTitleTheYear}";

            Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile)
                   .Should().Be(expected);
        }

        [Test]
        public void should_not_include_0_for_year()
        {
            _series.Title = "The Series Title";
            _series.Year = 0;
            _namingConfig.HierarchicalChapterFormat = "{Series TitleTheYear}";

            Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile)
                   .Should().Be("Series Title, The");
        }
    }
}
