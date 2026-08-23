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
    public class MultiChapterFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _chapter1;
        private Work _chapter2;
        private Work _chapter3;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .With(s => s.Title = "South Park")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _chapter1 = Builder<Work>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.Number = 6)
                            .With(e => e.AbsoluteNumber = 100)
                            .Build();

            _chapter2 = Builder<Work>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.Number = 7)
                            .With(e => e.AbsoluteNumber = 101)
                            .Build();

            _chapter3 = Builder<Work>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.Number = 8)
                            .With(e => e.AbsoluteNumber = 102)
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

        [Test]
        public void should_replace_Series_space_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("South Park");
        }

        [Test]
        public void should_format_extend_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = 0;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                .Should().Be("South Park - V15C06-07 - City Sushi");
        }

        [Test]
        public void should_format_duplicate_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                .Should().Be("South Park - V15C06 - V15C07 - City Sushi");
        }

        [Test]
        public void should_format_repeat_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Repeat;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                .Should().Be("South Park - V15C06C07 - City Sushi");
        }

        [Test]
        public void should_format_scene_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Scene;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                .Should().Be("South Park - V15C06-C07 - City Sushi");
        }

        [Test]
        public void should_use_dash_as_separator_when_multi_chapter_style_is_extend_for_sequential()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                   .Should().Be("South Park - 100-101 - City Sushi");
        }

        [Test]
        public void should_duplicate_absolute_pattern_when_multi_chapter_style_is_duplicate()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                   .Should().Be("South Park - 100 - 101 - 102 - City Sushi");
        }

        [Test]
        public void should_get_proper_filename_when_multi_chapter_is_duplicated_and_bracket_follows_pattern()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - ({Quality Title}, {MediaInfo Full}, {Release Group}) - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                   .Should().Be("South Park - V15C06 - V15C07 - (Scan MQ, , OcularrTest) - City Sushi");
        }

        [Test]
        public void should_format_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be("South Park - V15C06-08 - City Sushi");
        }

        [Test]
        public void should_format_range_multi_chapter_sequential_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                   .Should().Be("South Park - 100-102 - City Sushi");
        }

        [Test]
        public void should_format_repeat_multi_chapter_sequential_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Repeat;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                   .Should().Be("South Park - 100-101-102 - City Sushi");
        }

        [Test]
        public void should_format_single_chapter_with_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be("South Park - V15C06 - City Sushi");
        }

        [Test]
        public void should_format_single_sequential_chapter_with_range_multi_chapter_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("South Park - 100 - City Sushi");
        }

        [Test]
        public void should_default_to_dash_when_serparator_is_not_set_for_absolute_number()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {volume}x{chapter:00} - [{absolute:000}] - {Chapter Title} - {Quality Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                   .Should().Be("South Park - 15x06 - 15x07 - [100-101] - City Sushi - Scan MQ");
        }

        [Test]
        public void should_format_prefixed_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be("South Park - V15C06-C08 - City Sushi");
        }

        [Test]
        public void should_format_prefixed_range_multi_chapter_sequential_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                   .Should().Be("South Park - 100-102 - City Sushi");
        }

        [Test]
        public void should_format_single_chapter_with_prefixed_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be("South Park - V15C06 - City Sushi");
        }

        [Test]
        public void should_format_single_sequential_chapter_with_prefixed_range_multi_chapter_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("South Park - 100 - City Sushi");
        }

        [Test]
        public void should_format_prefixed_range_multi_chapter_using_chapter_separator()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - {volume:0}x{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be("South Park - 15x06-x08 - City Sushi");
        }

        [Test]
        public void should_format_range_multi_chapter_wrapped_in_brackets()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} (V{volume:00}C{chapter:00}) {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be("South Park (V15C06-08) City Sushi");
        }

        [Test]
        public void should_name_volume_file_by_its_bound_chapters()
        {
            var volume = new Work { Id = 50, Kind = WorkKind.Volume, Number = 3, VolumeNumber = 3 };
            _chapter1.Id = 1;
            _chapter2.Id = 2;

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(new SeriesWorks
                  {
                      Works = new List<Work> { volume, _chapter1, _chapter2 },
                      Bindings = new List<WorkBinding>
                      {
                          new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = _chapter1.Id },
                          new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = _chapter2.Id }
                      }
                  });

            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Extend;

            Subject.BuildFileName(new List<Work> { volume }, _series, _workFile)
                   .Should().Be("South Park - V03C06-07 - City Sushi");
        }

        [Test]
        public void should_name_volume_without_bound_chapters_by_itself()
        {
            var volume = new Work { Id = 50, Kind = WorkKind.Volume, Number = 3, VolumeNumber = 3, Title = "Volume Three" };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(new SeriesWorks { Works = new List<Work> { volume } });

            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { volume }, _series, _workFile)
                   .Should().Be("South Park - V03 - Volume Three");
        }
    }
}
