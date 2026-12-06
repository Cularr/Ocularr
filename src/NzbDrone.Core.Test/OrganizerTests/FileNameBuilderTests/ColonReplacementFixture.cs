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
    public class ColonReplacementFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _chapter1;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .With(s => s.Title = "Series: Title")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _chapter1 = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "What Happens in Vegas")
                            .With(e => e.VolumeNumber = 1)
                            .With(e => e.Number = 6)
                            .With(e => e.AbsoluteNumber = 100)
                            .Build();

            _workFile = new WorkFile { Quality = new QualityModel(Quality.ScanMQ), ReleaseGroup = "OcularrTest" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [Test]
        public void should_replace_colon_followed_by_space_with_space_dash_space_by_default()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series - Title");
        }

        [TestCase("Series: Title", ColonReplacementFormat.Smart, "Series - Title")]
        [TestCase("Series: Title", ColonReplacementFormat.Dash, "Series- Title")]
        [TestCase("Series: Title", ColonReplacementFormat.Delete, "Series Title")]
        [TestCase("Series: Title", ColonReplacementFormat.SpaceDash, "Series - Title")]
        [TestCase("Series: Title", ColonReplacementFormat.SpaceDashSpace, "Series - Title")]
        public void should_replace_colon_followed_by_space_with_expected_result(string seriesName, ColonReplacementFormat replacementFormat, string expected)
        {
            _series.Title = seriesName;
            _namingConfig.HierarchicalChapterFormat = "{Series Title}";
            _namingConfig.ColonReplacementFormat = replacementFormat;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be(expected);
        }

        [TestCase("Series:Title", ColonReplacementFormat.Smart, "Series-Title")]
        [TestCase("Series:Title", ColonReplacementFormat.Dash, "Series-Title")]
        [TestCase("Series:Title", ColonReplacementFormat.Delete, "SeriesTitle")]
        [TestCase("Series:Title", ColonReplacementFormat.SpaceDash, "Series -Title")]
        [TestCase("Series:Title", ColonReplacementFormat.SpaceDashSpace, "Series - Title")]
        public void should_replace_colon_with_expected_result(string seriesName, ColonReplacementFormat replacementFormat, string expected)
        {
            _series.Title = seriesName;
            _namingConfig.HierarchicalChapterFormat = "{Series Title}";
            _namingConfig.ColonReplacementFormat = replacementFormat;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be(expected);
        }

        [TestCase("Series: Title", ColonReplacementFormat.Custom, "\ua789", "Series\ua789 Title")]
        [TestCase("Series: Title", ColonReplacementFormat.Custom, "∶", "Series∶ Title")]
        public void should_replace_colon_with_custom_format(string seriesName, ColonReplacementFormat replacementFormat, string customFormat, string expected)
        {
            _series.Title = seriesName;
            _namingConfig.HierarchicalChapterFormat = "{Series Title}";
            _namingConfig.ColonReplacementFormat = replacementFormat;
            _namingConfig.CustomColonReplacementFormat = customFormat;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be(expected);
        }
    }
}
