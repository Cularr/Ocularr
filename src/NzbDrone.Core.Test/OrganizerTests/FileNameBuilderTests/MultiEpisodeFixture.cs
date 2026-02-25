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

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]

    public class MultiChapterFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Chapter _chapter1;
        private Chapter _chapter2;
        private Chapter _chapter3;
        private ChapterFile _chapterFile;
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

            _chapter1 = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.ChapterNumber = 6)
                            .With(e => e.AbsoluteChapterNumber = 100)
                            .Build();

            _chapter2 = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.ChapterNumber = 7)
                            .With(e => e.AbsoluteChapterNumber = 101)
                            .Build();

            _chapter3 = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.ChapterNumber = 8)
                            .With(e => e.AbsoluteChapterNumber = 102)
                            .Build();

            _chapterFile = new ChapterFile { Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "SonarrTest" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        private void GivenProper()
        {
            _chapterFile.Quality.Revision.Version = 2;
        }

        [Test]
        public void should_replace_Series_space_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("South Park");
        }

        [Test]
        public void should_format_extend_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = 0;

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2 }, _series, _chapterFile)
                .Should().Be("South Park - S15E06-07 - City Sushi");
        }

        [Test]
        public void should_format_duplicate_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2 }, _series, _chapterFile)
                .Should().Be("South Park - S15E06 - S15E07 - City Sushi");
        }

        [Test]
        public void should_format_repeat_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Repeat;

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2 }, _series, _chapterFile)
                .Should().Be("South Park - S15E06E07 - City Sushi");
        }

        [Test]
        public void should_format_scene_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Scene;

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2 }, _series, _chapterFile)
                .Should().Be("South Park - S15E06-E07 - City Sushi");
        }

        [Test]
        public void should_use_dash_as_separator_when_multi_chapter_style_is_extend_for_sequential()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2 }, _series, _chapterFile)
                   .Should().Be("South Park - 100-101 - City Sushi");
        }

        [Test]
        public void should_duplicate_absolute_pattern_when_multi_chapter_style_is_duplicate()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2, _chapter3 }, _series, _chapterFile)
                   .Should().Be("South Park - 100 - 101 - 102 - City Sushi");
        }

        [Test]
        public void should_get_proper_filename_when_multi_chapter_is_duplicated_and_bracket_follows_pattern()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} - ({Quality Title}, {MediaInfo Full}, {Release Group}) - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2 }, _series, _chapterFile)
                   .Should().Be("South Park - S15E06 - S15E07 - (HDTV-720p, , SonarrTest) - City Sushi");
        }

        [Test]
        public void should_format_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2, _chapter3 }, _series, _chapterFile)
                .Should().Be("South Park - S15E06-08 - City Sushi");
        }

        [Test]
        public void should_format_range_multi_chapter_sequential_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2, _chapter3 }, _series, _chapterFile)
                   .Should().Be("South Park - 100-102 - City Sushi");
        }

        [Test]
        public void should_format_repeat_multi_chapter_sequential_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Repeat;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2, _chapter3 }, _series, _chapterFile)
                   .Should().Be("South Park - 100-101-102 - City Sushi");
        }

        [Test]
        public void should_format_single_chapter_with_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                .Should().Be("South Park - S15E06 - City Sushi");
        }

        [Test]
        public void should_format_single_sequential_chapter_with_range_multi_chapter_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("South Park - 100 - City Sushi");
        }

        [Test]
        public void should_default_to_dash_when_serparator_is_not_set_for_absolute_number()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {volume}x{chapter:00} - [{absolute:000}] - {Chapter Title} - {Quality Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2 }, _series, _chapterFile)
                   .Should().Be("South Park - 15x06 - 15x07 - [100-101] - City Sushi - HDTV-720p");
        }

        [Test]
        public void should_format_prefixed_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2, _chapter3 }, _series, _chapterFile)
                .Should().Be("South Park - S15E06-E08 - City Sushi");
        }

        [Test]
        public void should_format_prefixed_range_multi_chapter_sequential_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2, _chapter3 }, _series, _chapterFile)
                   .Should().Be("South Park - 100-102 - City Sushi");
        }

        [Test]
        public void should_format_single_chapter_with_prefixed_range_multi_chapter_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                .Should().Be("South Park - S15E06 - City Sushi");
        }

        [Test]
        public void should_format_single_sequential_chapter_with_prefixed_range_multi_chapter_properly()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("South Park - 100 - City Sushi");
        }

        [Test]
        public void should_format_prefixed_range_multi_chapter_using_chapter_separator()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - {volume:0}x{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.PrefixedRange;

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2, _chapter3 }, _series, _chapterFile)
                .Should().Be("South Park - 15x06-x08 - City Sushi");
        }

        [Test]
        public void should_format_range_multi_chapter_wrapped_in_brackets()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} (S{volume:00}E{chapter:00}) {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Range;

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2, _chapter3 }, _series, _chapterFile)
                .Should().Be("South Park (S15E06-08) City Sushi");
        }
    }
}
