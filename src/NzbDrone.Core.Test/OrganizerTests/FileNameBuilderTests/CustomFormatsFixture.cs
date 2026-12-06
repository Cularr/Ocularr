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

    public class CustomFormatsFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _chapter1;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;

        private List<CustomFormat> _customFormats;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .With(s => s.Title = "Series Title")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _chapter1 = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "Chapter Title")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.Number = 6)
                            .With(e => e.AbsoluteNumber = 100)
                            .Build();

            _workFile = new WorkFile { Quality = new QualityModel(Quality.ScanMQ), ReleaseGroup = "OcularrTest" };

            _customFormats = new List<CustomFormat>()
            {
                new CustomFormat()
                {
                    Name = "INTERNAL",
                    IncludeCustomFormatWhenRenaming = true
                },
                new CustomFormat()
                {
                    Name = "AMZN",
                    IncludeCustomFormatWhenRenaming = true
                },
                new CustomFormat()
                {
                    Name = "NAME WITH SPACES",
                    IncludeCustomFormatWhenRenaming = true
                },
                new CustomFormat()
                {
                    Name = "NotIncludedFormat",
                    IncludeCustomFormatWhenRenaming = false
                }
            };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));
        }

        [TestCase("{Custom Formats}", "INTERNAL AMZN NAME WITH SPACES")]
        public void should_replace_custom_formats(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile, customFormats: _customFormats)
                   .Should().Be(expected);
        }

        [TestCase("{Custom Formats}", "")]
        public void should_replace_custom_formats_with_no_custom_formats(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile, customFormats: new List<CustomFormat>())
                   .Should().Be(expected);
        }

        [TestCase("{Custom Formats:-INTERNAL}", "AMZN NAME WITH SPACES")]
        [TestCase("{Custom Formats:-NAME WITH SPACES}", "INTERNAL AMZN")]
        [TestCase("{Custom Formats:-INTERNAL,NAME WITH SPACES}", "AMZN")]
        [TestCase("{Custom Formats:INTERNAL}", "INTERNAL")]
        [TestCase("{Custom Formats:NAME WITH SPACES}", "NAME WITH SPACES")]
        [TestCase("{Custom Formats:INTERNAL,NAME WITH SPACES}", "INTERNAL NAME WITH SPACES")]
        public void should_replace_custom_formats_with_filtered_names(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile, customFormats: _customFormats)
                   .Should().Be(expected);
        }

        [TestCase("{Custom Formats:-}", "{Custom Formats:-}")]
        [TestCase("{Custom Formats:}", "{Custom Formats:}")]
        public void should_not_replace_custom_formats_due_to_invalid_token(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile, customFormats: _customFormats)
                   .Should().Be(expected);
        }

        [TestCase("{Custom Format}", "")]
        [TestCase("{Custom Format:INTERNAL}", "INTERNAL")]
        [TestCase("{Custom Format:AMZN}", "AMZN")]
        [TestCase("{Custom Format:NAME WITH SPACES}", "NAME WITH SPACES")]
        [TestCase("{Custom Format:DOESNOTEXIST}", "")]
        [TestCase("{Custom Format:INTERNAL} - {Custom Format:AMZN}", "INTERNAL - AMZN")]
        [TestCase("{Custom Format:AMZN} - {Custom Format:INTERNAL}", "AMZN - INTERNAL")]
        public void should_replace_custom_format(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile, customFormats: _customFormats)
                   .Should().Be(expected);
        }

        [TestCase("{Custom Format}", "")]
        [TestCase("{Custom Format:INTERNAL}", "")]
        [TestCase("{Custom Format:AMZN}", "")]
        public void should_replace_custom_format_with_no_custom_formats(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile, customFormats: new List<CustomFormat>())
                   .Should().Be(expected);
        }
    }
}
