using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateComicInfoFixture : CoreTest<AggregateComicInfo>
    {
        private LocalWork _localWork;
        private ComicMediaInfoModel _mediaInfo;

        [SetUp]
        public void Setup()
        {
            _mediaInfo = new ComicMediaInfoModel
            {
                Series = "Test Series",
                Title = "Chapter Title",
                Volume = 3,
                Number = "42",
                LanguageISO = "ja"
            };

            _localWork = new LocalWork
            {
                Path = "/media/test.cbz",
                MediaInfo = _mediaInfo
            };
        }

        [Test]
        public void should_run_before_chapter_matching()
        {
            Subject.Order.Should().BeLessThan(new AggregateChapters(null, null, null).Order);
        }

        [Test]
        public void should_return_local_chapter_unchanged_when_media_info_is_null()
        {
            _localWork.MediaInfo = null;

            var result = Subject.Aggregate(_localWork, null);

            result.FileChapterInfo.Should().BeNull();
        }

        [Test]
        public void should_return_same_local_chapter_instance()
        {
            var result = Subject.Aggregate(_localWork, null);

            result.Should().BeSameAs(_localWork);
        }

        [Test]
        public void should_set_series_title_from_media_info_series()
        {
            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.SeriesTitle.Should().Be("Test Series");
        }

        [Test]
        public void should_fall_back_to_media_info_title_when_series_is_null()
        {
            _mediaInfo.Series = null;

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.SeriesTitle.Should().Be("Chapter Title");
        }

        [Test]
        public void should_not_overwrite_existing_series_title()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { SeriesTitle = "Existing Title" };

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.SeriesTitle.Should().Be("Existing Title");
        }

        [Test]
        public void should_create_file_chapter_info_when_null()
        {
            _localWork.FileChapterInfo = null;

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.Should().NotBeNull();
        }

        [Test]
        public void should_not_create_file_chapter_info_without_numbers()
        {
            _localWork.FileChapterInfo = null;
            _mediaInfo.Volume = null;
            _mediaInfo.Number = null;

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.Should().BeNull();
        }

        [Test]
        public void should_set_volume_number_from_media_info()
        {
            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.VolumeNumbers.Should().Equal(3);
        }

        [Test]
        public void should_not_overwrite_non_zero_volume_number()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { VolumeNumbers = [5] };

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.VolumeNumbers.Should().Equal(5);
        }

        [Test]
        public void should_not_set_volume_number_when_media_info_volume_is_zero()
        {
            _mediaInfo.Volume = 0;

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.VolumeNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_not_set_volume_number_when_media_info_volume_is_null()
        {
            _mediaInfo.Volume = null;

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.VolumeNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_set_chapter_number_from_integer_media_info_number()
        {
            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().Equal(42);
        }

        [Test]
        public void should_not_overwrite_existing_chapter_numbers()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { ChapterNumbers = [10] };

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().Equal(10);
        }

        [Test]
        public void should_not_add_chapter_number_next_to_absolute_numbers()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { AbsoluteChapterNumbers = [12] };

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().BeEmpty();
            _localWork.FileChapterInfo.AbsoluteChapterNumbers.Should().Equal(12);
        }

        [Test]
        public void should_ignore_null_media_info_number()
        {
            _mediaInfo.Number = null;

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().BeNullOrEmpty();
        }

        [Test]
        public void should_ignore_empty_media_info_number()
        {
            _mediaInfo.Number = "";

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().BeNullOrEmpty();
        }

        [Test]
        public void should_ignore_unparseable_media_info_number()
        {
            _mediaInfo.Number = "abc";

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().BeNullOrEmpty();
        }

        [TestCase("1,5")]
        [TestCase("(3)")]
        public void should_ignore_number_with_thousands_separator_or_parentheses(string number)
        {
            _mediaInfo.Number = number;

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().BeNullOrEmpty();
        }

        [Test]
        public void should_keep_dot_five_number_for_extra_work()
        {
            _mediaInfo.Number = "10.5";

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().Equal(10.5m);
            _localWork.FileChapterInfo.IsChapterPart.Should().BeFalse();
            _localWork.FileChapterInfo.ChapterPart.Should().BeNull();
        }

        [Test]
        public void should_mark_chapter_part_for_fractional_number()
        {
            _mediaInfo.Number = "10.3";

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().Equal(10);
            _localWork.FileChapterInfo.IsChapterPart.Should().BeTrue();
            _localWork.FileChapterInfo.ChapterPart.Should().Be(3);
        }

        [TestCase("12.6", 12.6)]
        [TestCase("12.7", 12.7)]
        [TestCase("12.11", 12.11)]
        [TestCase("12.50", 12.5)]
        [TestCase("13½", 13.5)]
        [TestCase("½", 0.5)]
        [TestCase("¾", 0.75)]
        [TestCase("-1", -1)]
        public void should_use_other_fractions_as_chapter_number(string number, decimal chapter)
        {
            _mediaInfo.Number = number;

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().Equal(chapter);
            _localWork.FileChapterInfo.IsChapterPart.Should().BeFalse();
            _localWork.FileChapterInfo.ChapterPart.Should().BeNull();
        }

        [Test]
        public void should_not_set_series_title_when_both_series_and_title_are_null()
        {
            _mediaInfo.Series = null;
            _mediaInfo.Title = null;

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.SeriesTitle.Should().BeNullOrWhiteSpace();
        }

        [Test]
        public void should_not_set_series_title_when_both_series_and_title_are_whitespace()
        {
            _mediaInfo.Series = "  ";
            _mediaInfo.Title = "  ";

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.SeriesTitle.Should().BeNullOrWhiteSpace();
        }

        [Test]
        public void should_fall_back_to_title_when_series_is_whitespace()
        {
            _mediaInfo.Series = "  ";
            _mediaInfo.Title = "My Comic";

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.SeriesTitle.Should().Be("My Comic");
        }

        [Test]
        public void should_not_set_volume_number_when_media_info_volume_is_negative()
        {
            _mediaInfo.Volume = -1;

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.VolumeNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_not_set_special_or_chapter_part_for_whole_number()
        {
            _mediaInfo.Number = "42";

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.Special.Should().BeFalse();
            _localWork.FileChapterInfo.IsChapterPart.Should().BeFalse();
        }

        [Test]
        public void should_handle_chapter_numbers_explicitly_null()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { ChapterNumbers = null };
            _mediaInfo.Number = "10";

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().Equal(10);
        }

        [Test]
        public void should_treat_dot_zero_as_whole_number()
        {
            _mediaInfo.Number = "10.0";

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().Equal(10);
            _localWork.FileChapterInfo.Special.Should().BeFalse();
            _localWork.FileChapterInfo.IsChapterPart.Should().BeFalse();
        }

        [Test]
        public void should_preserve_existing_file_chapter_info_instance()
        {
            var existingInfo = new ParsedWorkInfo();
            _localWork.FileChapterInfo = existingInfo;

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.Should().BeSameAs(existingInfo);
        }

        [Test]
        public void should_set_chapter_part_correctly_for_dot_one()
        {
            _mediaInfo.Number = "5.1";

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.IsChapterPart.Should().BeTrue();
            _localWork.FileChapterInfo.ChapterPart.Should().Be(1);
        }

        [Test]
        public void should_not_read_embedded_number_as_chapter_of_volume_release()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { SeriesTitle = "Test Manga", VolumeNumbers = [2] };
            _mediaInfo.Number = "2";

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterNumbers.Should().BeNullOrEmpty();
            _localWork.FileChapterInfo.VolumeNumbers.Should().Equal(2);
        }

        [Test]
        public void should_read_chapter_part_total_from_written_title()
        {
            _mediaInfo.Title = "Pressure (Part 1 of 2)";
            _localWork.FileChapterInfo = new ParsedWorkInfo { ChapterNumbers = [268], IsChapterPart = true, IsDecimalChapterPart = true, ChapterPart = 1 };

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterPartTotal.Should().Be(2);
        }

        [Test]
        public void should_not_read_chapter_part_total_when_title_part_differs()
        {
            _mediaInfo.Title = "Pressure (Part 2 of 2)";
            _localWork.FileChapterInfo = new ParsedWorkInfo { ChapterNumbers = [268], IsChapterPart = true, IsDecimalChapterPart = true, ChapterPart = 1 };

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterPartTotal.Should().BeNull();
        }

        [Test]
        public void should_keep_parsed_chapter_part_total()
        {
            _mediaInfo.Title = "Pressure (Part 1 of 3)";
            _localWork.FileChapterInfo = new ParsedWorkInfo { ChapterNumbers = [268], IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2 };

            Subject.Aggregate(_localWork, null);

            _localWork.FileChapterInfo.ChapterPartTotal.Should().Be(2);
        }
    }
}
