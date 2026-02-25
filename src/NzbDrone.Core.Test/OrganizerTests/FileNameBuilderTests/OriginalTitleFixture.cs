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
    public class OriginalTitleFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Chapter _chapter;
        private ChapterFile _chapterFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .With(s => s.Title = "My Series")
                    .Build();

            _chapter = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.ChapterNumber = 6)
                            .With(e => e.AbsoluteChapterNumber = 100)
                            .Build();

            _chapterFile = new ChapterFile { Id = 5, Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "SonarrTest" };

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
        public void should_include_original_title_if_not_current_file_name()
        {
            _chapterFile.SceneName = "my.series.s15e06";
            _chapterFile.RelativePath = "My Series - S15E06 - City Sushi";
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} - {Chapter Title} {[Original Title]}";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("My Series - S15E06 - City Sushi [my.series.s15e06]");
        }

        [Test]
        public void should_include_current_filename_if_not_renaming_files()
        {
            _chapterFile.SceneName = "my.series.s15e06";
            _namingConfig.RenameChapters = false;

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("my.series.s15e06");
        }

        [Test]
        public void should_include_current_filename_if_not_including_volume_and_chapter_tokens_for_standard_series()
        {
            _chapterFile.RelativePath = "My Series - S15E06 - City Sushi";
            _namingConfig.HierarchicalChapterFormat = "{Original Title} {Quality Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("My Series - S15E06 - City Sushi HDTV-720p");
        }

        [Test]
        public void should_include_current_filename_if_not_including_release_date_token_for_daily_series()
        {
            _series.Ordering = Order.Chronological;
            _chapter.ReleaseDate = "2022-04-28";
            _chapterFile.RelativePath = "My Series - 2022-04-28 - City Sushi";
            _namingConfig.ChronologicalChapterFormat = "{Original Title} {Quality Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("My Series - 2022-04-28 - City Sushi HDTV-720p");
        }

        [Test]
        public void should_include_current_filename_if_not_including_absolute_chapter_number_token_for_sequential_series()
        {
            _series.Ordering = Order.Sequential;
            _chapter.AbsoluteChapterNumber = 123;
            _chapterFile.RelativePath = "My Series - 123 - City Sushi";
            _namingConfig.SequentialChapterFormat = "{Original Title} {Quality Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("My Series - 123 - City Sushi HDTV-720p");
        }

        [Test]
        public void should_not_include_current_filename_if_including_volume_and_chapter_tokens_for_standard_series()
        {
            _chapterFile.RelativePath = "My Series - S15E06 - City Sushi";
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} {[Original Title]}";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("My Series - S15E06");
        }

        [Test]
        public void should_not_include_current_filename_if_including_release_date_token_for_daily_series()
        {
            _series.Ordering = Order.Chronological;
            _chapter.ReleaseDate = "2022-04-28";
            _chapterFile.RelativePath = "My Series - 2022-04-28 - City Sushi";
            _namingConfig.ChronologicalChapterFormat = "{Series Title} - {Air-Date} {[Original Title]}";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("My Series - 2022-04-28");
        }

        [Test]
        public void should_not_include_current_filename_if_including_absolute_chapter_number_token_for_sequential_series()
        {
            _series.Ordering = Order.Sequential;
            _chapter.AbsoluteChapterNumber = 123;
            _chapterFile.RelativePath = "My Series - 123 - City Sushi";
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:00} {[Original Title]}";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("My Series - 123");
        }

        [Test]
        public void should_include_current_filename_for_new_file_if_including_volume_and_chapter_tokens_for_standard_series()
        {
            _chapterFile.Id = 0;
            _chapterFile.RelativePath = "My Series - S15E06 - City Sushi";
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} {[Original Title]}";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("My Series - S15E06 [My Series - S15E06 - City Sushi]");
        }

        [Test]
        public void should_include_current_filename_for_new_file_if_including_release_date_token_for_daily_series()
        {
            _series.Ordering = Order.Chronological;
            _chapter.ReleaseDate = "2022-04-28";
            _chapterFile.Id = 0;
            _chapterFile.RelativePath = "My Series - 2022-04-28 - City Sushi";
            _namingConfig.ChronologicalChapterFormat = "{Series Title} - {Air-Date} {[Original Title]}";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("My Series - 2022-04-28 [My Series - 2022-04-28 - City Sushi]");
        }

        [Test]
        public void should_include_current_filename_for_new_file_if_including_absolute_chapter_number_token_for_sequential_series()
        {
            _series.Ordering = Order.Sequential;
            _chapter.AbsoluteChapterNumber = 123;
            _chapterFile.Id = 0;
            _chapterFile.RelativePath = "My Series - 123 - City Sushi";
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:00} {[Original Title]}";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("My Series - 123 [My Series - 123 - City Sushi]");
        }
    }
}
