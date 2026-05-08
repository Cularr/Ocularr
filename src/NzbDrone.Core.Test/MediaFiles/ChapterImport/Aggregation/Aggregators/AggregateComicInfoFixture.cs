using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateComicInfoFixture : CoreTest<AggregateComicInfo>
    {
        private LocalChapter _localChapter;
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

            _localChapter = new LocalChapter
            {
                Path = "/media/test.cbz",
                MediaInfo = _mediaInfo
            };
        }

        [Test]
        public void should_have_order_2()
        {
            Subject.Order.Should().Be(2);
        }

        [Test]
        public void should_return_local_chapter_unchanged_when_media_info_is_null()
        {
            _localChapter.MediaInfo = null;

            var result = Subject.Aggregate(_localChapter, null);

            result.FileChapterInfo.Should().BeNull();
        }

        [Test]
        public void should_return_same_local_chapter_instance()
        {
            var result = Subject.Aggregate(_localChapter, null);

            result.Should().BeSameAs(_localChapter);
        }

        [Test]
        public void should_set_series_title_from_media_info_series()
        {
            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.SeriesTitle.Should().Be("Test Series");
        }

        [Test]
        public void should_fall_back_to_media_info_title_when_series_is_null()
        {
            _mediaInfo.Series = null;

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.SeriesTitle.Should().Be("Chapter Title");
        }

        [Test]
        public void should_not_overwrite_existing_series_title()
        {
            _localChapter.FileChapterInfo = new ParsedChapterInfo { SeriesTitle = "Existing Title" };

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.SeriesTitle.Should().Be("Existing Title");
        }

        [Test]
        public void should_create_file_chapter_info_when_null()
        {
            _localChapter.FileChapterInfo = null;

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.Should().NotBeNull();
        }

        [Test]
        public void should_set_volume_number_from_media_info()
        {
            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.VolumeNumber.Should().Be(3);
        }

        [Test]
        public void should_not_overwrite_non_zero_volume_number()
        {
            _localChapter.FileChapterInfo = new ParsedChapterInfo { VolumeNumber = 5 };

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.VolumeNumber.Should().Be(5);
        }

        [Test]
        public void should_not_set_volume_number_when_media_info_volume_is_zero()
        {
            _mediaInfo.Volume = 0;

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.VolumeNumber.Should().BeNull();
        }

        [Test]
        public void should_not_set_volume_number_when_media_info_volume_is_null()
        {
            _mediaInfo.Volume = null;

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.VolumeNumber.Should().BeNull();
        }

        [Test]
        public void should_set_chapter_number_from_integer_media_info_number()
        {
            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.ChapterNumbers.Should().Equal(42);
        }

        [Test]
        public void should_not_overwrite_existing_chapter_numbers()
        {
            _localChapter.FileChapterInfo = new ParsedChapterInfo { ChapterNumbers = [10] };

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.ChapterNumbers.Should().Equal(10);
        }

        [Test]
        public void should_ignore_null_media_info_number()
        {
            _mediaInfo.Number = null;

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.ChapterNumbers.Should().BeNullOrEmpty();
        }

        [Test]
        public void should_ignore_empty_media_info_number()
        {
            _mediaInfo.Number = "";

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.ChapterNumbers.Should().BeNullOrEmpty();
        }

        [Test]
        public void should_ignore_unparseable_media_info_number()
        {
            _mediaInfo.Number = "abc";

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.ChapterNumbers.Should().BeNullOrEmpty();
        }

        [Test]
        public void should_mark_special_for_dot_five_number()
        {
            _mediaInfo.Number = "10.5";

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.ChapterNumbers.Should().Equal(10);
            _localChapter.FileChapterInfo.Special.Should().BeTrue();
            _localChapter.FileChapterInfo.IsSplitChapter.Should().BeFalse();
            _localChapter.FileChapterInfo.SplitPart.Should().BeNull();
        }

        [Test]
        public void should_mark_split_chapter_for_fractional_number()
        {
            _mediaInfo.Number = "10.3";

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.ChapterNumbers.Should().Equal(10);
            _localChapter.FileChapterInfo.IsSplitChapter.Should().BeTrue();
            _localChapter.FileChapterInfo.SplitPart.Should().Be(3);
        }

        [TestCase("12.6")]
        [TestCase("12.7")]
        [TestCase("12.11")]
        public void should_not_guess_chapter_number_for_unsupported_fractional_metadata(string number)
        {
            _mediaInfo.Number = number;

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.ChapterNumbers.Should().BeEmpty();
            _localChapter.FileChapterInfo.IsSplitChapter.Should().BeFalse();
            _localChapter.FileChapterInfo.SplitPart.Should().BeNull();
        }

        [Test]
        public void should_set_language_from_media_info_iso_code_when_unknown()
        {
            _localChapter.Languages = [Language.Unknown];

            Subject.Aggregate(_localChapter, null);

            _localChapter.Languages.Should().Contain(Language.Japanese);
        }

        [Test]
        public void should_set_language_when_languages_list_is_empty()
        {
            _localChapter.Languages = [];

            Subject.Aggregate(_localChapter, null);

            _localChapter.Languages.Should().Contain(Language.Japanese);
        }

        [Test]
        public void should_not_overwrite_known_language()
        {
            _localChapter.Languages = [Language.English];

            Subject.Aggregate(_localChapter, null);

            _localChapter.Languages.Should().Equal(Language.English);
        }

        [Test]
        public void should_not_set_language_when_iso_code_is_null()
        {
            _mediaInfo.LanguageISO = null;
            _localChapter.Languages = [Language.Unknown];

            Subject.Aggregate(_localChapter, null);

            _localChapter.Languages.Should().Equal(Language.Unknown);
        }

        [Test]
        public void should_not_set_language_when_iso_code_is_unrecognised()
        {
            _mediaInfo.LanguageISO = "zzz";
            _localChapter.Languages = [Language.Unknown];

            Subject.Aggregate(_localChapter, null);

            _localChapter.Languages.Should().Equal(Language.Unknown);
        }

        [Test]
        public void should_not_set_series_title_when_both_series_and_title_are_null()
        {
            _mediaInfo.Series = null;
            _mediaInfo.Title = null;

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.SeriesTitle.Should().BeNullOrWhiteSpace();
        }

        [Test]
        public void should_not_set_series_title_when_both_series_and_title_are_whitespace()
        {
            _mediaInfo.Series = "  ";
            _mediaInfo.Title = "  ";

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.SeriesTitle.Should().BeNullOrWhiteSpace();
        }

        [Test]
        public void should_fall_back_to_title_when_series_is_whitespace()
        {
            _mediaInfo.Series = "  ";
            _mediaInfo.Title = "My Comic";

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.SeriesTitle.Should().Be("My Comic");
        }

        [Test]
        public void should_set_language_when_languages_list_is_null()
        {
            _localChapter.Languages = null;
            _mediaInfo.LanguageISO = "en";

            Subject.Aggregate(_localChapter, null);

            _localChapter.Languages.Should().Contain(Language.English);
        }

        [Test]
        public void should_not_set_volume_number_when_media_info_volume_is_negative()
        {
            _mediaInfo.Volume = -1;

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.VolumeNumber.Should().BeNull();
        }

        [Test]
        public void should_not_set_special_or_split_for_whole_number()
        {
            _mediaInfo.Number = "42";

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.Special.Should().BeFalse();
            _localChapter.FileChapterInfo.IsSplitChapter.Should().BeFalse();
        }

        [Test]
        public void should_handle_chapter_numbers_explicitly_null()
        {
            _localChapter.FileChapterInfo = new ParsedChapterInfo { ChapterNumbers = null };
            _mediaInfo.Number = "10";

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.ChapterNumbers.Should().Equal(10);
        }

        [Test]
        public void should_treat_dot_zero_as_whole_number()
        {
            _mediaInfo.Number = "10.0";

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.ChapterNumbers.Should().Equal(10);
            _localChapter.FileChapterInfo.Special.Should().BeFalse();
            _localChapter.FileChapterInfo.IsSplitChapter.Should().BeFalse();
        }

        [Test]
        public void should_preserve_existing_file_chapter_info_instance()
        {
            var existingInfo = new ParsedChapterInfo();
            _localChapter.FileChapterInfo = existingInfo;

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.Should().BeSameAs(existingInfo);
        }

        [Test]
        public void should_set_split_part_correctly_for_dot_one()
        {
            _mediaInfo.Number = "5.1";

            Subject.Aggregate(_localChapter, null);

            _localChapter.FileChapterInfo.IsSplitChapter.Should().BeTrue();
            _localChapter.FileChapterInfo.SplitPart.Should().Be(1);
        }

        [Test]
        public void should_not_set_language_when_iso_code_is_empty_string()
        {
            _mediaInfo.LanguageISO = "";
            _localChapter.Languages = [Language.Unknown];

            Subject.Aggregate(_localChapter, null);

            _localChapter.Languages.Should().Equal(Language.Unknown);
        }
    }
}
