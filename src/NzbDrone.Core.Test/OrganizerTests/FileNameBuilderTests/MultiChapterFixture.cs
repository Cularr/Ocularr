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

            _chapter3 = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "Chapter Title")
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
                   .Should().Be("Series Title");
        }

        [Test]
        public void should_format_extend_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = 0;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                .Should().Be("Series Title - V15C06-07 - Chapter Title");
        }

        [Test]
        public void should_format_duplicate_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                .Should().Be("Series Title - V15C06 - V15C07 - Chapter Title");
        }

        [Test]
        public void should_format_repeat_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Repeat;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                .Should().Be("Series Title - V15C06C07 - Chapter Title");
        }

        [Test]
        public void should_format_scene_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Scene;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                .Should().Be("Series Title - V15C06-C07 - Chapter Title");
        }

        [Test]
        public void should_use_dash_as_separator_when_multi_chapter_style_is_extend_for_sequential()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                   .Should().Be("Series Title - 100-101 - Chapter Title");
        }

        [Test]
        public void should_duplicate_absolute_pattern_when_multi_chapter_style_is_duplicate()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                   .Should().Be("Series Title - 100 - 101 - 102 - Chapter Title");
        }

        [Test]
        public void should_get_proper_filename_when_multi_chapter_is_duplicated_and_bracket_follows_pattern()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - ({Quality Title}, {MediaInfo Full}, {Release Group}) - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                   .Should().Be("Series Title - V15C06 - V15C07 - (Scan MQ, , OcularrTest) - Chapter Title");
        }

        [Test]
        public void should_format_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be("Series Title - V15C06-08 - Chapter Title");
        }

        [Test]
        public void should_format_range_multi_chapter_sequential_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                   .Should().Be("Series Title - 100-102 - Chapter Title");
        }

        [Test]
        public void should_format_repeat_multi_chapter_sequential_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Repeat;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                   .Should().Be("Series Title - 100-101-102 - Chapter Title");
        }

        [Test]
        public void should_format_single_chapter_with_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be("Series Title - V15C06 - Chapter Title");
        }

        [Test]
        public void should_format_single_sequential_chapter_with_range_multi_chapter_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - 100 - Chapter Title");
        }

        [Test]
        public void should_default_to_dash_when_serparator_is_not_set_for_absolute_number()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {volume}x{chapter:00} - [{absolute:000}] - {Chapter Title} - {Quality Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2 }, _series, _workFile)
                   .Should().Be("Series Title - 15x06 - 15x07 - [100-101] - Chapter Title - Scan MQ");
        }

        [Test]
        public void should_format_prefixed_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be("Series Title - V15C06-C08 - Chapter Title");
        }

        [Test]
        public void should_format_prefixed_range_multi_chapter_sequential_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                   .Should().Be("Series Title - 100-102 - Chapter Title");
        }

        [Test]
        public void should_format_single_chapter_with_prefixed_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be("Series Title - V15C06 - Chapter Title");
        }

        [Test]
        public void should_format_single_sequential_chapter_with_prefixed_range_multi_chapter_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - 100 - Chapter Title");
        }

        [Test]
        public void should_name_chapter_range_without_titles_by_default()
        {
            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be("Series Title - Vol15 Ch06-Ch08 Scan MQ");
        }

        [Test]
        public void should_name_sequential_chapter_range_without_titles_by_default()
        {
            _series.Ordering = Order.Sequential;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be("Series Title - Vol15Ch06-Ch08 Scan MQ");
        }

        [Test]
        public void should_keep_chapters_with_same_release_date_apart_by_default()
        {
            _series.Ordering = Order.Chronological;
            _chapter1.ReleaseDate = "2024-03-01";
            _chapter2.ReleaseDate = "2024-03-01";

            var first = Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile);
            var second = Subject.BuildFileName(new List<Work> { _chapter2 }, _series, _workFile);

            first.Should().Be("Series Title - 2024-03-01 - Vol15 Ch06 Scan MQ");
            second.Should().NotBe(first);
        }

        [Test]
        public void should_use_number_label_for_unnumbered_chapters_by_default()
        {
            _chapter1.Number = null;
            _chapter1.NumberLabel = "Extra";
            _chapter2.Number = null;
            _chapter2.NumberLabel = "Prologue";

            var first = Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile);
            var second = Subject.BuildFileName(new List<Work> { _chapter2 }, _series, _workFile);

            first.Should().Be("Series Title - Vol15 ChExtra Scan MQ");
            second.Should().Be("Series Title - Vol15 ChPrologue Scan MQ");
        }

        [Test]
        public void should_name_volume_range_for_file_spanning_volumes_by_default()
        {
            _chapter3.VolumeNumber = 16;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be("Series Title - Vol15-Vol16 Ch06-Ch08 Scan MQ");
        }

        [TestCase(MultiChapterStyle.Extend, "{Series Title} - {volume:00}x{chapter:00}", "Series Title - 15-16x06-07-08")]
        [TestCase(MultiChapterStyle.Range, "{Series Title} - Volume {volume} Chapter {chapter:00}", "Series Title - Volume 15-Volume 16 Chapter 06-08")]
        [TestCase(MultiChapterStyle.Duplicate, "{Series Title} - Vol{volume:00} Ch{chapter:00}", "Series Title - Vol15 Ch06 - Vol15 Ch07 - Vol16 Ch08")]
        public void should_name_volume_range_for_file_spanning_volumes(MultiChapterStyle style, string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;
            _namingConfig.MultiChapterStyle = style;
            _chapter3.VolumeNumber = 16;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be(expected);
        }

        [Test]
        public void should_use_number_label_for_standalone_chapter_token()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - Vol{volume:00} - Ch{chapter:00} {Quality Full}";
            _chapter1.Number = null;
            _chapter1.NumberLabel = "Extra";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be("Series Title - Vol15 - ChExtra Scan MQ");
        }

        [Test]
        public void should_keep_chapter_part_on_number_label()
        {
            _chapter1.Number = null;
            _chapter1.NumberLabel = "Extra";
            _workFile.IsChapterPart = true;
            _workFile.ChapterPart = 2;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be("Series Title - Vol15 ChExtra.2 Scan MQ");
        }

        [TestCase(MultiChapterStyle.PrefixedRange, "Series Title - Vol15 Ch06-Ch08 - Chapter Title")]
        [TestCase(MultiChapterStyle.Scene, "Series Title - Vol15 Ch06-Ch07-Ch08 - Chapter Title")]
        public void should_not_repeat_space_before_chapter_prefix_in_range(MultiChapterStyle style, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - Vol{volume:00} Ch{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = style;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be(expected);
        }

        [Test]
        public void should_format_prefixed_range_multi_chapter_using_chapter_separator()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - {volume:0}x{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be("Series Title - 15x06-x08 - Chapter Title");
        }

        [Test]
        public void should_format_range_multi_chapter_wrapped_in_brackets()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} (V{volume:00}C{chapter:00}) {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;

            Subject.BuildFileName(new List<Work> { _chapter1, _chapter2, _chapter3 }, _series, _workFile)
                .Should().Be("Series Title (V15C06-08) Chapter Title");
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
                   .Should().Be("Series Title - V03C06-07 - Chapter Title");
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
                   .Should().Be("Series Title - V03 - Volume Three");
        }

        [Test]
        public void should_name_renumbered_issue_by_label()
        {
            _chapter1.Number = 24;
            _chapter1.NumberLabel = "23";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be("Series Title - Vol15 Ch23 Scan MQ");
        }

        [Test]
        public void should_name_non_numeric_label_raw_even_with_position()
        {
            _chapter1.Number = 23;
            _chapter1.NumberLabel = "1.MU";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be("Series Title - Vol15 Ch1.MU Scan MQ");
        }

        [Test]
        public void should_name_negative_fractional_label()
        {
            _chapter1.Number = null;
            _chapter1.NumberLabel = "-1.5";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be("Series Title - Vol15 Ch-01.5 Scan MQ");
        }
    }
}
