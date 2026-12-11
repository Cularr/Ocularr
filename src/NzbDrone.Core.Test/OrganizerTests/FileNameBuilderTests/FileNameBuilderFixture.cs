using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]

    public class FileNameBuilderFixture : CoreTest<FileNameBuilder>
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
                    .With(s => s.Title = "Series Title")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _chapter1 = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "Chapter Title")
                            .With(e => e.VolumeNumber = 1)
                            .With(e => e.Number = 1)
                            .With(e => e.AbsoluteNumber = 1)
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

        private void GivenReal()
        {
            _workFile.Quality.Revision.Real = 1;
        }

        [Test]
        public void should_add_chapter_part_to_chapter_number()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} v{volume:00}c{chapter:000}";
            _workFile.IsChapterPart = true;
            _workFile.ChapterPart = 2;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title v01c001.2");
        }

        [TestCase("{Series Title} - Vol{volume:00} Ch{chapter:000}", "Series Title - Ch001")]
        [TestCase("{Series Title} - Vol{volume:00}Ch{chapter:000}", "Series Title - Ch001")]
        [TestCase("{Series Title} v{volume:00}c{chapter:000}", "Series Title c001")]
        [TestCase("{Series Title} - {volume:00}x{chapter:000}", "Series Title - 001")]
        public void should_drop_volume_for_chapter_without_volume(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;
            _chapter1.VolumeNumber = null;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(expected);
        }

        [Test]
        public void should_name_volume_zero_as_special()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - Vol{volume:00} Ch{chapter:000}";
            _chapter1.VolumeNumber = 0;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - SP001");
        }

        [Test]
        public void should_replace_Series_space_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title");
        }

        [Test]
        public void should_replace_Series_underscore_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series_Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series_Title");
        }

        [Test]
        public void should_replace_Series_dot_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title");
        }

        [Test]
        public void should_replace_Series_dash_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series-Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series-Title");
        }

        [Test]
        public void should_replace_SERIES_TITLE_with_all_caps()
        {
            _namingConfig.HierarchicalChapterFormat = "{SERIES TITLE}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("SERIES TITLE");
        }

        [Test]
        public void should_replace_SERIES_TITLE_with_random_casing_should_keep_original_casing()
        {
            _namingConfig.HierarchicalChapterFormat = "{sErIES-tItLE}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(_series.Title.Replace(' ', '-'));
        }

        [Test]
        public void should_replace_series_title_with_all_lower_case()
        {
            _namingConfig.HierarchicalChapterFormat = "{series title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("series title");
        }

        [Test]
        public void should_cleanup_Series_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.CleanTitle}";
            _series.Title = "Series Title (1997)";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.1997");
        }

        [Test]
        public void should_replace_chapter_title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Chapter Title");
        }

        [Test]
        public void should_build_name_for_works_without_title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - {Chapter Title}";
            _chapter1.Title = null;
            var untitled = new Work { Kind = WorkKind.Chapter, Number = 2 };

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().StartWith("Series Title");

            Subject.BuildFileName(new List<Work> { _chapter1, untitled }, _series, _workFile)
                   .Should().StartWith("Series Title");
        }

        [Test]
        public void should_replace_chapter_title_if_pattern_has_random_casing()
        {
            _namingConfig.HierarchicalChapterFormat = "{ChApTeR-TitLe}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Chapter-Title");
        }

        [Test]
        public void should_replace_volume_number_with_single_digit()
        {
            _chapter1.VolumeNumber = 1;
            _namingConfig.HierarchicalChapterFormat = "{volume}x{chapter}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("1x1");
        }

        [Test]
        public void should_replace_volume00_number_with_two_digits()
        {
            _chapter1.VolumeNumber = 1;
            _namingConfig.HierarchicalChapterFormat = "{volume:00}x{chapter}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("01x1");
        }

        [Test]
        public void should_replace_chapter_number_with_single_digit()
        {
            _chapter1.VolumeNumber = 1;
            _namingConfig.HierarchicalChapterFormat = "{volume}x{chapter}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("1x1");
        }

        [Test]
        public void should_replace_chapter00_number_with_two_digits()
        {
            _chapter1.VolumeNumber = 1;
            _namingConfig.HierarchicalChapterFormat = "{volume}x{chapter:00}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("1x01");
        }

        [Test]
        public void should_replace_quality_title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Quality Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Scan MQ");
        }

        [Test]
        public void should_replace_quality_proper_with_proper()
        {
            _namingConfig.HierarchicalChapterFormat = "{Quality Proper}";
            GivenProper();

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Proper");
        }

        [Test]
        public void should_replace_quality_real_with_real()
        {
            _namingConfig.HierarchicalChapterFormat = "{Quality Real}";
            GivenReal();

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("REAL");
        }

        [Test]
        public void should_replace_all_contents_in_pattern()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title} [{Quality Title}]";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - V01C01 - Chapter Title [Scan MQ]");
        }

        [TestCase("Some Escaped {{ String", "Some Escaped { String")]
        [TestCase("Some Escaped }} String", "Some Escaped } String")]
        [TestCase("Some Escaped {{Series Title}} String", "Some Escaped {Series Title} String")]
        [TestCase("Some Escaped {{{Series Title}}} String", "Some Escaped {Series Title} String")]
        public void should_escape_token_in_format(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(expected);
        }

        [Test]
        public void should_escape_token_in_title()
        {
            _namingConfig.HierarchicalChapterFormat = "Some Unescaped {Series Title} String";
            _series.Title = "My {Quality Full} Title";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Some Unescaped My {Quality Full} Title String");
        }

        [Test]
        public void use_file_name_when_sceneName_is_null()
        {
            _namingConfig.RenameChapters = false;
            _workFile.RelativePath = "Series Title - V01C01 - Test";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_workFile.RelativePath));
        }

        [Test]
        public void use_path_when_sceneName_and_relative_path_are_null()
        {
            _namingConfig.RenameChapters = false;
            _workFile.RelativePath = null;
            _workFile.Path = @"C:\Test\Unsorted\Series Title - V01C01 - Test".AsOsAgnostic();

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_workFile.Path));
        }

        [Test]
        public void use_file_name_when_sceneName_is_not_null()
        {
            _namingConfig.RenameChapters = false;
            _workFile.SceneName = "Series.Title.V01C01.xvid-LOL";
            _workFile.RelativePath = "Series Title - V01C01 - Test";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.V01C01.xvid-LOL");
        }

        [Test]
        public void should_replace_illegal_characters_when_renaming_is_disabled()
        {
            _namingConfig.RenameChapters = false;
            _namingConfig.ReplaceIllegalCharacters = true;
            _namingConfig.ColonReplacementFormat = ColonReplacementFormat.Smart;

            _workFile.SceneName = "Series.Title.V01C01.xvid:LOL";
            _workFile.RelativePath = "Series Title - V01C01 - Test";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be("Series.Title.V01C01.xvid-LOL");
        }

        [Test]
        public void should_use_releaseDate_if_series_isChronological()
        {
            _namingConfig.ChronologicalChapterFormat = "{Series Title} - {Release-Date} - {Chapter Title}";

            _series.Title = "The Series Title with Crystal Pretzel";
            _series.Ordering = Order.Chronological;

            _chapter1.ReleaseDate = "2012-12-13";
            _chapter1.Title = "Chapter Title";
            _chapter1.VolumeNumber = 1;
            _chapter1.Number = 1;

            _workFile.VolumeNumber = 1;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("The Series Title with Crystal Pretzel - 2012-12-13 - Chapter Title");
        }

        [Test]
        public void should_use_standard_if_series_is_chronological_special()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";

            _series.Title = "The Series Title with Crystal Pretzel";
            _series.Ordering = Order.Chronological;

            _chapter1.ReleaseDate = "2012-12-13";
            _chapter1.Title = "Chapter Title";
            _chapter1.VolumeNumber = 0;
            _chapter1.Number = 1;

            _workFile.VolumeNumber = 0;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("The Series Title with Crystal Pretzel - SP01 - Chapter Title");
        }

        [Test]
        public void should_set_releasedate_to_unknown_if_not_available()
        {
            _namingConfig.ChronologicalChapterFormat = "{Series Title} - {Release-Date} - {Chapter Title}";

            _series.Title = "The Series Title with Crystal Pretzel";
            _series.Ordering = Order.Chronological;

            _chapter1.ReleaseDate = null;
            _chapter1.Title = "Chapter Title";
            _chapter1.VolumeNumber = 1;
            _chapter1.Number = 1;

            _workFile.VolumeNumber = 1;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("The Series Title with Crystal Pretzel - Unknown - Chapter Title");
        }

        [Test]
        public void should_not_clean_chapter_title_if_there_is_only_one()
        {
            var title = "Chapter Title (1)";
            _chapter1.Title = title;

            _namingConfig.HierarchicalChapterFormat = "{Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(title);
        }

        [Test]
        public void should_should_replace_release_group()
        {
            _namingConfig.HierarchicalChapterFormat = "{Release Group}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(_workFile.ReleaseGroup);
        }

        [Test]
        public void should_be_able_to_use_original_title()
        {
            _series.Title = "Series Title";
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - {Original Title}";

            _workFile.SceneName = "Series.Title.V01C01.xvid-LOL";
            _workFile.RelativePath = "Series Title - V01C01 - Test";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - Series.Title.V01C01.xvid-LOL");
        }

        [Test]
        public void should_trim_periods_from_end_of_chapter_title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Scene;

            var chapter = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "Part 1.")
                            .With(e => e.VolumeNumber = 1)
                            .With(e => e.Number = 1)
                            .Build();

            Subject.BuildFileName(new List<Work> { chapter }, new Series { Title = "Series Title" }, _workFile)
                   .Should().Be("Series Title - V01C01 - Part 1");
        }

        [Test]
        public void should_trim_question_marks_from_end_of_chapter_title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Scene;

            var chapter = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "Part 1?")
                            .With(e => e.VolumeNumber = 1)
                            .With(e => e.Number = 1)
                            .Build();

            Subject.BuildFileName(new List<Work> { chapter }, new Series { Title = "Series Title" }, _workFile)
                   .Should().Be("Series Title - V01C01 - Part 1");
        }

        [Test]
        public void should_replace_double_period_with_single_period()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}";

            var chapter = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "Part 1")
                            .With(e => e.VolumeNumber = 1)
                            .With(e => e.Number = 1)
                            .Build();

            Subject.BuildFileName(new List<Work> { chapter }, new Series { Title = "Series Title." }, _workFile)
                   .Should().Be("Series.Title.V01C01.Part.1");
        }

        [Test]
        public void should_replace_triple_period_with_single_period()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}";

            var chapter = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "Part 1")
                            .With(e => e.VolumeNumber = 1)
                            .With(e => e.Number = 1)
                            .Build();

            Subject.BuildFileName(new List<Work> { chapter }, new Series { Title = "Series Title.." }, _workFile)
                   .Should().Be("Series.Title.V01C01.Part.1");
        }

        [Test]
        public void should_not_replace_absolute_numbering_when_series_is_not_sequential()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{absolute:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.V01C01.Chapter.Title");
        }

        [Test]
        public void should_replace_standard_and_absolute_numbering_when_series_is_sequential()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{absolute:00}.{Chapter.Title}";

            _chapter1.AbsoluteNumber = 100;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.V01C01.100.Chapter.Title");
        }

        [Test]
        public void should_replace_standard_numbering_when_series_is_sequential()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.V01C01.Chapter.Title");
        }

        [Test]
        public void should_replace_absolute_numbering_when_series_is_sequential()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series.Title}.{absolute:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.01.Chapter.Title");
        }

        [Test]
        public void should_replace_duplicate_numbering_individually()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series.Title}.{volume}x{chapter:00}.{absolute:000}\\{Series.Title}.V{volume:00}C{chapter:00}.{absolute:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.1x01.001\\Series.Title.V01C01.01.Chapter.Title".AsOsAgnostic());
        }

        [Test]
        public void should_replace_individual_volume_chapter_tokens()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series Title} Volume {volume:0000} Chapter {chapter:0000}\\{Series.Title}.V{volume:00}C{chapter:00}.{absolute:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title Volume 0001 Chapter 0001\\Series.Title.V01C01.01.Chapter.Title".AsOsAgnostic());
        }

        [Test]
        public void should_use_standard_naming_when_sequential_chapter_has_no_absolute_number()
        {
            _series.Ordering = Order.Sequential;
            _chapter1.AbsoluteNumber = null;

            _namingConfig.HierarchicalChapterFormat = "{Series Title} - {volume:0}x{chapter:00} - {Chapter Title}";
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1, }, _series, _workFile)
                   .Should().Be("Series Title - 1x01 - Chapter Title");
        }

        [Test]
        public void should_include_affixes_if_value_not_empty()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}{_Chapter.Title_}{Quality.Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.V01C01_Chapter.Title_Scan.MQ");
        }

        [Test]
        public void should_not_include_affixes_if_value_empty()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}{_Chapter.Title_}";

            _chapter1.Title = "";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.V01C01");
        }

        [Test]
        public void should_format_comicinfo_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.[{ComicInfo Language}]";

            GivenMediaInfoModel(languageIso: "ja");

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.V01C01.Chapter.Title.[ja]");
        }

        [TestCase("cbz", "CBZ")]
        [TestCase("cbr", "CBR")]
        [TestCase("cb7", "CB7")]
        [TestCase("cbt", "CBT")]
        public void should_format_container_format(string containerFormat, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{ComicInfo Container}";

            GivenMediaInfoModel(containerFormat: containerFormat);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be($"Series.Title.V01C01.Chapter.Title.{expected}");
        }

        [TestCase("jpeg", "JPEG")]
        [TestCase("png", "PNG")]
        [TestCase("webp", "WEBP")]
        [TestCase("gif", "GIF")]
        public void should_format_image_format(string imageFormat, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{ComicInfo ImageFormat}";

            GivenMediaInfoModel(imageFormat: imageFormat);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be($"Series.Title.V01C01.Chapter.Title.{expected}");
        }

        [TestCase(24, "24")]
        [TestCase(20, "20")]
        [TestCase(32, "32")]
        public void should_format_page_count(int pageCount, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{ComicInfo PageCount}p";

            GivenMediaInfoModel(pageCount: pageCount);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be($"Series.Title.V01C01.Chapter.Title.{expected}p");
        }

        [TestCase("ja", "ja")]
        [TestCase("en", "en")]
        [TestCase("ko", "ko")]
        [TestCase("zh", "zh")]
        public void should_format_language_iso(string languageIso, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.[{ComicInfo Language}]";

            GivenMediaInfoModel(languageIso: languageIso);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be($"Series.Title.V01C01.Chapter.Title.[{expected}]");
        }

        [Test]
        public void should_format_multiple_comicinfo_tokens()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{ComicInfo Container}.{ComicInfo ImageFormat}.{ComicInfo PageCount}p.[{ComicInfo Language}]";

            GivenMediaInfoModel(containerFormat: "cbz", imageFormat: "jpeg", pageCount: 24, languageIso: "ja");

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.V01C01.Chapter.Title.CBZ.JPEG.24p.[ja]");
        }

        [Ignore("not currently supported")]
        [Test]
        public void should_remove_duplicate_non_word_characters()
        {
            _series.Title = "Series Title.";
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.{volume}x{chapter:00}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.1x01");
        }

        [Test]
        public void should_use_existing_filename_when_scene_name_is_not_available()
        {
            _namingConfig.RenameChapters = true;
            _namingConfig.HierarchicalChapterFormat = "{Original Title}";

            _workFile.SceneName = null;
            _workFile.RelativePath = "existing.file.cbz";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_workFile.RelativePath));
        }

        [Test]
        public void should_be_able_to_use_only_original_title()
        {
            _series.Title = "Series Title";
            _namingConfig.HierarchicalChapterFormat = "{Original Title}";

            _workFile.SceneName = "Series.Title.V01C01.xvid-LOL";
            _workFile.RelativePath = "Series Title - V01C01 - Test";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.V01C01.xvid-LOL");
        }

        [Test]
        public void should_allow_period_between_volume_and_chapter()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}.C{chapter:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.V01.C01.Chapter.Title");
        }

        [Test]
        public void should_allow_space_between_volume_and_chapter()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00} C{chapter:00} - {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - V01 C01 - Chapter Title");
        }

        [Test]
        public void should_replace_quality_proper_with_v2_for_sequential_v2()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Quality Proper}";

            GivenProper();

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("v2");
        }

        [Test]
        public void should_not_include_quality_proper_when_release_is_not_a_proper()
        {
            _namingConfig.HierarchicalChapterFormat = "{Quality Title} {Quality Proper}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Scan MQ");
        }

        [Test]
        public void should_wrap_proper_in_square_brackets()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} [{Quality Title}] {[Quality Proper]}";

            GivenProper();

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - V01C01 [Scan MQ] [Proper]");
        }

        [Test]
        public void should_not_wrap_proper_in_square_brackets_when_not_a_proper()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} [{Quality Title}] {[Quality Proper]}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - V01C01 [Scan MQ]");
        }

        [Test]
        public void should_replace_quality_full_with_quality_title_only_when_not_a_proper()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} [{Quality Full}]";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - V01C01 [Scan MQ]");
        }

        [Test]
        public void should_replace_quality_full_with_quality_title_and_proper_only_when_a_proper()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} [{Quality Full}]";

            GivenProper();

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - V01C01 [Scan MQ Proper]");
        }

        [Test]
        public void should_replace_quality_full_with_quality_title_and_real_when_a_real()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} [{Quality Full}]";
            GivenReal();

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - V01C01 [Scan MQ REAL]");
        }

        [TestCase(' ')]
        [TestCase('-')]
        [TestCase('.')]
        [TestCase('_')]
        public void should_trim_extra_separators_from_end_when_quality_proper_is_not_included(char separator)
        {
            _namingConfig.HierarchicalChapterFormat = string.Format("{{Quality{0}Title}}{0}{{Quality{0}Proper}}", separator);

            var expected = separator == ' ' ? "Scan MQ" : $"Scan{separator}MQ";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(expected);
        }

        [TestCase(' ')]
        [TestCase('-')]
        [TestCase('.')]
        [TestCase('_')]
        public void should_trim_extra_separators_from_middle_when_quality_proper_is_not_included(char separator)
        {
            _namingConfig.HierarchicalChapterFormat = string.Format("{{Quality{0}Title}}{0}{{Quality{0}Proper}}{0}{{Chapter{0}Title}}", separator);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be($"Scan{separator}MQ{separator}Chapter{separator}Title");
        }

        [Test]
        public void should_not_require_a_separator_between_tokens()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "[{Release Group}]{Series.CleanTitle}.{absolute:000}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("[OcularrTest]Series.Title.001");
        }

        [Test]
        public void should_be_able_to_use_original_filename_only()
        {
            _series.Title = "Series Title";
            _namingConfig.HierarchicalChapterFormat = "{Original Filename}";

            _workFile.SceneName = "Series.Title.V01C01.xvid-LOL";
            _workFile.RelativePath = "Series Title - V01C01 - Test";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - V01C01 - Test");
        }

        [Test]
        public void should_use_Ocularr_as_release_group_when_not_available()
        {
            _workFile.ReleaseGroup = null;
            _namingConfig.HierarchicalChapterFormat = "{Release Group}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Ocularr");
        }

        [TestCase("{Chapter Title}{-Release Group}", "Chapter Title")]
        [TestCase("{Chapter Title}{ Release Group}", "Chapter Title")]
        [TestCase("{Chapter Title}{ [Release Group]}", "Chapter Title")]
        public void should_not_use_Ocularr_as_release_group_if_pattern_has_separator(string pattern, string expectedFileName)
        {
            _workFile.ReleaseGroup = null;
            _namingConfig.HierarchicalChapterFormat = pattern;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(expectedFileName);
        }

        [TestCase("0SEC")]
        [TestCase("2HD")]
        [TestCase("IMMERSE")]
        public void should_use_existing_casing_for_release_group(string releaseGroup)
        {
            _workFile.ReleaseGroup = releaseGroup;
            _namingConfig.HierarchicalChapterFormat = "{Release Group}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(releaseGroup);
        }

        [TestCase("en-US")]
        [TestCase("fr-FR")]
        [TestCase("az")]
        [TestCase("tr-TR")]
        public void should_replace_all_tokens_for_different_cultures(string culture)
        {
            var oldCulture = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);

                _workFile.ReleaseGroup = null;

                GivenMediaInfoModel(pageCount: 24);

                _namingConfig.HierarchicalChapterFormat = "{ComicInfo PageCount}";

                Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                       .Should().Be("24");
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = oldCulture;
            }
        }

        [Test]
        public void should_not_update_media_info_if_no_series_path_available()
        {
            _namingConfig.HierarchicalChapterFormat =
                "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{ComicInfo Language}";

            GivenMediaInfoModel(schemaRevision: 3);
            _series.Path = null;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile);

            Mocker.GetMock<IUpdateComicInfo>().Verify(v => v.Update(_workFile, _series), Times.Never());
        }

        [Test]
        public void should_not_update_media_info_if_token_not_configured_and_revision_is_old()
        {
            _namingConfig.HierarchicalChapterFormat =
                "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}";

            GivenMediaInfoModel(schemaRevision: 3);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile);

            Mocker.GetMock<IUpdateComicInfo>().Verify(v => v.Update(_workFile, _series), Times.Never());
        }

        [Test]
        public void should_not_update_media_info_if_token_configured_and_revision_is_current()
        {
            _namingConfig.HierarchicalChapterFormat =
                "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{ComicInfo Language}";

            GivenMediaInfoModel(schemaRevision: 5);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile);

            Mocker.GetMock<IUpdateComicInfo>().Verify(v => v.Update(_workFile, _series), Times.Never());
        }

        [Test]
        public void should_not_update_media_info_if_token_configured_and_revision_is_newer()
        {
            _namingConfig.HierarchicalChapterFormat =
                "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{ComicInfo Language}";

            GivenMediaInfoModel(schemaRevision: 8);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile);

            Mocker.GetMock<IUpdateComicInfo>().Verify(v => v.Update(_workFile, _series), Times.Never());
        }

        [Test]
        public void should_replace_release_hash_with_stored_hash()
        {
            _namingConfig.HierarchicalChapterFormat = "{Release Hash}";

            _workFile.ReleaseHash = "ABCDEFGH";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("ABCDEFGH");
        }

        [Test]
        public void should_replace_null_release_hash_with_empty_string()
        {
            _namingConfig.HierarchicalChapterFormat = "{Release Hash}";

            _workFile.ReleaseHash = null;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be(string.Empty);
        }

        [Test]
        public void should_maintain_ellipsis_in_naming_format()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}.C{chapter:00}...{Chapter.CleanTitle}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                .Should().Be("Series.Title.V01.C01...Chapter.Title");
        }

        [Test]
        public void should_format_series_status_token()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - {Series Status}";
            _series.Status = SeriesStatusType.Ongoing;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - Ongoing");
        }

        [Test]
        public void should_format_series_status_token_completed()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - {Series Status}";
            _series.Status = SeriesStatusType.Completed;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title - Completed");
        }

        [Test]
        public void should_format_series_type_token_manga()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} [{Series Type}]";
            _series.SeriesType = SeriesType.Manga;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title [Manga]");
        }

        [Test]
        public void should_format_series_type_token_comic()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} [{Series Type}]";
            _series.SeriesType = SeriesType.Comic;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title [Comic]");
        }

        [Test]
        public void should_format_series_content_rating_token()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} ({Series ContentRating})";
            _series.ContentRating = "Teen";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title (Teen)");
        }

        [Test]
        public void should_return_empty_string_for_series_content_rating_when_null()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title}{-Series ContentRating}";
            _series.ContentRating = null;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title");
        }

        [Test]
        public void should_format_series_genres_token()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} [{Series Genres}]";
            _series.Genres = ["Action", "Adventure", "Fantasy"];

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title [Action, Adventure, Fantasy]");
        }

        [Test]
        public void should_return_empty_string_for_series_genres_when_null()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title}{-Series Genres}";
            _series.Genres = null;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title");
        }

        [Test]
        public void should_format_series_publisher_token()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} ({Series Publisher})";
            _series.Publishers = [new SeriesPublisher { Name = "Reedstamp Tent", Type = PublisherType.English }, new SeriesPublisher { Name = "Condor", Type = PublisherType.Original }];

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title (Condor)");
        }

        [Test]
        public void should_format_series_publishers_token()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} ({Series Publishers})";
            _series.Publishers = [new SeriesPublisher { Name = "Condor", Type = PublisherType.Original }, new SeriesPublisher { Name = "Reedstamp Tent", Type = PublisherType.English }];

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title (Condor, Reedstamp Tent)");
        }

        [Test]
        public void should_return_empty_string_for_series_publisher_when_publishers_null()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title}{-Series Publisher}";
            _series.Publishers = null;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title");
        }

        [Test]
        public void should_format_chapter_page_count_token()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} {Chapter PageCount}p";
            _chapter1.PageCount = 42;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 42p");
        }

        [Test]
        public void should_return_empty_string_for_chapter_page_count_when_zero()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00}{-Chapter PageCount}";
            _chapter1.PageCount = 0;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01");
        }

        [Test]
        public void should_format_chapter_year_token()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} ({Chapter Year})";
            _chapter1.ReleaseDate = "1997-07-22";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 (1997)");
        }

        [TestCase("1997")]
        [TestCase("1997-07")]
        public void should_format_chapter_year_token_for_partial_release_date(string releaseDate)
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} ({Chapter Year})";
            _chapter1.ReleaseDate = releaseDate;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 (1997)");
        }

        [Test]
        public void should_return_empty_string_for_chapter_year_when_release_date_is_null()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00}{-Chapter Year}";
            _chapter1.ReleaseDate = null;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01");
        }

        [TestCase(ReleaseType.Unknown, "Unknown")]
        [TestCase(ReleaseType.SingleChapter, "SingleChapter")]
        [TestCase(ReleaseType.MultiChapter, "MultiChapter")]
        [TestCase(ReleaseType.VolumePack, "VolumePack")]
        public void should_format_release_type_token(ReleaseType releaseType, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} [{Release Type}]";
            _workFile.ReleaseType = releaseType;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be($"Series Title V01C01 [{expected}]");
        }

        [Test]
        public void should_format_color_profile_for_color_comics()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} {ComicInfo ColorProfile}";

            GivenMediaInfoModel(colorProfile: ComicColorProfile.StandardRGB);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 Color");
        }

        [Test]
        public void should_format_color_profile_for_grayscale_comics()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} {ComicInfo ColorProfile}";

            GivenMediaInfoModel(colorProfile: ComicColorProfile.Grayscale);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 B&W");
        }

        [Test]
        public void should_format_color_profile_for_cmyk()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} {ComicInfo ColorProfile}";

            GivenMediaInfoModel(colorProfile: ComicColorProfile.CMYK);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 CMYK");
        }

        [Test]
        public void should_return_unknown_color_profile_when_media_info_is_null()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} {ComicInfo ColorProfile}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 Unknown");
        }

        [Test]
        public void should_format_resolution_token()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} {ComicInfo Resolution}";

            GivenMediaInfoModel(imageWidth: 1920, imageHeight: 2560);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 1920 x 2560");
        }

        [Test]
        public void should_return_unknown_resolution_when_dimensions_are_zero()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} {ComicInfo Resolution}";

            GivenMediaInfoModel(imageWidth: 0, imageHeight: 0);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 Unknown");
        }

        [Test]
        public void should_format_reading_direction_left_to_right()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} {ComicInfo ReadingDirection}";

            GivenMediaInfoModel(isRightToLeft: false);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 Left to Right");
        }

        [Test]
        public void should_format_reading_direction_right_to_left_for_manga()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} {ComicInfo ReadingDirection}";

            GivenMediaInfoModel(isRightToLeft: true);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 Right to Left");
        }

        [Test]
        public void should_format_comicinfo_publisher()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} ({ComicInfo Publisher})";

            GivenMediaInfoModel(publisher: "Condor");

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 (Condor)");
        }

        [Test]
        public void should_format_comicinfo_writers()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} ({ComicInfo Writers})";

            GivenMediaInfoModel(writers: "Crystal Pretzel");

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 (Crystal Pretzel)");
        }

        [Test]
        public void should_format_comicinfo_story_arc()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} [{ComicInfo StoryArc}]";

            GivenMediaInfoModel(storyArc: "Volume Title");

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 [Volume Title]");
        }

        [Test]
        public void should_format_comicinfo_content_rating()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00} ({ComicInfo ContentRating})";

            GivenMediaInfoModel(contentRating: "Teen");

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01 (Teen)");
        }

        [Test]
        public void should_return_empty_for_comicinfo_publisher_when_null()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00}{-ComicInfo Publisher}";

            GivenMediaInfoModel(publisher: null);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01");
        }

        [Test]
        public void should_return_empty_for_comicinfo_writers_when_null()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00}{-ComicInfo Writers}";

            GivenMediaInfoModel(writers: null);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01");
        }

        [Test]
        public void should_return_empty_for_comicinfo_story_arc_when_null()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00}{-ComicInfo StoryArc}";

            GivenMediaInfoModel(storyArc: null);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01");
        }

        [Test]
        public void should_return_empty_for_comicinfo_content_rating_when_null()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} V{volume:00}C{chapter:00}{-ComicInfo ContentRating}";

            GivenMediaInfoModel(contentRating: null);

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title V01C01");
        }

        [Test]
        public void should_replace_Series_TitleYear()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series TitleYear}";
            _series.Year = 1997;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title (1997)");
        }

        [Test]
        public void should_replace_Series_CleanTitleYear()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.CleanTitleYear}";
            _series.Year = 1997;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title.1997");
        }

        [Test]
        public void should_replace_Series_TitleWithoutYear()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series TitleWithoutYear}";
            _series.Title = "Series Title (1997)";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title");
        }

        [Test]
        public void should_replace_Series_CleanTitleWithoutYear()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.CleanTitleWithoutYear}";
            _series.Title = "Series Title (1997)";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title");
        }

        [Test]
        public void should_replace_Series_TitleThe()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series TitleThe}";
            _series.Title = "The Series Title";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title, The");
        }

        [Test]
        public void should_replace_Series_CleanTitleThe()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.CleanTitleThe}";
            _series.Title = "The Series Title";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title,.The");
        }

        [Test]
        public void should_replace_Series_TitleTheYear()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series TitleTheYear}";
            _series.Title = "The Series Title";
            _series.Year = 1997;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title, The (1997)");
        }

        [Test]
        public void should_replace_Series_CleanTitleTheYear()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.CleanTitleTheYear}";
            _series.Title = "The Series Title";
            _series.Year = 1997;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title,.The.1997");
        }

        [Test]
        public void should_replace_Series_TitleTheWithoutYear()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series TitleTheWithoutYear}";
            _series.Title = "The Series Title (1997)";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series Title, The");
        }

        [Test]
        public void should_replace_Series_CleanTitleTheWithoutYear()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.CleanTitleTheWithoutYear}";
            _series.Title = "The Series Title (1997)";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Series.Title,.The");
        }

        [Test]
        public void should_replace_Series_TitleFirstCharacter()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series TitleFirstCharacter}";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("S");
        }

        [Test]
        public void should_replace_Series_Year()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Year}";
            _series.Year = 1997;

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("1997");
        }

        [Test]
        public void should_replace_Series_ForeignSeriesId()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series GutterId}";
            _series.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000012345");

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("00000000-0000-0000-0000-000000012345");
        }

        [Test]
        public void should_replace_Chapter_CleanTitle()
        {
            _namingConfig.HierarchicalChapterFormat = "{Chapter.CleanTitle}";
            _chapter1.Title = "Chapter Title: The Beginning";

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("Chapter.Title.The.Beginning");
        }

        [Test]
        public void should_replace_Custom_Formats()
        {
            _namingConfig.HierarchicalChapterFormat = "{Custom Formats}";
            var customFormats = new List<CustomFormat>
            {
                new CustomFormat { Name = "HQ", IncludeCustomFormatWhenRenaming = true },
                new CustomFormat { Name = "Official", IncludeCustomFormatWhenRenaming = true }
            };

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile, customFormats: customFormats)
                   .Should().Be("HQ Official");
        }

        [Test]
        public void should_replace_Custom_Format_by_name()
        {
            _namingConfig.HierarchicalChapterFormat = "{Custom Format:Official}";
            var customFormats = new List<CustomFormat>
            {
                new CustomFormat { Name = "HQ", IncludeCustomFormatWhenRenaming = true },
                new CustomFormat { Name = "Official", IncludeCustomFormatWhenRenaming = true }
            };

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile, customFormats: customFormats)
                   .Should().Be("Official");
        }

        [Test]
        public void should_replace_external_id_token()
        {
            _namingConfig.HierarchicalChapterFormat = "{MangaDexId}";

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(x => x.GetBySeriesId(_series.Id))
                  .Returns(new List<ExternalLink>
                  {
                      new ExternalLink { Name = "MangaDex", ExternalId = "abc123" }
                  });

            Subject.BuildFileName(new List<Work> { _chapter1 }, _series, _workFile)
                   .Should().Be("abc123");
        }

        private void GivenMediaInfoModel(string containerFormat = "cbz",
                                         string imageFormat = "jpeg",
                                         string languageIso = "ja",
                                         int pageCount = 24,
                                         int schemaRevision = 5,
                                         ComicColorProfile colorProfile = ComicColorProfile.Unknown,
                                         int imageWidth = 0,
                                         int imageHeight = 0,
                                         bool isRightToLeft = false,
                                         string publisher = null,
                                         string writers = null,
                                         string storyArc = null,
                                         string contentRating = null)
        {
            _workFile.MediaInfo = new ComicMediaInfoModel
            {
                ContainerFormat = containerFormat,
                ImageFormat = imageFormat,
                LanguageISO = languageIso,
                PageCount = pageCount,
                SchemaRevision = schemaRevision,
                ColorProfile = colorProfile,
                ImageWidth = imageWidth,
                ImageHeight = imageHeight,
                IsRightToLeft = isRightToLeft,
                Publisher = publisher,
                Writers = writers,
                StoryArc = storyArc,
                ContentRating = contentRating
            };
        }
    }
}
