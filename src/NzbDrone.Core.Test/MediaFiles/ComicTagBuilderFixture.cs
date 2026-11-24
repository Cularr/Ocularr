using System;
using System.Collections.Generic;
using System.Globalization;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagBuilderFixture : ComicTagFixtureBase<ComicTagBuilder>
    {
        [TestCase("2002-05-14", "2002-05-14", 2002, 5, 14)]
        [TestCase("2002-05", "2002-05-31", 2002, 5, null)]
        [TestCase("2002", "2002-12-31", 2002, null, null)]
        public void should_only_write_known_release_date_parts(string releaseDate, string releaseDateUtc, int? year, int? month, int? day)
        {
            _file.Series.Value.Year = 1998;
            _file.Works.Value[0].ReleaseDate = releaseDate;
            _file.Works.Value[0].ReleaseDateUtc = DateTime.ParseExact(releaseDateUtc, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

            var result = BuildComicInfo(_file);

            result.Year.Should().Be(year);
            result.Month.Should().Be(month);
            result.Day.Should().Be(day);
        }

        [Test]
        public void should_write_translated_file_language_instead_of_series_original_language()
        {
            var result = BuildComicInfo(_file);

            result.LanguageISO.Should().Be("en");
            _file.Series.Value.OriginalLanguage.Should().Be(Language.Japanese);
        }

        [Test]
        public void should_use_file_language_when_embedded_language_is_missing()
        {
            _file.MediaInfo.LanguageISO = null;

            var result = BuildComicInfo(_file);

            result.LanguageISO.Should().Be("en");
        }

        [Test]
        public void should_preserve_embedded_language_when_file_language_is_unknown()
        {
            _file.Languages = new List<Language> { Language.Unknown };

            var result = BuildComicInfo(_file);

            result.LanguageISO.Should().Be("en");
        }

        [Test]
        public void should_write_japanese_for_a_japanese_file()
        {
            _file.Languages = new List<Language> { Language.Japanese };
            _file.MediaInfo.LanguageISO = "ja";

            var result = BuildComicInfo(_file);

            result.LanguageISO.Should().Be("ja");
        }

        [Test]
        public void should_write_edition_chapter_total_as_count_for_completed_series()
        {
            _file.Works.Value[0].Kind = WorkKind.Chapter;

            GivenEditionWorks(SeriesStatusType.Completed,
                new Work { Id = 1, Kind = WorkKind.Chapter },
                new Work { Id = 2, Kind = WorkKind.Chapter },
                new Work { Id = 3, Kind = WorkKind.Chapter, CountType = WorkCountType.Extra },
                new Work { Id = 4, Kind = WorkKind.Chapter, InEdition = false },
                new Work { Id = 5, Kind = WorkKind.Volume });

            BuildComicInfo(_file).Count.Should().Be(2);
        }

        [Test]
        public void should_write_edition_volume_total_as_count_for_volume_file()
        {
            _file.Works.Value[0].Kind = WorkKind.Volume;

            GivenEditionWorks(SeriesStatusType.Cancelled,
                new Work { Id = 1, Kind = WorkKind.Chapter },
                new Work { Id = 5, Kind = WorkKind.Volume },
                new Work { Id = 6, Kind = WorkKind.Volume, InEdition = false });

            BuildComicInfo(_file).Count.Should().Be(1);
        }

        [Test]
        public void should_not_write_count_for_ongoing_series()
        {
            _file.Works.Value[0].Kind = WorkKind.Chapter;

            GivenEditionWorks(SeriesStatusType.Ongoing, new Work { Id = 1, Kind = WorkKind.Chapter });

            BuildComicInfo(_file).Count.Should().BeNull();
        }

        [Test]
        public void should_use_edition_language_when_file_language_is_unknown()
        {
            GivenEditions(new WorkCollection { Id = 5, Language = "de" });

            BuildComicInfo(_file).LanguageISO.Should().Be("de");
        }

        [Test]
        public void should_prefer_selected_edition_language()
        {
            GivenEditions(new WorkCollection { Id = 5, Language = "de" }, new WorkCollection { Id = 6, Language = "fr" });
            _file.Series.Value.SelectedCollectionId = 6;

            BuildComicInfo(_file).LanguageISO.Should().Be("fr");
        }

        [Test]
        public void should_fall_back_to_series_language_without_edition_language()
        {
            GivenEditions(new WorkCollection { Id = 5 });

            BuildComicInfo(_file).LanguageISO.Should().Be("ja");
        }

        [Test]
        public void should_tag_volume_file_with_volume_and_fallback_title()
        {
            _file.Works = new List<Work> { new Work { Kind = WorkKind.Volume, Number = 5 } };
            _file.VolumeNumber = 5;

            var result = BuildComicInfo(_file);

            result.Volume.Should().Be(5);
            result.Number.Should().BeNull();
            result.Title.Should().Be("Volume 5");
        }

        [Test]
        public void should_tag_untitled_chapter_with_fallback_title()
        {
            _file.Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 7.5m } };

            var result = BuildComicInfo(_file);

            result.Number.Should().Be("7.5");
            result.Title.Should().Be("Chapter 7.5");
        }

        [Test]
        public void should_write_split_part_into_chapter_number()
        {
            _file.Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 5 } };
            _file.IsSplitPart = true;
            _file.SplitPart = 2;
            _file.SplitTotal = 3;

            var result = BuildComicInfo(_file);

            result.Number.Should().Be("5.2");
            result.Title.Should().Be("Chapter 5 (Part 2 of 3)");
        }

        [Test]
        public void should_not_write_empty_split_total()
        {
            _file.Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 5 } };
            _file.IsSplitPart = true;
            _file.SplitPart = 2;

            var result = BuildComicInfo(_file);

            result.Number.Should().Be("5.2");
            result.Title.Should().Be("Chapter 5 (Part 2)");
        }

        [Test]
        public void should_not_write_publisher_when_language_is_unknown()
        {
            _file.Series.Value.OriginalLanguage = Language.Unknown;
            _file.Series.Value.Publishers = new List<SeriesPublisher> { new SeriesPublisher { Name = "Shueisha", Type = PublisherType.Original } };
            _file.Languages = new List<Language>();

            BuildComicInfo(_file).Publisher.Should().BeNull();
        }

        [TestCase("English", "VIZ Media")]
        [TestCase("Japanese", "Shueisha")]
        [TestCase("Spanish", null)]
        public void should_write_publisher_of_the_file_language(string language, string expected)
        {
            _file.Series.Value.Publishers = new List<SeriesPublisher>
            {
                new SeriesPublisher { Name = "Devir", Type = PublisherType.Other },
                new SeriesPublisher { Name = "Shueisha", Type = PublisherType.Original },
                new SeriesPublisher { Name = "VIZ Media", Type = PublisherType.English }
            };
            _file.Languages = new List<Language> { language == "English" ? Language.English : language == "Japanese" ? Language.Japanese : Language.Spanish };

            BuildComicInfo(_file).Publisher.Should().Be(expected);
        }

        [TestCase("Japanese", false, "YesAndRightToLeft")]
        [TestCase("Japanese", true, null)]
        [TestCase("Korean", false, null)]
        public void should_default_japanese_series_to_right_to_left(string language, bool webtoon, string expected)
        {
            _file.Series.Value.OriginalLanguage = language == "Japanese" ? Language.Japanese : Language.Korean;
            _file.MediaInfo = new ComicMediaInfoModel { IsWebtoon = webtoon };

            BuildComicInfo(_file).Manga.Should().Be(expected);
        }
    }
}
