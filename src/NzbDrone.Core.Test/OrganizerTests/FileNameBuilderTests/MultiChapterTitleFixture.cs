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
    public class MultiChapterTitleFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _chapter1;
        private Work _chapter2;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;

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

            _chapter2 = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "Chapter Title")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.Number = 7)
                            .With(e => e.AbsoluteNumber = 101)
                            .Build();

            _workFile = new WorkFile { Quality = new QualityModel(Quality.ScanMQ), ReleaseGroup = "OcularrTest" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        private void GivenProper()
        {
            _workFile.Quality.Revision.Version = 2;
        }

        [TestCase("Chapter Title (1)", "Chapter Title (2)")]
        [TestCase("Chapter Title Part 1", "Chapter Title Part 2")]
        [TestCase("Chapter Title", "Chapter Title: Part 2")]
        public void should_replace_Series_space_Title(string firstTitle, string secondTitle)
        {
            _chapter1.Title = firstTitle;
            _chapter2.Title = secondTitle;

            _namingConfig.HierarchicalChapterFormat = "{Chapter Title} {Quality Full}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                   .Should().Be("Chapter Title Scan MQ");
        }
    }
}
