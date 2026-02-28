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
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class FileNameBuilderFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Chapter _chapter1;
        private ChapterFile _chapterFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .With(s => s.Title = "One Piece")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _chapter1 = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "Romance Dawn")
                            .With(e => e.VolumeNumber = 1)
                            .With(e => e.ChapterNumber = 1)
                            .With(e => e.AbsoluteChapterNumber = 1)
                            .Build();

            _chapterFile = new ChapterFile { Quality = new QualityModel(Quality.ScanHD), ReleaseGroup = "SonarrTest" };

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

        private void GivenReal()
        {
            _chapterFile.Quality.Revision.Real = 1;
        }

        [Test]
        public void should_replace_Series_space_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One Piece");
        }

        [Test]
        public void should_replace_Series_underscore_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series_Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One_Piece");
        }

        [Test]
        public void should_replace_Series_dot_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece");
        }

        [Test]
        public void should_replace_Series_dash_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series-Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One-Piece");
        }

        [Test]
        public void should_replace_SERIES_TITLE_with_all_caps()
        {
            _namingConfig.HierarchicalChapterFormat = "{SERIES TITLE}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("ONE PIECE");
        }

        [Test]
        public void should_replace_SERIES_TITLE_with_random_casing_should_keep_original_casing()
        {
            _namingConfig.HierarchicalChapterFormat = "{sErIES-tItLE}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(_series.Title.Replace(' ', '-'));
        }

        [Test]
        public void should_replace_series_title_with_all_lower_case()
        {
            _namingConfig.HierarchicalChapterFormat = "{series title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("one piece");
        }

        [Test]
        public void should_cleanup_Series_Title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.CleanTitle}";
            _series.Title = "One Piece (1997)";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.1997");
        }

        [Test]
        public void should_replace_chapter_title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Chapter Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("Romance Dawn");
        }

        [Test]
        public void should_replace_chapter_title_if_pattern_has_random_casing()
        {
            _namingConfig.HierarchicalChapterFormat = "{ePisOde-TitLe}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("Romance-Dawn");
        }

        [Test]
        public void should_replace_volume_number_with_single_digit()
        {
            _chapter1.VolumeNumber = 1;
            _namingConfig.HierarchicalChapterFormat = "{volume}x{chapter}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("1x1");
        }

        [Test]
        public void should_replace_volume00_number_with_two_digits()
        {
            _chapter1.VolumeNumber = 1;
            _namingConfig.HierarchicalChapterFormat = "{volume:00}x{chapter}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("01x1");
        }

        [Test]
        public void should_replace_chapter_number_with_single_digit()
        {
            _chapter1.VolumeNumber = 1;
            _namingConfig.HierarchicalChapterFormat = "{volume}x{chapter}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("1x1");
        }

        [Test]
        public void should_replace_chapter00_number_with_two_digits()
        {
            _chapter1.VolumeNumber = 1;
            _namingConfig.HierarchicalChapterFormat = "{volume}x{chapter:00}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("1x01");
        }

        [Test]
        public void should_replace_quality_title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Quality Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("HDTV-720p");
        }

        [Test]
        public void should_replace_quality_proper_with_proper()
        {
            _namingConfig.HierarchicalChapterFormat = "{Quality Proper}";
            GivenProper();

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("Proper");
        }

        [Test]
        public void should_replace_quality_real_with_real()
        {
            _namingConfig.HierarchicalChapterFormat = "{Quality Real}";
            GivenReal();

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("REAL");
        }

        [Test]
        public void should_replace_all_contents_in_pattern()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title} [{Quality Title}]";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One Piece - V01C01 - Romance Dawn [HDTV-720p]");
        }

        [TestCase("Some Escaped {{ String", "Some Escaped { String")]
        [TestCase("Some Escaped }} String", "Some Escaped } String")]
        [TestCase("Some Escaped {{Series Title}} String", "Some Escaped {Series Title} String")]
        [TestCase("Some Escaped {{{Series Title}}} String", "Some Escaped {One Piece} String")]
        public void should_escape_token_in_format(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(expected);
        }

        [Test]
        public void should_escape_token_in_title()
        {
            _namingConfig.HierarchicalChapterFormat = "Some Unescaped {Series Title} String";
            _series.Title = "My {Quality Full} Title";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("Some Unescaped My {Quality Full} Title String");
        }

        [Test]
        public void use_file_name_when_sceneName_is_null()
        {
            _namingConfig.RenameChapters = false;
            _chapterFile.RelativePath = "One Piece - V01C01 - Test";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_chapterFile.RelativePath));
        }

        [Test]
        public void use_path_when_sceneName_and_relative_path_are_null()
        {
            _namingConfig.RenameChapters = false;
            _chapterFile.RelativePath = null;
            _chapterFile.Path = @"C:\Test\Unsorted\One Piece - V01C01 - Test".AsOsAgnostic();

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_chapterFile.Path));
        }

        [Test]
        public void use_file_name_when_sceneName_is_not_null()
        {
            _namingConfig.RenameChapters = false;
            _chapterFile.SceneName = "One.Piece.V01C01.xvid-LOL";
            _chapterFile.RelativePath = "One Piece - V01C01 - Test";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.V01C01.xvid-LOL");
        }

        [Test]
        public void should_replace_illegal_characters_when_renaming_is_disabled()
        {
            _namingConfig.RenameChapters = false;
            _namingConfig.ReplaceIllegalCharacters = true;
            _namingConfig.ColonReplacementFormat = ColonReplacementFormat.Smart;

            _chapterFile.SceneName = "One.Piece.V01C01.xvid:LOL";
            _chapterFile.RelativePath = "One Piece - V01C01 - Test";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                .Should().Be("One.Piece.V01C01.xvid-LOL");
        }

        [Test]
        public void should_use_releaseDate_if_series_isDaily_and_not_a_special()
        {
            _namingConfig.ChronologicalChapterFormat = "{Series Title} - {air-date} - {Chapter Title}";

            _series.Title = "The Daily Manga with Eiichiro Oda";
            _series.Ordering = Order.Chronological;

            _chapter1.ReleaseDate = "2012-12-13";
            _chapter1.Title = "Romance Dawn";
            _chapter1.VolumeNumber = 1;
            _chapter1.ChapterNumber = 1;

            _chapterFile.VolumeNumber = 1;

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("The Daily Manga with Eiichiro Oda - 2012-12-13 - Romance Dawn");
        }

        [Test]
        public void should_use_standard_if_series_isDaily_special()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";

            _series.Title = "The Daily Manga with Eiichiro Oda";
            _series.Ordering = Order.Chronological;

            _chapter1.ReleaseDate = "2012-12-13";
            _chapter1.Title = "Romance Dawn";
            _chapter1.VolumeNumber = 0;
            _chapter1.ChapterNumber = 1;

            _chapterFile.VolumeNumber = 0;

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("The Daily Manga with Eiichiro Oda - V00C01 - Romance Dawn");
        }

        [Test]
        public void should_set_releasedate_to_unknown_if_not_available()
        {
            _namingConfig.ChronologicalChapterFormat = "{Series Title} - {Release-Date} - {Chapter Title}";

            _series.Title = "The Daily Manga with Eiichiro Oda";
            _series.Ordering = Order.Chronological;

            _chapter1.ReleaseDate = null;
            _chapter1.Title = "Romance Dawn";
            _chapter1.VolumeNumber = 1;
            _chapter1.ChapterNumber = 1;

            _chapterFile.VolumeNumber = 1;

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("The Daily Manga with Eiichiro Oda - Unknown - Romance Dawn");
        }

        [Test]
        public void should_not_clean_chapter_title_if_there_is_only_one()
        {
            var title = "Romance Dawn (1)";
            _chapter1.Title = title;

            _namingConfig.HierarchicalChapterFormat = "{Chapter Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(title);
        }

        [Test]
        public void should_should_replace_release_group()
        {
            _namingConfig.HierarchicalChapterFormat = "{Release Group}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(_chapterFile.ReleaseGroup);
        }

        [Test]
        public void should_be_able_to_use_original_title()
        {
            _series.Title = "One Piece";
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - {Original Title}";

            _chapterFile.SceneName = "One.Piece.V01C01.xvid-LOL";
            _chapterFile.RelativePath = "One Piece - V01C01 - Test";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One Piece - One.Piece.V01C01.xvid-LOL");
        }

        [Test]
        public void should_trim_periods_from_end_of_chapter_title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Scene;

            var chapter = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "Part 1.")
                            .With(e => e.VolumeNumber = 1)
                            .With(e => e.ChapterNumber = 1)
                            .Build();

            Subject.BuildFileName(new List<Chapter> { chapter }, new Series { Title = "One Piece" }, _chapterFile)
                   .Should().Be("One Piece - V01C01 - Part 1");
        }

        [Test]
        public void should_trim_question_marks_from_end_of_chapter_title()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Scene;

            var chapter = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "Part 1?")
                            .With(e => e.VolumeNumber = 1)
                            .With(e => e.ChapterNumber = 1)
                            .Build();

            Subject.BuildFileName(new List<Chapter> { chapter }, new Series { Title = "One Piece" }, _chapterFile)
                   .Should().Be("One Piece - V01C01 - Part 1");
        }

        [Test]
        public void should_replace_double_period_with_single_period()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}";

            var chapter = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "Part 1")
                            .With(e => e.VolumeNumber = 1)
                            .With(e => e.ChapterNumber = 1)
                            .Build();

            Subject.BuildFileName(new List<Chapter> { chapter }, new Series { Title = "One Piece." }, _chapterFile)
                   .Should().Be("One.Piece.V01C01.Part.1");
        }

        [Test]
        public void should_replace_triple_period_with_single_period()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}";

            var chapter = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "Part 1")
                            .With(e => e.VolumeNumber = 1)
                            .With(e => e.ChapterNumber = 1)
                            .Build();

            Subject.BuildFileName(new List<Chapter> { chapter }, new Series { Title = "One Piece.." }, _chapterFile)
                   .Should().Be("One.Piece.V01C01.Part.1");
        }

        [Test]
        public void should_not_replace_absolute_numbering_when_series_is_not_sequential()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{absolute:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.V01C01.Romance.Dawn");
        }

        [Test]
        public void should_replace_standard_and_absolute_numbering_when_series_is_sequential()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{absolute:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.V01C01.001.Romance.Dawn");
        }

        [Test]
        public void should_replace_standard_numbering_when_series_is_sequential()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.V01C01.Romance.Dawn");
        }

        [Test]
        public void should_replace_absolute_numbering_when_series_is_sequential()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series.Title}.{absolute:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.001.Romance.Dawn");
        }

        [Test]
        public void should_replace_duplicate_numbering_individually()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series.Title}.{volume}x{chapter:00}.{absolute:000}\\{Series.Title}.V{volume:00}C{chapter:00}.{absolute:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.1x01.001\\One.Piece.V01C01.001.Romance.Dawn".AsOsAgnostic());
        }

        [Test]
        public void should_replace_individual_volume_chapter_tokens()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Series Title} Volume {volume:0000} Chapter {chapter:0000}\\{Series.Title}.V{volume:00}C{chapter:00}.{absolute:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One Piece Volume 0001 Chapter 0001\\One.Piece.V01C01.001.Romance.Dawn".AsOsAgnostic());
        }

        [Test]
        public void should_use_standard_naming_when_sequential_chapter_has_no_absolute_number()
        {
            _series.Ordering = Order.Sequential;
            _chapter1.AbsoluteChapterNumber = null;

            _namingConfig.HierarchicalChapterFormat = "{Series Title} - {volume:0}x{chapter:00} - {Chapter Title}";
            _namingConfig.SequentialChapterFormat = "{Series Title} - {absolute:000} - {Chapter Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1, }, _series, _chapterFile)
                   .Should().Be("One Piece - 1x01 - Romance Dawn");
        }

        [Test]
        public void should_include_affixes_if_value_not_empty()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}{_Chapter.Title_}{Quality.Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.V01C01_Romance.Dawn_HDTV-720p");
        }

        [Test]
        public void should_not_include_affixes_if_value_empty()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}{_Chapter.Title_}";

            _chapter1.Title = "";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.V01C01");
        }

        [Test]
        public void should_format_mediainfo_properly()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{MEDIAINFO.FULL}";

            _chapterFile.MediaInfo = new Core.MediaFiles.MediaInfo.ComicMediaInfoModel()
            {
                VideoFormat = "h264",
                AudioStreams =
                [
                    new MediaInfoAudioStreamModel
                    {
                        Format = "dts",
                        Language = "eng",
                    },
                    new MediaInfoAudioStreamModel
                    {
                        Format = "dts",
                        Language = "spa",
                    },
                ],
                SubtitleStreams =
                [
                    new MediaInfoSubtitleStreamModel { Language = "eng" },
                    new MediaInfoSubtitleStreamModel { Language = "spa" },
                    new MediaInfoSubtitleStreamModel { Language = "ita" },
                ],
            };

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.V01C01.Romance.Dawn.H264.DTS[EN+ES].[EN+ES+IT]");
        }

        [TestCase("nob", "NB")]
        [TestCase("swe", "SV")]
        [TestCase("zho", "ZH")]
        [TestCase("chi", "ZH")]
        [TestCase("fre", "FR")]
        [TestCase("rum", "RO")]
        [TestCase("per", "FA")]
        [TestCase("ger", "DE")]
        [TestCase("gsw", "DE")]
        [TestCase("cze", "CS")]
        [TestCase("ice", "IS")]
        [TestCase("dut", "NL")]
        [TestCase("nor", "NO")]
        [TestCase("geo", "KA")]
        [TestCase("kat", "KA")]
        public void should_format_languagecodes_properly(string language, string code)
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{MEDIAINFO.FULL}";

            _chapterFile.MediaInfo = new Core.MediaFiles.MediaInfo.MediaInfoModel()
            {
                VideoFormat = "h264",
                AudioStreams =
                [
                    new MediaInfoAudioStreamModel
                    {
                        Format = "dts",
                        Channels = 6,
                        Language = "eng",
                    },
                ],
                SubtitleStreams =
                [
                    new MediaInfoSubtitleStreamModel { Language = language },
                ],
                SchemaRevision = 3
            };

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be($"One.Piece.V01C01.Romance.Dawn.H264.DTS.[{code}]");
        }

        [Test]
        public void should_exclude_english_in_mediainfo_audio_language()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{MEDIAINFO.FULL}";

            _chapterFile.MediaInfo = new Core.MediaFiles.MediaInfo.MediaInfoModel()
            {
                VideoFormat = "h264",
                AudioStreams =
                [
                    new MediaInfoAudioStreamModel
                    {
                        Format = "dts",
                        Language = "eng",
                    },
                ],
                SubtitleStreams =
                [
                    new MediaInfoSubtitleStreamModel { Language = "eng" },
                    new MediaInfoSubtitleStreamModel { Language = "spa" },
                    new MediaInfoSubtitleStreamModel { Language = "ita" },
                ],
            };

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.V01C01.Romance.Dawn.H264.DTS.[EN+ES+IT]");
        }

        [Ignore("not currently supported")]
        [Test]
        public void should_remove_duplicate_non_word_characters()
        {
            _series.Title = "One Piece.";
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.{volume}x{chapter:00}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.1x01");
        }

        [Test]
        public void should_use_existing_filename_when_scene_name_is_not_available()
        {
            _namingConfig.RenameChapters = true;
            _namingConfig.HierarchicalChapterFormat = "{Original Title}";

            _chapterFile.SceneName = null;
            _chapterFile.RelativePath = "existing.file.mkv";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_chapterFile.RelativePath));
        }

        [Test]
        public void should_be_able_to_use_only_original_title()
        {
            _series.Title = "One Piece";
            _namingConfig.HierarchicalChapterFormat = "{Original Title}";

            _chapterFile.SceneName = "One.Piece.V01C01.xvid-LOL";
            _chapterFile.RelativePath = "One Piece - V01C01 - Test";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.V01C01.xvid-LOL");
        }

        [Test]
        public void should_allow_period_between_volume_and_chapter()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}.C{chapter:00}.{Chapter.Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One.Piece.V01.C01.Romance.Dawn");
        }

        [Test]
        public void should_allow_space_between_volume_and_chapter()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00} C{chapter:00} - {Chapter Title}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One Piece - V01 C01 - Romance Dawn");
        }

        [Test]
        public void should_replace_quality_proper_with_v2_for_sequential_v2()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "{Quality Proper}";

            GivenProper();

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("v2");
        }

        [Test]
        public void should_not_include_quality_proper_when_release_is_not_a_proper()
        {
            _namingConfig.HierarchicalChapterFormat = "{Quality Title} {Quality Proper}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("HDTV-720p");
        }

        [Test]
        public void should_wrap_proper_in_square_brackets()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} [{Quality Title}] {[Quality Proper]}";

            GivenProper();

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One Piece - V01C01 [HDTV-720p] [Proper]");
        }

        [Test]
        public void should_not_wrap_proper_in_square_brackets_when_not_a_proper()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} [{Quality Title}] {[Quality Proper]}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One Piece - V01C01 [HDTV-720p]");
        }

        [Test]
        public void should_replace_quality_full_with_quality_title_only_when_not_a_proper()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} [{Quality Full}]";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One Piece - V01C01 [HDTV-720p]");
        }

        [Test]
        public void should_replace_quality_full_with_quality_title_and_proper_only_when_a_proper()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} [{Quality Full}]";

            GivenProper();

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One Piece - V01C01 [HDTV-720p Proper]");
        }

        [Test]
        public void should_replace_quality_full_with_quality_title_and_real_when_a_real()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} [{Quality Full}]";
            GivenReal();

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One Piece - V01C01 [HDTV-720p REAL]");
        }

        [TestCase(' ')]
        [TestCase('-')]
        [TestCase('.')]
        [TestCase('_')]
        public void should_trim_extra_separators_from_end_when_quality_proper_is_not_included(char separator)
        {
            _namingConfig.HierarchicalChapterFormat = string.Format("{{Quality{0}Title}}{0}{{Quality{0}Proper}}", separator);

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("HDTV-720p");
        }

        [TestCase(' ')]
        [TestCase('-')]
        [TestCase('.')]
        [TestCase('_')]
        public void should_trim_extra_separators_from_middle_when_quality_proper_is_not_included(char separator)
        {
            _namingConfig.HierarchicalChapterFormat = string.Format("{{Quality{0}Title}}{0}{{Quality{0}Proper}}{0}{{Chapter{0}Title}}", separator);

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(string.Format("HDTV-720p{0}Romance{0}Dawn", separator));
        }

        [Test]
        public void should_not_require_a_separator_between_tokens()
        {
            _series.Ordering = Order.Sequential;
            _namingConfig.SequentialChapterFormat = "[{Release Group}]{Series.CleanTitle}.{absolute:000}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("[SonarrTest]One.Piece.001");
        }

        [Test]
        public void should_be_able_to_use_original_filename_only()
        {
            _series.Title = "One Piece";
            _namingConfig.HierarchicalChapterFormat = "{Original Filename}";

            _chapterFile.SceneName = "One.Piece.V01C01.xvid-LOL";
            _chapterFile.RelativePath = "One Piece - V01C01 - Test";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("One Piece - V01C01 - Test");
        }

        [Test]
        public void should_use_Sonarr_as_release_group_when_not_available()
        {
            _chapterFile.ReleaseGroup = null;
            _namingConfig.HierarchicalChapterFormat = "{Release Group}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("Sonarr");
        }

        [TestCase("{Chapter Title}{-Release Group}", "Romance Dawn")]
        [TestCase("{Chapter Title}{ Release Group}", "Romance Dawn")]
        [TestCase("{Chapter Title}{ [Release Group]}", "Romance Dawn")]
        public void should_not_use_Sonarr_as_release_group_if_pattern_has_separator(string pattern, string expectedFileName)
        {
            _chapterFile.ReleaseGroup = null;
            _namingConfig.HierarchicalChapterFormat = pattern;

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(expectedFileName);
        }

        [TestCase("0SEC")]
        [TestCase("2HD")]
        [TestCase("IMMERSE")]
        public void should_use_existing_casing_for_release_group(string releaseGroup)
        {
            _chapterFile.ReleaseGroup = releaseGroup;
            _namingConfig.HierarchicalChapterFormat = "{Release Group}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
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

                _chapterFile.ReleaseGroup = null;

                GivenMediaInfoModel(audioLanguages: "eng/deu");

                _namingConfig.HierarchicalChapterFormat = "{MediaInfo AudioLanguages}";

                Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                       .Should().Be("[EN+DE]");
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = oldCulture;
            }
        }

        [TestCase("eng", "")]
        [TestCase("eng/deu", "[EN+DE]")]
        public void should_format_audio_languages(string audioLanguages, string expected)
        {
            _chapterFile.ReleaseGroup = null;

            GivenMediaInfoModel(audioLanguages: audioLanguages);

            _namingConfig.HierarchicalChapterFormat = "{MediaInfo AudioLanguages}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(expected);
        }

        [TestCase("eng", "[EN]")]
        [TestCase("eng/deu", "[EN+DE]")]
        public void should_format_audio_languages_all(string audioLanguages, string expected)
        {
            _chapterFile.ReleaseGroup = null;

            GivenMediaInfoModel(audioLanguages: audioLanguages);

            _namingConfig.HierarchicalChapterFormat = "{MediaInfo AudioLanguagesAll}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(expected);
        }

        [TestCase("eng/deu", "", "[EN+DE]")]
        [TestCase("eng/nld/deu", "", "[EN+NL+DE]")]
        [TestCase("eng/deu", ":DE", "[DE]")]
        [TestCase("eng/nld/deu", ":EN+NL", "[EN+NL]")]
        [TestCase("eng/nld/deu", ":NL+EN", "[NL+EN]")]
        [TestCase("eng/nld/deu", ":-NL", "[EN+DE]")]
        [TestCase("eng/nld/deu", ":DE+", "[DE+-]")]
        [TestCase("eng/nld/deu", ":DE+NO.", "[DE].")]
        [TestCase("eng/nld/deu", ":-EN-", "[NL+DE]-")]
        public void should_format_subtitle_languages_all(string subtitleLanguages, string format, string expected)
        {
            _chapterFile.ReleaseGroup = null;

            GivenMediaInfoModel(subtitles: subtitleLanguages);

            _namingConfig.HierarchicalChapterFormat = "{MediaInfo SubtitleLanguages" + format + "}End";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(expected + "End");
        }

        [TestCase(HdrFormat.None, "One.Piece.V01C01.Romance.Dawn")]
        [TestCase(HdrFormat.Hlg10, "One.Piece.V01C01.Romance.Dawn.HDR")]
        [TestCase(HdrFormat.Hdr10, "One.Piece.V01C01.Romance.Dawn.HDR")]
        public void should_include_hdr_for_mediainfo_videodynamicrange_with_valid_properties(HdrFormat hdrFormat, string expectedName)
        {
            _namingConfig.HierarchicalChapterFormat =
                "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{MediaInfo VideoDynamicRange}";

            GivenMediaInfoModel(hdrFormat: hdrFormat);

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                .Should().Be(expectedName);
        }

        [Test]
        public void should_update_media_info_if_token_configured_and_revision_is_old()
        {
            _namingConfig.HierarchicalChapterFormat =
                "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{MediaInfo VideoDynamicRange}";

            GivenMediaInfoModel(schemaRevision: 3);

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile);

            Mocker.GetMock<IUpdateComicInfo>().Verify(v => v.Update(_chapterFile, _series), Times.Once());
        }

        [Test]
        public void should_not_update_media_info_if_no_series_path_available()
        {
            _namingConfig.HierarchicalChapterFormat =
                "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{MediaInfo VideoDynamicRange}";

            GivenMediaInfoModel(schemaRevision: 3);
            _series.Path = null;

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile);

            Mocker.GetMock<IUpdateComicInfo>().Verify(v => v.Update(_chapterFile, _series), Times.Never());
        }

        [Test]
        public void should_not_update_media_info_if_token_not_configured_and_revision_is_old()
        {
            _namingConfig.HierarchicalChapterFormat =
                "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}";

            GivenMediaInfoModel(schemaRevision: 3);

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile);

            Mocker.GetMock<IUpdateComicInfo>().Verify(v => v.Update(_chapterFile, _series), Times.Never());
        }

        [Test]
        public void should_not_update_media_info_if_token_configured_and_revision_is_current()
        {
            _namingConfig.HierarchicalChapterFormat =
                "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{MediaInfo VideoDynamicRange}";

            GivenMediaInfoModel(schemaRevision: 5);

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile);

            Mocker.GetMock<IUpdateMediaInfo>().Verify(v => v.Update(_chapterFile, _series), Times.Never());
        }

        [Test]
        public void should_not_update_media_info_if_token_configured_and_revision_is_newer()
        {
            _namingConfig.HierarchicalChapterFormat =
                "{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{MediaInfo VideoDynamicRange}";

            GivenMediaInfoModel(schemaRevision: 8);

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile);

            Mocker.GetMock<IUpdateMediaInfo>().Verify(v => v.Update(_chapterFile, _series), Times.Never());
        }

        [TestCase("{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{MediaInfo VideoDynamicRange}")]
        [TestCase("{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}.{MediaInfo.VideoDynamicRange}")]
        public void should_use_updated_media_info_if_token_configured_and_revision_is_old(string standardChapterFormat)
        {
            _namingConfig.HierarchicalChapterFormat = standardChapterFormat;

            GivenMediaInfoModel(schemaRevision: 3);

            Mocker.GetMock<IUpdateMediaInfo>()
                .Setup(u => u.Update(_chapterFile, _series))
                .Callback((ChapterFile e, Series s) => e.MediaInfo = new MediaInfoModel
                {
                    VideoFormat = "AVC",
                    AudioStreams =
                    [
                        new MediaInfoAudioStreamModel
                        {
                            Format = "dts",
                            Channels = 6,
                            Language = "eng",
                        },
                    ],
                    SubtitleStreams =
                    [
                        new MediaInfoSubtitleStreamModel { Language = "eng" },
                        new MediaInfoSubtitleStreamModel { Language = "esp" },
                        new MediaInfoSubtitleStreamModel { Language = "ita" },
                    ],
                    VideoBitDepth = 10,
                    VideoColourPrimaries = "bt2020",
                    VideoTransferCharacteristics = "PQ",
                    VideoHdrFormat = HdrFormat.Pq10,
                    SchemaRevision = 5
                });

            var result = Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile);

            result.Should().EndWith("HDR");
        }

        [Test]
        public void should_replace_release_hash_with_stored_hash()
        {
            _namingConfig.HierarchicalChapterFormat = "{Release Hash}";

            _chapterFile.ReleaseHash = "ABCDEFGH";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be("ABCDEFGH");
        }

        [Test]
        public void should_replace_null_release_hash_with_empty_string()
        {
            _namingConfig.HierarchicalChapterFormat = "{Release Hash}";

            _chapterFile.ReleaseHash = null;

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                   .Should().Be(string.Empty);
        }

        [Test]
        public void should_maintain_ellipsis_in_naming_format()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series.Title}.V{volume:00}.C{chapter:00}...{Chapter.CleanTitle}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile)
                .Should().Be("One.Piece.V01.C01...Romance.Dawn");
        }

        private void GivenMediaInfoModel(string videoCodec = "h264",
                                         string audioCodec = "dts",
                                         int audioChannels = 6,
                                         int videoBitDepth = 8,
                                         HdrFormat hdrFormat = HdrFormat.None,
                                         string audioLanguages = "eng",
                                         string subtitles = "eng/spa/ita",
                                         int schemaRevision = 5)
        {
            _chapterFile.MediaInfo = new ComicMediaInfoModel
            {
                VideoFormat = videoCodec,
                AudioStreams = audioLanguages.Split('/')
                    .Select(language => new MediaInfoAudioStreamModel
                    {
                        Format = audioCodec,
                        Channels = audioChannels,
                        Language = language,
                    }).ToList(),
                SubtitleStreams = subtitles.Split('/')
                    .Select(language => new MediaInfoSubtitleStreamModel
                    {
                        Language = language
                    }).ToList(),
                VideoBitDepth = videoBitDepth,
                VideoHdrFormat = hdrFormat,
                SchemaRevision = schemaRevision
            };
        }
    }
}
