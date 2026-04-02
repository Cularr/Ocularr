using System.Collections.Generic;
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
            var xml = Subject.Write(new ComicInfoModel { Series = "One Piece", Number = "100" });

            xml.Should().Contain("<Series>One Piece</Series>");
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
            var xml = Subject.Write(new ComicInfoModel { Series = "Naruto", Publisher = null });

            xml.Should().NotContain("<Publisher");
        }

        [Test]
        public void should_omit_empty_string_fields()
        {
            var xml = Subject.Write(new ComicInfoModel { Series = "Naruto", Publisher = "" });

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
    }
}
