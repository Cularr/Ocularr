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
    public class TitleTheFixture : CoreTest<FileNameBuilder>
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

        [TestCase("The Series Title", "Series Title, The")]
        [TestCase("A Series to Call Title", "Series to Call Title, A")]
        [TestCase("An Series in Title and Time", "Series in Title and Time, An")]
        [TestCase("The Series Title (2010)", "Series Title, The (2010)")]
        [TestCase("A Series Of Their Title (AU)", "Series Of Their Title, A (AU)")]
        [TestCase("The Series Title (ZH) (2015)", "Series Title, The (ZH) (2015)")]
        [TestCase("The Series Title 2 (Thai)", "Series Title 2, The (Thai)")]
        [TestCase("The Series Title (Latin America)", "Series Title, The (Latin America)")]
        [TestCase("The Series Title (A&E)", "Series Title, The (A&E)")]
        [TestCase("The Series Title: I (Nearly) Chapter Title (2016)", "Series Title - I (Nearly) Chapter Title, The (2016)")]
        public void should_get_expected_title_back(string title, string expected)
        {
            _series.Title = title;
            _namingConfig.HierarchicalChapterFormat = "{Series TitleThe}";

            Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile)
                   .Should().Be(expected);
        }

        [TestCase("A")]
        [TestCase("Anne")]
        [TestCase("Theodore")]
        [TestCase("3%")]
        public void should_not_change_title(string title)
        {
            _series.Title = title;
            _namingConfig.HierarchicalChapterFormat = "{Series TitleThe}";

            Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile)
                   .Should().Be(title);
        }
    }
}
