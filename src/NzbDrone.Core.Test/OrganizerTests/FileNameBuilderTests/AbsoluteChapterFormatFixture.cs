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
    public class AbsoluteChapterFormatFixture : CoreTest<FileNameBuilder>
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
                    .With(s => s.Ordering = Order.Sequential)
                    .With(s => s.Title = "Series Title")
                    .Build();

            _chapter = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "Chapter Title")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.Number = 6)
                            .With(e => e.AbsoluteNumber = 100)
                            .Build();

            _workFile = new WorkFile { Id = 5, Quality = new QualityModel(Quality.ScanMQ), ReleaseGroup = "OcularrTest" };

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

        [Test]
        public void should_use_standard_format_if_absolute_format_requires_absolute_chapter_number_and_it_is_missing()
        {
            _chapter.AbsoluteNumber = null;
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00}";
            _namingConfig.SequentialChapterFormat = "{Series Title} {absolute:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile)
                   .Should().Be("Series Title V15C06");
        }

        [Test]
        public void should_use_absolute_format_if_absolute_format_requires_absolute_chapter_number_and_it_is_available()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00}";
            _namingConfig.SequentialChapterFormat = "{Series Title} {absolute:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile)
                   .Should().Be("Series Title 100 [OcularrTest]");
        }

        [Test]
        public void should_add_fraction_of_partial_chapter_to_absolute_number()
        {
            _chapter.Kind = WorkKind.PartialChapter;
            _chapter.Number = 10.1m;
            _chapter.AbsoluteNumber = 11;
            _namingConfig.SequentialChapterFormat = "{Series Title} {absolute:000}";

            Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile)
                   .Should().Be("Series Title 011.1");
        }

        [Test]
        public void should_use_absolute_format_if_absolute_format_does_not_require_absolute_chapter_number_and_it_is_not_available()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00}";
            _namingConfig.SequentialChapterFormat = "{Series Title} V{volume:00}C{chapter:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile)
                   .Should().Be("Series Title V15C06 [OcularrTest]");
        }

        [Test]
        public void should_use_standard_format_without_absolute_numbering_if_absolute_format_requires_absolute_chapter_number_and_it_is_missing()
        {
            _chapter.AbsoluteNumber = null;
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} - {absolute:00}";
            _namingConfig.SequentialChapterFormat = "{Series Title} {absolute:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile)
                .Should().Be("Series Title V15C06");
        }
    }
}
