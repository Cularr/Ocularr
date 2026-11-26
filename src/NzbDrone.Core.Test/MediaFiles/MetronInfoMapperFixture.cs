using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MetronInfoMapperFixture : CoreTest<MetronInfoMapper>
    {
        [TestCase("ja", "ja")]
        [TestCase("jpn", "ja")]
        [TestCase("sw", "sw")]
        [TestCase("english", null)]
        [TestCase(null, null)]
        public void should_write_two_letter_series_language(string languageIso, string expected)
        {
            var result = Subject.ConvertFromComicInfo(new ComicInfoModel { Series = "Test", LanguageISO = languageIso });

            result.Series.Language.Should().Be(expected);
        }

        [TestCase("MA15+", MetronAgeRating.TeenPlus)]
        [TestCase("Mature 17+", MetronAgeRating.Mature)]
        [TestCase("Adults Only 18+", MetronAgeRating.Adult)]
        [TestCase(null, MetronAgeRating.Unknown)]
        public void should_map_comic_info_age_rating(string ageRating, MetronAgeRating expected)
        {
            var result = Subject.ConvertFromComicInfo(new ComicInfoModel { Series = "Test", AgeRating = ageRating });

            result.AgeRating.Should().Be(expected);
        }

        [TestCase("YesAndRightToLeft", "5", null)]
        [TestCase("Yes", null, 5)]
        [TestCase(null, null, 5)]
        public void should_map_volume_to_manga_volume_only_for_right_to_left(string manga, string mangaVolume, int? seriesVolume)
        {
            var result = Subject.ConvertFromComicInfo(new ComicInfoModel { Series = "Test", Volume = 5, Manga = manga });

            result.MangaVolume.Should().Be(mangaVolume);
            result.Series.Volume.Should().Be(seriesVolume);
            Subject.ConvertToComicInfo(result).Volume.Should().Be(5);
        }

        [Test]
        public void should_map_count_alternate_number_and_rating()
        {
            var result = Subject.ConvertFromComicInfo(new ComicInfoModel { Series = "Test", Count = 74, AlternateNumber = 783, CommunityRating = 4.5m });

            result.Series.IssueCount.Should().Be(74);
            result.AlternativeNumber.Should().Be("783");
            result.CommunityRating.AverageRating.Should().Be(4.5m);
        }

        [TestCase("012345678905", null, "012345678905")]
        [TestCase("9781234567897", "9781234567897", null)]
        public void should_split_gtin_into_isbn_or_upc(string gtin, string isbn, string upc)
        {
            var result = Subject.ConvertFromComicInfo(new ComicInfoModel { Series = "Test", GTIN = gtin });

            result.ISBN.Should().Be(isbn);
            result.UPC.Should().Be(upc);
        }

        [Test]
        public void should_map_v1_1_elements_back_to_comic_info()
        {
            var result = Subject.ConvertToComicInfo(new MetronInfoModel
            {
                Series = new MetronInfoSeries { Name = "Test", Language = "ja" },
                AlternativeNumber = "783",
                CommunityRating = new MetronInfoCommunityRating { AverageRating = 4.5m }
            });

            result.LanguageISO.Should().Be("ja");
            result.AlternateNumber.Should().Be(783);
            result.CommunityRating.Should().Be(4.5m);
        }

        [Test]
        public void should_keep_all_story_arcs_and_reading_direction_when_converting()
        {
            var result = Subject.ConvertToComicInfo(new MetronInfoModel
            {
                MangaVolume = "5",
                Arcs = new List<MetronInfoArc> { new() { Name = "First", Number = 1 }, new() { Name = "Second", Number = 2 } }
            });

            result.StoryArc.Should().Be("First, Second");
            result.StoryArcNumber.Should().Be(1);
            result.Manga.Should().Be("YesAndRightToLeft");
        }

        [TestCase("pt-BR", "pt-BR")]
        [TestCase("fr-CA", "fr-CA")]
        [TestCase("zh-Hant", "zh-Hant")]
        [TestCase("en_US", "en")]
        public void should_keep_bcp47_series_language(string languageIso, string expected)
        {
            var result = Subject.ConvertFromComicInfo(new ComicInfoModel { Series = "Test", LanguageISO = languageIso });

            result.Series.Language.Should().Be(expected);
        }

        [TestCase(SeriesStatusType.Ongoing, "Ongoing")]
        [TestCase(SeriesStatusType.Completed, "Completed")]
        [TestCase(SeriesStatusType.Cancelled, "Cancelled")]
        [TestCase(SeriesStatusType.Hiatus, "Hiatus")]
        [TestCase(SeriesStatusType.Unknown, null)]
        [TestCase(SeriesStatusType.Upcoming, null)]
        [TestCase(SeriesStatusType.Deleted, null)]
        public void should_map_series_status(SeriesStatusType status, string expected)
        {
            var result = Subject.ConvertFromComicInfo(new ComicInfoModel { Series = "Test" }, new Series { Status = status });

            result.Series.Status.Should().Be(expected);
        }

        [TestCase(SeriesStatusType.Completed, 1975)]
        [TestCase(SeriesStatusType.Cancelled, 1975)]
        [TestCase(SeriesStatusType.Ongoing, null)]
        [TestCase(SeriesStatusType.Hiatus, null)]
        public void should_map_series_years(SeriesStatusType status, int? endYear)
        {
            var series = new Series
            {
                Status = status,
                Year = 1969,
                FirstReleased = new DateTime(1970, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                LastReleased = new DateTime(1975, 6, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            var result = Subject.ConvertFromComicInfo(new ComicInfoModel { Series = "Test" }, series);

            result.Series.StartYear.Should().Be(1970);
            result.Series.EndYear.Should().Be(endYear);
        }

        [Test]
        public void should_fall_back_to_series_year_for_start_year()
        {
            var result = Subject.ConvertFromComicInfo(new ComicInfoModel { Series = "Test" }, new Series { Year = 1969 });

            result.Series.StartYear.Should().Be(1969);
        }

        [Test]
        public void should_map_series_summary_from_overview()
        {
            var result = Subject.ConvertFromComicInfo(new ComicInfoModel { Series = "Test", Summary = "Chapter" }, new Series { Overview = "Series" });

            result.Series.Summary.Should().Be("Series");
            result.Summary.Should().Be("Chapter");
        }

        [Test]
        public void should_not_map_series_fields_without_series()
        {
            var result = Subject.ConvertFromComicInfo(new ComicInfoModel { Series = "Test", Year = 2001 });

            result.Series.Status.Should().BeNull();
            result.Series.StartYear.Should().BeNull();
            result.Series.EndYear.Should().BeNull();
            result.Series.Summary.Should().BeNull();
        }

        [TestCase("Romance Dawn", new[] { "Romance Dawn", "They Call Him Straw Hat Luffy" }, "Romance Dawn")]
        [TestCase(null, new[] { "Love is Defense" }, "Love is Defense")]
        [TestCase(null, new[] { "Romance Dawn", "They Call Him Straw Hat Luffy" }, null)]
        public void should_read_title_from_collection_title_or_single_story(string collectionTitle, string[] stories, string expected)
        {
            var metronInfo = new MetronInfoModel
            {
                Series = new MetronInfoSeries { Name = "One Piece" },
                CollectionTitle = collectionTitle,
                Stories = stories.Select(s => new MetronInfoStory { Title = s }).ToList()
            };

            metronInfo.Title.Should().Be(expected);
            Subject.ConvertToComicInfo(metronInfo).Title.Should().Be(expected);
        }
    }
}
