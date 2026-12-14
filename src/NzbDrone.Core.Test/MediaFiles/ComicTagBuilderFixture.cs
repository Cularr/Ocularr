using System;
using System.Collections.Generic;
using System.Globalization;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagBuilderFixture : ComicTagFixtureBase<ComicTagBuilder>
    {
        [TestCase(8.6, 120, 4.3)]
        [TestCase(10, 3, 5.0)]
        [TestCase(7.25, 10, 3.6)]
        public void should_write_series_rating_out_of_five(decimal value, int votes, decimal expected)
        {
            _file.Series.Value.Ratings = new Ratings { Value = value, Votes = votes };

            BuildComicInfo(_file).CommunityRating.Should().Be(expected);
        }

        [Test]
        public void should_not_write_rating_without_votes()
        {
            _file.Series.Value.Ratings = new Ratings { Value = 0, Votes = 0 };

            BuildComicInfo(_file).CommunityRating.Should().BeNull();
        }

        [Test]
        public void should_write_summary_as_plain_text()
        {
            _file.Series.Value.Overview = "**Tobble** is a [mercenary](https://example.com).";

            BuildComicInfo(_file).Summary.Should().Be("Tobble is a mercenary.");
        }

        [Test]
        public void should_write_isbn_of_single_work()
        {
            _file.Works.Value[0].Isbn = "9784088725093";

            BuildComicInfo(_file).GTIN.Should().Be("9784088725093");
        }

        [Test]
        public void should_not_write_isbn_for_file_with_several_works()
        {
            _file.Works = new List<Work> { new() { Number = 1, Isbn = "9784088725093" }, new() { Number = 2, Isbn = "9784088725581" } };

            BuildComicInfo(_file).GTIN.Should().BeNull();
        }

        [Test]
        public void should_write_series_source_links()
        {
            _file.Series.Value.Id = 1;

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<ExternalLink>
                  {
                      new() { Name = "AniList", Url = "https://anilist.co/manga/1", RelationshipType = RelationshipType.Source },
                      new() { Name = "MangaBaka", Url = "https://mangabaka.org/2", RelationshipType = RelationshipType.Source },
                      new() { Name = "AniList", Url = "https://anilist.co/manga/1", RelationshipType = RelationshipType.Source },
                      new() { Name = "Sequel", Url = "https://anilist.co/manga/3", RelationshipType = RelationshipType.Sequel },
                      new() { Name = "Kitsu", ExternalId = "4", RelationshipType = RelationshipType.Source }
                  });

            BuildComicInfo(_file).Web.Should().Be("https://anilist.co/manga/1 https://mangabaka.org/2");
        }

        [Test]
        public void should_write_links_that_read_back_unchanged()
        {
            _file.Series.Value.Id = 1;

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<ExternalLink>
                  {
                      new() { Name = "Source", Url = "https://example.com/series/1,series-title", RelationshipType = RelationshipType.Source },
                      new() { Name = "Other", Url = "https://example.com/series/2 series title", RelationshipType = RelationshipType.Source }
                  });

            var comicInfo = BuildComicInfo(_file);

            comicInfo.Web.Should().Be("https://example.com/series/1%2Cseries-title https://example.com/series/2%20series%20title");
            new ComicTagMapper(new MetronInfoMapper(), new MarkdownTextConverter()).FromComicInfo(comicInfo).Links.Should().Equal("https://example.com/series/1%2Cseries-title", "https://example.com/series/2%20series%20title");
        }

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
        public void should_write_edition_chapter_total_as_count_for_partial_chapter_file()
        {
            _file.Works.Value[0].Kind = WorkKind.PartialChapter;

            GivenEditionWorks(SeriesStatusType.Completed,
                new Work { Id = 1, Kind = WorkKind.Chapter },
                new Work { Id = 2, Kind = WorkKind.Chapter },
                new Work { Id = 3, Kind = WorkKind.Chapter },
                new Work { Id = 4, Kind = WorkKind.PartialChapter },
                new Work { Id = 5, Kind = WorkKind.PartialChapter });

            BuildComicInfo(_file).Count.Should().Be(3);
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
        public void should_not_write_edition_language_when_file_language_is_unknown()
        {
            GivenEditions(new WorkCollection { Id = 5, Language = "de" });

            BuildComicInfo(_file).LanguageISO.Should().BeNull();
        }

        [Test]
        public void should_not_write_selected_edition_language_when_file_language_is_unknown()
        {
            GivenEditions(new WorkCollection { Id = 5, Language = "de" }, new WorkCollection { Id = 6, Language = "fr" });
            _file.Series.Value.SelectedCollectionId = 6;

            BuildComicInfo(_file).LanguageISO.Should().BeNull();
        }

        [Test]
        public void should_not_write_series_language_when_file_language_is_unknown()
        {
            GivenEditions(new WorkCollection { Id = 5 });

            BuildComicInfo(_file).LanguageISO.Should().BeNull();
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
        public void should_write_chapter_part_into_chapter_number()
        {
            _file.Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 5 } };
            _file.IsChapterPart = true;
            _file.ChapterPart = 2;
            _file.ChapterPartTotal = 3;

            var result = BuildComicInfo(_file);

            result.Number.Should().Be("5.2");
            result.Title.Should().Be("Chapter 5 (Part 2 of 3)");
        }

        [Test]
        public void should_not_write_empty_chapter_part_total()
        {
            _file.Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 5 } };
            _file.IsChapterPart = true;
            _file.ChapterPart = 2;

            var result = BuildComicInfo(_file);

            result.Number.Should().Be("5.2");
            result.Title.Should().Be("Chapter 5 (Part 2)");
        }

        [Test]
        public void should_not_write_publisher_when_language_is_unknown()
        {
            _file.Series.Value.OriginalLanguage = Language.Unknown;
            _file.Series.Value.Publishers = new List<SeriesPublisher> { new SeriesPublisher { Name = "Condor", Type = PublisherType.Original } };
            _file.Languages = new List<Language>();

            BuildComicInfo(_file).Publisher.Should().BeNull();
        }

        [TestCase("English", "REEDSTAMP Tent")]
        [TestCase("Japanese", "Condor")]
        [TestCase("Spanish", null)]
        public void should_write_publisher_of_the_file_language(string language, string expected)
        {
            _file.Series.Value.Publishers = new List<SeriesPublisher>
            {
                new SeriesPublisher { Name = "Purse", Type = PublisherType.Other },
                new SeriesPublisher { Name = "Condor", Type = PublisherType.Original },
                new SeriesPublisher { Name = "REEDSTAMP Tent", Type = PublisherType.English }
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
