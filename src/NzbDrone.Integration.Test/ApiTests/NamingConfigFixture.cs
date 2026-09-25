using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Integration.Test.ApiTests
{
    [TestFixture]
    public class NamingConfigFixture : IntegrationTest
    {
        [Test]
        public void should_be_able_to_get()
        {
            NamingConfig.GetSingle().Should().NotBeNull();
        }

        [Test]
        public void should_be_able_to_get_by_id()
        {
            var config = NamingConfig.GetSingle();
            NamingConfig.Get(config.Id).Should().NotBeNull();
            NamingConfig.Get(config.Id).Id.Should().Be(config.Id);
        }

        [Test]
        public void should_be_able_to_update()
        {
            var config = NamingConfig.GetSingle();
            config.RenameChapters = false;
            config.StandardChapterFormat = "{Series Title} - {volume}x{chapter:00} - {Chapter Title}";
            config.DailyChapterFormat = "{Series Title} - {Air-Date} - {Chapter Title}";
            config.AnimeChapterFormat = "{Series Title} - {volume}x{chapter:00} - {Chapter Title}";

            var result = NamingConfig.Put(config);
            result.RenameChapters.Should().BeFalse();
            result.StandardChapterFormat.Should().Be(config.StandardChapterFormat);
            result.DailyChapterFormat.Should().Be(config.DailyChapterFormat);
            result.AnimeChapterFormat.Should().Be(config.AnimeChapterFormat);
        }

        [Test]
        public void should_get_bad_request_if_standard_format_is_empty()
        {
            var config = NamingConfig.GetSingle();
            config.RenameChapters = true;
            config.StandardChapterFormat = "";
            config.DailyChapterFormat = "{Series Title} - {Air-Date} - {Chapter Title}";
            config.AnimeChapterFormat = "{Series Title} - {volume}x{chapter:00} - {Chapter Title}";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_get_bad_request_if_standard_format_doesnt_contain_volume_and_chapter()
        {
            var config = NamingConfig.GetSingle();
            config.RenameChapters = true;
            config.StandardChapterFormat = "{volume}";
            config.DailyChapterFormat = "{Series Title} - {Air-Date} - {Chapter Title}";
            config.AnimeChapterFormat = "{Series Title} - {volume}x{chapter:00} - {Chapter Title}";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_get_bad_request_if_daily_format_doesnt_contain_volume_and_chapter_or_release_date()
        {
            var config = NamingConfig.GetSingle();
            config.RenameChapters = true;
            config.StandardChapterFormat = "{Series Title} - {volume}x{chapter:00} - {Chapter Title}";
            config.DailyChapterFormat = "{Series Title} - {volume} - {Chapter Title}";
            config.AnimeChapterFormat = "{Series Title} - {volume}x{chapter:00} - {Chapter Title}";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_get_bad_request_if_anime_format_doesnt_contain_volume_and_chapter_or_absolute()
        {
            var config = NamingConfig.GetSingle();
            config.RenameChapters = false;
            config.StandardChapterFormat = "{Series Title} - {volume}x{chapter:00} - {Chapter Title}";
            config.DailyChapterFormat = "{Series Title} - {Air-Date} - {Chapter Title}";
            config.AnimeChapterFormat = "{Series Title} - {volume} - {Chapter Title}";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_not_require_format_when_rename_chapters_is_false()
        {
            var config = NamingConfig.GetSingle();
            config.RenameChapters = false;
            config.StandardChapterFormat = "";
            config.DailyChapterFormat = "";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_require_format_when_rename_chapters_is_true()
        {
            var config = NamingConfig.GetSingle();
            config.RenameChapters = true;
            config.StandardChapterFormat = "";
            config.DailyChapterFormat = "";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_get_bad_request_if_series_folder_format_does_not_contain_series_title()
        {
            var config = NamingConfig.GetSingle();
            config.RenameChapters = true;
            config.SeriesFolderFormat = "This and That";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }
    }
}
