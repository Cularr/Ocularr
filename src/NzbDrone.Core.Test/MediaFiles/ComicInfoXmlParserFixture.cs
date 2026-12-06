using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicInfoXmlParserFixture : CoreTest<ComicInfoXmlParser>
    {
        [Test]
        public void should_parse_minimal_xml()
        {
            var xml = ReadAllText("Files/Comics/ComicInfo/minimal.xml");
            var result = Subject.Parse(xml);

            result.Should().NotBeNull();
            result.Series.Should().BeNull();
            result.PageCount.Should().Be(0);
        }

        [TestCase("2147483647.5")]
        [TestCase("-2147483648.5")]
        [TestCase("12.9")]
        public void should_treat_fractional_numbers_as_unknown(string value)
        {
            Subject.Parse($"<?xml version=\"1.0\"?><ComicInfo><AlternateNumber>{value}</AlternateNumber></ComicInfo>").AlternateNumber.Should().BeNull();
        }

        [Test]
        public void should_read_unset_numbers_as_null()
        {
            var result = Subject.Parse("<?xml version=\"1.0\"?><ComicInfo><Number>-1</Number><Volume>-1</Volume><Year>-1</Year><Month>-1</Month><Day>-1</Day>" +
                                       "<Count>-1</Count><AlternateCount>-1</AlternateCount><PageCount>-1</PageCount>" +
                                       "<AlternateNumber>-1</AlternateNumber><StoryArcNumber>-1</StoryArcNumber></ComicInfo>");

            result.Volume.Should().BeNull();
            result.Year.Should().BeNull();
            result.Month.Should().BeNull();
            result.Day.Should().BeNull();
            result.Count.Should().BeNull();
            result.AlternateCount.Should().BeNull();
            result.PageCount.Should().Be(0);
            result.Number.Should().Be("-1");
            result.AlternateNumber.Should().Be(-1);
            result.StoryArcNumber.Should().Be(-1);
        }

        [Test]
        public void should_treat_fractional_volume_as_unknown()
        {
            Subject.Parse("<?xml version=\"1.0\"?><ComicInfo><Volume>10.5</Volume></ComicInfo>").Volume.Should().BeNull();
        }

        [Test]
        public void should_keep_volume_zero()
        {
            Subject.Parse("<?xml version=\"1.0\"?><ComicInfo><Volume>0</Volume></ComicInfo>").Volume.Should().Be(0);
        }

        [Test]
        public void should_ignore_out_of_range_number_without_dropping_document()
        {
            var result = Subject.Parse("<?xml version=\"1.0\"?><ComicInfo><Series>Test</Series><Count>2147483648</Count><Year>2024</Year></ComicInfo>");

            result.Should().NotBeNull();
            result.Series.Should().Be("Test");
            result.Count.Should().BeNull();
            result.Year.Should().Be(2024);
        }

        [Test]
        public void should_parse_all_string_fields()
        {
            var xml = ReadAllText("Files/Comics/ComicInfo/full.xml");
            var result = Subject.Parse(xml);

            result.Series.Should().Be("The Series Title");
            result.Number.Should().Be("42");
            result.Title.Should().Be("Into the Unknown");
            result.Writer.Should().Be("Jane Smith");
            result.Penciller.Should().Be("John Doe");
            result.Inker.Should().Be("Bob Wilson");
            result.Colorist.Should().Be("Alice Green");
            result.Letterer.Should().Be("Mark Lee");
            result.CoverArtist.Should().Be("Tom Brown");
            result.Editor.Should().Be("Sara Davis");
            result.Publisher.Should().Be("Lanternfish Comics");
            result.Genre.Should().Be("Superhero, Adventure");
            result.LanguageISO.Should().Be("en");
            result.Manga.Should().Be("No");
            result.AgeRating.Should().Be("Teen");
            result.Format.Should().Be("Digital");
            result.StoryArc.Should().Be("The Dimensional Wars");
        }

        [Test]
        public void should_parse_all_numeric_fields()
        {
            var xml = ReadAllText("Files/Comics/ComicInfo/full.xml");
            var result = Subject.Parse(xml);

            result.Volume.Should().Be(3);
            result.PageCount.Should().Be(24);
            result.Year.Should().Be(2023);
            result.Month.Should().Be(7);
            result.Day.Should().Be(15);
            result.StoryArcNumber.Should().Be(2);
        }

        [Test]
        public void should_parse_community_rating()
        {
            var xml = ReadAllText("Files/Comics/ComicInfo/full.xml");
            var result = Subject.Parse(xml);

            result.CommunityRating.Should().Be(4.2m);
        }

        [Test]
        public void should_parse_fractional_chapter_number()
        {
            var xml = ReadAllText("Files/Comics/ComicInfo/fractional-number.xml");
            var result = Subject.Parse(xml);

            result.Number.Should().Be("12.5");
        }

        [Test]
        public void should_parse_black_and_white_flag()
        {
            var xml = ReadAllText("Files/Comics/ComicInfo/blackandwhite.xml");
            var result = Subject.Parse(xml);

            result.BlackAndWhite.Should().Be("Yes");
        }

        [Test]
        public void should_parse_manga_right_to_left()
        {
            var xml = ReadAllText("Files/Comics/ComicInfo/manga-rtl.xml");
            var result = Subject.Parse(xml);

            result.Should().NotBeNull();
            result.Manga.Should().Be("YesAndRightToLeft");
        }

        [Test]
        public void should_parse_pages_element()
        {
            var xml = ReadAllText("Files/Comics/ComicInfo/with-pages.xml");
            var result = Subject.Parse(xml);

            result.Should().NotBeNull();
            result.Pages.Should().NotBeNull();
            result.Pages.Should().HaveCount(3);
            result.Pages[0].Image.Should().Be(0);
            result.Pages[0].Type.Should().Be(ComicPageType.FrontCover);
            result.Pages[1].Type.Should().Be(ComicPageType.Story);
            result.Pages[2].Image.Should().Be(7);
            result.Pages[2].Type.Should().Be(ComicPageType.BackCover);
        }

        [Test]
        public void should_ignore_default_namespace()
        {
            var result = Subject.Parse("<ComicInfo xmlns=\"urn:comicinfo\"><Series>Series Title</Series><Number>1</Number><LanguageISO>fr</LanguageISO><Pages><Page Image=\"0\" Type=\"FrontCover\"/></Pages></ComicInfo>");

            result.Series.Should().Be("Series Title");
            result.Number.Should().Be("1");
            result.LanguageISO.Should().Be("fr");
            result.Pages.Should().ContainSingle(p => p.Type == ComicPageType.FrontCover);
        }

        [Test]
        public void should_keep_unknown_elements()
        {
            var result = Subject.Parse("<ComicInfo><Series>Series Title</Series><MetronId>12345</MetronId></ComicInfo>");

            result.OtherElements.Should().ContainSingle(e => e.Name == "MetronId" && e.Value == "12345");
        }

        [Test]
        public void should_return_null_for_malformed_xml()
        {
            var result = Subject.Parse("<ComicInfo><UnclosedTag>");

            ExceptionVerification.ExpectedWarns(1);
            result.Should().BeNull();
        }

        [Test]
        public void should_return_null_for_wrong_root_element()
        {
            var result = Subject.Parse("<NotComicInfo><Series>Series Title</Series></NotComicInfo>");

            result.Should().BeNull();
        }

        [Test]
        public void should_reject_dtd_injection()
        {
            const string xml = "<!DOCTYPE foo [<!ENTITY xxe SYSTEM \"file:///etc/passwd\">]><ComicInfo/>";

            var result = Subject.Parse(xml);

            ExceptionVerification.ExpectedWarns(1);
            result.Should().BeNull();
        }

        [Test]
        public void should_round_trip_through_writer()
        {
            var writer = new ComicInfoXmlWriter();
            var original = new ComicInfoModel
            {
                Series = "Series Title",
                Number = "364",
                Volume = 41,
                Writer = "Eager Lattice",
                Penciller = "Studio Fern",
                Publisher = "Sapphire Crayon",
                LanguageISO = "ja",
                PageCount = 18,
                CommunityRating = 4.9m,
                Genre = "Dark Fantasy",
                AgeRating = "Mature",
                StoryArc = "Chapter Title",
                StoryArcNumber = 5
            };

            var result = Subject.Parse(writer.Write(original));

            result.Series.Should().Be("Series Title");
            result.Number.Should().Be("364");
            result.Volume.Should().Be(41);
            result.Writer.Should().Be("Eager Lattice");
            result.Penciller.Should().Be("Studio Fern");
            result.Publisher.Should().Be("Sapphire Crayon");
            result.LanguageISO.Should().Be("ja");
            result.PageCount.Should().Be(18);
            result.CommunityRating.Should().Be(4.9m);
            result.Genre.Should().Be("Dark Fantasy");
            result.AgeRating.Should().Be("Mature");
            result.StoryArc.Should().Be("Chapter Title");
            result.StoryArcNumber.Should().Be(5);
        }
    }
}
