using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MetronInfoMapperFixture : CoreTest<MetronInfoMapper>
    {
        [TestCase("ja", "ja")]
        [TestCase("pt-BR", "pt")]
        [TestCase("jpn", "ja")]
        [TestCase("sw", "sw")]
        [TestCase("fr-CA", "fr")]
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
    }
}
