using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicBookInfoParserFixture : CoreTest<ComicBookInfoParser>
    {
        private ComicInfoModel Parse(string fixture)
        {
            return Subject.Parse(ReadAllText("Files/Comics/ComicBookInfo/" + fixture));
        }

        [Test]
        public void should_read_comictagger_tags()
        {
            var info = Parse("comictagger-full.json");

            info.Series.Should().Be("Ocularr Test");
            info.Title.Should().Be("Tag Title");
            info.Number.Should().Be("12");
            info.Volume.Should().Be(2);
            info.Publisher.Should().Be("Reedstamp");
            info.Year.Should().Be(2021);
            info.Month.Should().Be(3);
            info.Count.Should().Be(24);
            info.Genre.Should().Be("Action, Drama");
            info.LanguageISO.Should().Be("ja");
            info.Summary.Should().Be("Line one.");
            info.CommunityRating.Should().Be(4);
            info.Writer.Should().Be("Teal Theater");
            info.Penciller.Should().Be("Barn Coral");
            info.Inker.Should().Be("Barn Coral");
            info.Colorist.Should().Be("Rapid Wren");
            info.Letterer.Should().Be("Barn Coral");
            info.CoverArtist.Should().Be("Barn Coral");
            info.Editor.Should().Be("Heron Hawk");
            info.Translator.Should().Be("Jane Doe");
        }

        [Test]
        public void should_read_comicbox_tags()
        {
            var info = Parse("comicbox-full.json");

            info.Series.Should().Be("Ocularr Test");
            info.Number.Should().Be("12");
            info.Volume.Should().Be(2);
            info.Year.Should().Be(2021);
            info.Month.Should().Be(3);
            info.Day.Should().Be(9);
            info.Genre.Should().Be("Action, Drama");
            info.Tags.Should().Be("Hero, Rival");
            info.LanguageISO.Should().Be("ja");
            info.PageCount.Should().Be(3);
            info.Colorist.Should().Be("Rapid Wren");
            info.CoverArtist.Should().Be("Barn Coral");
            info.Penciller.Should().Be("Barn Coral");
        }

        [TestCase("comictagger-minimal.json")]
        [TestCase("comicbox-minimal.json")]
        public void should_read_series_only_tags(string fixture)
        {
            var info = Parse(fixture);

            info.Series.Should().Be("Minimal Series");
            info.Number.Should().BeNull();
            info.Writer.Should().BeNull();
        }

        [TestCase("comictagger-unicode.json")]
        [TestCase("comicbox-unicode.json")]
        public void should_read_unicode_tags(string fixture)
        {
            var info = Parse(fixture);

            info.Series.Should().Be("シリーズタイトル");
            info.Title.Should().Be("Café – Δ");
            info.Number.Should().Be("1");
        }

        [Test]
        public void should_treat_fractional_volume_as_unknown()
        {
            Subject.Parse(@"{ ""ComicBookInfo/1.0"": { ""series"": ""Series Title"", ""volume"": 10.5 } }").Volume.Should().BeNull();
        }

        [Test]
        public void should_keep_fractional_issue_as_text()
        {
            Parse("comictagger-fractional.json").Number.Should().Be("1.5");
        }

        [Test]
        public void should_read_original_example()
        {
            var info = Parse("original-example.json");

            info.Series.Should().Be("Series Title");
            info.Number.Should().Be("1");
            info.Year.Should().Be(1986);
            info.Month.Should().Be(9);
            info.Count.Should().Be(12);
            info.LanguageISO.Should().Be("en");
            info.Writer.Should().Be("Teal Theater");
            info.Penciller.Should().Be("Barn Coral");
            info.Inker.Should().Be("Barn Coral");
            info.Colorist.Should().Be("Rapid Coral");
            info.Editor.Should().Be("Heron Hawk, Puffin Clock");
            info.Tags.Should().Be("Twigbinder, Wickerwarden, Basket Herald");
        }

        [Test]
        public void should_not_read_invalid_original_example()
        {
            Parse("original-example-invalid.json").Should().BeNull();
        }

        [TestCase("")]
        [TestCase("Scanned by Example Group")]
        [TestCase("{\"appID\": \"Other/1.0\"}")]
        [TestCase("[1, 2]")]
        [TestCase("{\"ComicBookInfo/1.0\": \"not an object\"}")]
        public void should_not_read_other_comments(string comment)
        {
            Subject.Parse(comment).Should().BeNull();
        }

        [Test]
        public void should_read_numbers_written_as_text()
        {
            var info = Subject.Parse("{\"ComicBookInfo/1.0\": {\"series\": \"Series Title\", \"issue\": 7, \"volume\": \"3\", \"publicationYear\": \"2012\", \"numberOfIssues\": null}}");

            info.Number.Should().Be("7");
            info.Volume.Should().Be(3);
            info.Year.Should().Be(2012);
            info.Count.Should().BeNull();
        }

        [Test]
        public void should_drop_unknown_language_and_rating_out_of_range()
        {
            var info = Subject.Parse("{\"ComicBookInfo/1.0\": {\"series\": \"Series Title\", \"language\": \"Marshlandic\", \"rating\": 10}}");

            info.LanguageISO.Should().BeNull();
            info.CommunityRating.Should().BeNull();
        }

        [TestCase("Modern Greek (1453-)", "el")]
        [TestCase("Norwegian Bokmål", "nb")]
        [TestCase("Malay (macrolanguage)", "ms")]
        [TestCase("Japanese", "ja")]
        public void should_read_language_names_written_by_comictagger(string language, string expected)
        {
            Subject.Parse("{\"ComicBookInfo/1.0\": {\"language\": \"" + language + "\"}}").LanguageISO.Should().Be(expected);
        }

        [TestCase("Rapid Cedar, Jr.", "Rapid Cedar, Jr.")]
        [TestCase("Willow Meadow, Sr", "Willow Meadow, Sr")]
        [TestCase("Cedar, Rapid", "Rapid Cedar")]
        public void should_keep_name_suffixes(string person, string expected)
        {
            Subject.Parse("{\"ComicBookInfo/1.0\": {\"credits\": [{\"person\": \"" + person + "\", \"role\": \"Writer\"}]}}").Writer.Should().Be(expected);
        }

        [TestCase("comicbox 5.6.2", 8, 4)]
        [TestCase("comicbox 5.6.2", 7, 3.5)]
        [TestCase("ComicTagger/1.0.0", 4, 4)]
        public void should_read_rating_on_tagger_scale(string appId, int rating, decimal expected)
        {
            Subject.Parse("{\"appID\": \"" + appId + "\", \"ComicBookInfo/1.0\": {\"rating\": " + rating + "}}").CommunityRating.Should().Be(expected);
        }

        [TestCase("Plotter", "Writer")]
        [TestCase("Scripter", "Writer")]
        [TestCase("Breakdowns", "Penciller")]
        [TestCase("Finishes", "Inker")]
        [TestCase("Colourer", "Colorist")]
        [TestCase("Covers", "CoverArtist")]
        public void should_map_comictagger_role_synonyms(string role, string field)
        {
            var info = Subject.Parse("{\"ComicBookInfo/1.0\": {\"credits\": [{\"person\": \"Jane Doe\", \"role\": \"" + role + "\"}]}}");

            typeof(ComicInfoModel).GetProperty(field).GetValue(info).Should().Be("Jane Doe");
        }
    }
}
