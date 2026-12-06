using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicInfoXmlWriterFixture : CoreTest<ComicInfoXmlWriter>
    {
        [Test]
        public void should_include_xml_declaration()
        {
            var xml = Subject.Write(new ComicInfoModel { Series = "Test" });

            xml.Should().StartWith("<?xml");
        }

        [Test]
        public void should_include_schema_reference()
        {
            var xml = Subject.Write(new ComicInfoModel());

            xml.Should().Contain("ComicInfo.xsd");
        }

        [Test]
        public void should_write_series_and_number()
        {
            var xml = Subject.Write(new ComicInfoModel { Series = "Series Title", Number = "100" });

            xml.Should().Contain("<Series>Series Title</Series>");
            xml.Should().Contain("<Number>100</Number>");
        }

        [Test]
        public void should_write_all_credit_fields()
        {
            var model = new ComicInfoModel
            {
                Writer = "Jane Smith",
                Penciller = "John Doe",
                Inker = "Bob Wilson",
                Colorist = "Alice Green",
                Letterer = "Mark Lee",
                CoverArtist = "Tom Brown",
                Editor = "Sara Davis"
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("<Writer>Jane Smith</Writer>");
            xml.Should().Contain("<Penciller>John Doe</Penciller>");
            xml.Should().Contain("<Inker>Bob Wilson</Inker>");
            xml.Should().Contain("<Colorist>Alice Green</Colorist>");
            xml.Should().Contain("<Letterer>Mark Lee</Letterer>");
            xml.Should().Contain("<CoverArtist>Tom Brown</CoverArtist>");
            xml.Should().Contain("<Editor>Sara Davis</Editor>");
        }

        [Test]
        public void should_omit_null_string_fields()
        {
            var xml = Subject.Write(new ComicInfoModel { Series = "Series Title", Publisher = null });

            xml.Should().NotContain("<Publisher");
        }

        [Test]
        public void should_omit_empty_string_fields()
        {
            var xml = Subject.Write(new ComicInfoModel { Series = "Series Title", Publisher = "" });

            xml.Should().NotContain("<Publisher");
        }

        [Test]
        public void should_omit_null_nullable_integer_fields()
        {
            var xml = Subject.Write(new ComicInfoModel { Volume = null });

            xml.Should().NotContain("<Volume");
        }

        [Test]
        public void should_omit_page_count_when_zero()
        {
            var xml = Subject.Write(new ComicInfoModel { PageCount = 0 });

            xml.Should().NotContain("<PageCount");
        }

        [Test]
        public void should_write_page_count_when_nonzero()
        {
            var xml = Subject.Write(new ComicInfoModel { PageCount = 24 });

            xml.Should().Contain("<PageCount>24</PageCount>");
        }

        [Test]
        public void should_format_community_rating_to_one_decimal_place()
        {
            var xml = Subject.Write(new ComicInfoModel { CommunityRating = 4.2m });

            xml.Should().Contain("<CommunityRating>4.2</CommunityRating>");
        }

        [Test]
        public void should_write_pages_when_present()
        {
            var model = new ComicInfoModel
            {
                Pages = new List<ComicPageInfo>
                {
                    new ComicPageInfo { Image = 0, Type = ComicPageType.FrontCover },
                    new ComicPageInfo { Image = 1, Type = ComicPageType.Story }
                }
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("<Pages>");
            xml.Should().Contain("Image=\"0\"");
            xml.Should().Contain("Type=\"FrontCover\"");
            xml.Should().Contain("Image=\"1\"");
            xml.Should().Contain("Type=\"Story\"");
        }

        [Test]
        public void should_omit_pages_when_null()
        {
            var xml = Subject.Write(new ComicInfoModel { Pages = null });

            xml.Should().NotContain("<Pages");
        }

        [Test]
        public void should_write_other_elements_without_default_namespace()
        {
            var model = new ComicInfoXmlParser(TestLogger).Parse("<ComicInfo xmlns=\"urn:comicinfo\"><Series>Series Title</Series><MetronId xmlns=\"urn:comicinfo\">12345</MetronId></ComicInfo>");

            var xml = Subject.Write(model);

            xml.Should().Contain("<MetronId>12345</MetronId>");
            xml.Should().NotContain("urn:comicinfo");
        }

        [Test]
        public void should_keep_foreign_namespaces_of_other_elements()
        {
            var model = new ComicInfoXmlParser(TestLogger).Parse("<ComicInfo xmlns=\"urn:comicinfo\" xmlns:x=\"urn:vendor\"><Series>Series Title</Series><x:Title>Vendor</x:Title><Extra xmlns=\"urn:vendor\">123</Extra></ComicInfo>");

            model.Title.Should().BeNull();
            model.OtherElements.Should().HaveCount(2).And.OnlyContain(e => e.Name.NamespaceName == "urn:vendor");

            var xml = Subject.Write(model);

            xml.Should().Contain("urn:vendor");
            xml.Should().NotContain("urn:comicinfo");
        }

        [Test]
        public void should_write_elements_in_schema_order()
        {
            var model = new ComicInfoModel
            {
                Title = "Title", Series = "Series", Number = "1", Count = 10, Volume = 1,
                AlternateSeries = "Alt", AlternateNumber = 2, AlternateCount = 3,
                Summary = "Summary", Notes = "Notes", Year = 2020, Month = 1, Day = 2,
                Writer = "W", Penciller = "P", Inker = "I", Colorist = "C", Letterer = "L",
                CoverArtist = "CA", Editor = "E", Translator = "T",
                Publisher = "Pub", Imprint = "Imp", Genre = "G", Tags = "Tag", Web = "https://example.com",
                PageCount = 1, LanguageISO = "en", Format = "Digital", BlackAndWhite = "No", Manga = "Yes",
                Characters = "Ch", Teams = "Te", Locations = "Lo", MainCharacterOrTeam = "Main",
                ScanInformation = "Scan", StoryArc = "Arc", StoryArcNumber = 1, SeriesGroup = "Group",
                AgeRating = "Everyone", CommunityRating = 4.5m, Review = "Review", GTIN = "9780000000002",
                Pages = new List<ComicPageInfo> { new ComicPageInfo { Image = 0 } }
            };

            var expected = new[]
            {
                "Title", "Series", "Number", "Count", "Volume", "AlternateSeries", "AlternateNumber", "AlternateCount",
                "Summary", "Notes", "Year", "Month", "Day", "Writer", "Penciller", "Inker", "Colorist", "Letterer",
                "CoverArtist", "Editor", "Translator", "Publisher", "Imprint", "Genre", "Tags", "Web", "PageCount",
                "LanguageISO", "Format", "BlackAndWhite", "Manga", "Characters", "Teams", "Locations", "ScanInformation",
                "StoryArc", "StoryArcNumber", "SeriesGroup", "AgeRating", "Pages", "CommunityRating", "MainCharacterOrTeam",
                "Review", "GTIN"
            };

            var names = XDocument.Parse(Subject.Write(model)).Root.Elements().Select(e => e.Name.LocalName);

            names.Should().Equal(expected);
        }

        [Test]
        public void should_drop_invalid_xml_characters()
        {
            var xml = Subject.Write(new ComicInfoModel { Summary = "Bad\u0008Char", Pages = new List<ComicPageInfo> { new ComicPageInfo { Image = 0, Bookmark = "Mark\u0001" } } });

            xml.Should().Contain("<Summary>BadChar</Summary>");
            xml.Should().Contain("Bookmark=\"Mark\"");
        }

        [Test]
        public void should_keep_characters_outside_the_basic_plane()
        {
            var xml = Subject.Write(new ComicInfoModel { Series = "\U00020BB7野家 \U0001F600" });

            xml.Should().Contain("<Series>\U00020BB7野家 \U0001F600</Series>");
        }
    }
}
