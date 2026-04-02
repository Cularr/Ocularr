using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MetronInfoXmlWriterFixture : CoreTest<MetronInfoXmlWriter>
    {
        [Test]
        public void should_include_xml_declaration()
        {
            var xml = Subject.Write(new MetronInfoModel());

            xml.Should().StartWith("<?xml");
        }

        [Test]
        public void should_include_schema_reference()
        {
            var xml = Subject.Write(new MetronInfoModel());

            xml.Should().Contain("MetronInfo.xsd");
        }

        [Test]
        public void should_write_series_with_language_and_volume()
        {
            var model = new MetronInfoModel
            {
                Series = new MetronInfoSeries { Name = "Test Series", Language = "en", Volume = 2 }
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("Test Series");
            xml.Should().Contain("lang=\"en\""); // Or.Contain("lang='en'");
            xml.Should().Contain("<Volume>2</Volume>");
        }

        [Test]
        public void should_write_ids_with_primary_flag()
        {
            var model = new MetronInfoModel
            {
                Ids = [new MetronInfoId { Source = "metron", Value = "12345", IsPrimary = true }]
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("12345");
            xml.Should().Contain("metron");
            xml.Should().Contain("primary=\"true\""); // Or.Contain("primary='true'");
        }

        [Test]
        public void should_write_publisher_with_imprint()
        {
            var model = new MetronInfoModel
            {
                Publisher = new MetronInfoPublisher
                {
                    Name = "Test Publisher",
                    Imprint = new MetronInfoResource { Value = "Test Imprint" }
                }
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("<Name>Test Publisher</Name>");
            xml.Should().Contain("Test Imprint");
        }

        [Test]
        public void should_write_number_and_page_count()
        {
            var model = new MetronInfoModel { Number = "5", PageCount = 192 };

            var xml = Subject.Write(model);

            xml.Should().Contain("<Number>5</Number>");
            xml.Should().Contain("<PageCount>192</PageCount>");
        }

        [Test]
        public void should_omit_page_count_when_zero()
        {
            var model = new MetronInfoModel { PageCount = 0 };

            var xml = Subject.Write(model);

            xml.Should().NotContain("<PageCount");
        }

        [Test]
        public void should_write_credits_with_roles()
        {
            var model = new MetronInfoModel
            {
                Credits =
                [
                    new MetronInfoCredit
                    {
                        Creator = new MetronInfoResource { Value = "Jane Smith" },
                        Roles = [new MetronInfoRole { Name = "Writer" }]
                    }
                ]
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("Jane Smith");
            xml.Should().Contain("Writer");
        }

        [Test]
        public void should_write_story_arcs()
        {
            var model = new MetronInfoModel
            {
                Arcs = [new MetronInfoArc { Name = "The Dimensional Wars", Number = 2 }]
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("The Dimensional Wars");
        }

        [Test]
        public void should_write_age_rating()
        {
            var model = new MetronInfoModel { AgeRating = MetronAgeRating.Teen };

            var xml = Subject.Write(model);

            xml.Should().Contain("Teen");
        }

        [Test]
        public void should_write_cover_date_formatted()
        {
            var model = new MetronInfoModel { CoverDate = new DateTime(2023, 7, 1) };

            var xml = Subject.Write(model);

            xml.Should().Contain("2023-07-01");
        }

        [Test]
        public void should_write_genres_and_tags()
        {
            var model = new MetronInfoModel
            {
                Genres = [new MetronInfoResource { Value = "Superhero" }],
                Tags = [new MetronInfoResource { Value = "Aliens" }]
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("Superhero");
            xml.Should().Contain("Aliens");
        }
    }
}
