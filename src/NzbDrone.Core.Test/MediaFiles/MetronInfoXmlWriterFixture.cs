using System;
using System.Linq;
using System.Xml.Linq;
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
                Ids = [new MetronInfoId { Source = MetronInformationSource.Metron, Value = "12345", IsPrimary = true }]
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("12345");
            xml.Should().Contain("source=\"Metron\"");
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

        [Test]
        public void should_always_write_required_series()
        {
            var xml = Subject.Write(new MetronInfoModel());

            xml.Should().Contain("<Series lang=\"und\">");
            xml.Should().Contain("<Name></Name>");
        }

        [Test]
        public void should_write_alternative_number_and_community_rating()
        {
            var model = new MetronInfoModel
            {
                AlternativeNumber = "783",
                CommunityRating = new MetronInfoCommunityRating { AverageRating = 4.5m, RatingCount = 1250 }
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("<AlternativeNumber>783</AlternativeNumber>");
            xml.Should().Contain("<AverageRating>4.5</AverageRating>");
            xml.Should().Contain("<RatingCount>1250</RatingCount>");
        }

        [Test]
        public void should_omit_values_outside_schema()
        {
            var model = new MetronInfoModel
            {
                Series = new MetronInfoSeries { Name = "Test", Language = "en_US", IssueCount = 0, VolumeCount = 0, Volume = -1, Format = "Web Comic" },
                Ids = [new MetronInfoId { Source = "Unknown Source", Value = "1" }],
                Prices = [new MetronInfoPrice { Country = "usa", Value = 1m }],
                Arcs = [new MetronInfoArc { Name = "Arc", Number = 0 }],
                CommunityRating = new MetronInfoCommunityRating { AverageRating = 6m }
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("lang=\"und\"").And.NotContain("en_US");
            xml.Should().NotContain("Format");
            xml.Should().NotContain("IssueCount");
            xml.Should().NotContain("VolumeCount");
            xml.Should().NotContain("<Volume>");
            xml.Should().NotContain("<IDS");
            xml.Should().NotContain("<Prices");
            xml.Should().NotContain("<Number>0</Number>");
            xml.Should().NotContain("CommunityRating");
        }

        [Test]
        public void should_write_single_primary()
        {
            var model = new MetronInfoModel
            {
                Ids =
                [
                    new MetronInfoId { Source = MetronInformationSource.Metron, Value = "1", IsPrimary = true },
                    new MetronInfoId { Source = MetronInformationSource.ComicVine, Value = "2", IsPrimary = true }
                ],
                Urls =
                [
                    new MetronInfoUrl { Url = "https://a", IsPrimary = true },
                    new MetronInfoUrl { Url = "https://b", IsPrimary = true }
                ]
            };

            var xml = Subject.Write(model);

            xml.Split("primary=\"true\"").Length.Should().Be(3);
        }

        [Test]
        public void should_write_unknown_role_as_other()
        {
            var model = new MetronInfoModel
            {
                Credits =
                [
                    new MetronInfoCredit
                    {
                        Creator = new MetronInfoResource { Value = "Someone" },
                        Roles = [new MetronInfoRole { Name = "Mangaka" }]
                    }
                ]
            };

            var xml = Subject.Write(model);

            xml.Should().Contain("<Role>Other</Role>");
        }

        [Test]
        public void should_drop_invalid_xml_characters()
        {
            var model = new MetronInfoModel
            {
                Stories = [new MetronInfoStory { Title = "Bad\u0008Story" }]
            };

            var xml = Subject.Write(model);

            xml.Should().Contain(">BadStory</Story>");
        }

        [Test]
        public void should_write_v1_2_series_elements_in_sample_order()
        {
            var model = new MetronInfoModel
            {
                Series = new MetronInfoSeries
                {
                    Name = "Justice League",
                    StartYear = 1970,
                    EndYear = 1975,
                    Status = "Completed",
                    IssueCount = 60,
                    VolumeCount = 3,
                    AlternativeNames = [new MetronInfoAlternativeName { Name = "Foo" }],
                    Summary = "Series summary"
                }
            };

            var series = XDocument.Parse(Subject.Write(model)).Root.Element("Series");

            series.Elements().Select(e => e.Name.LocalName).Should().Equal("Name", "StartYear", "EndYear", "Status", "IssueCount", "VolumeCount", "AlternativeNames", "Summary");
            series.Element("Summary").Value.Should().Be("Series summary");
        }

        [TestCase("en")]
        [TestCase("fil")]
        [TestCase("pt-br")]
        [TestCase("pt-BR")]
        [TestCase("zh-Hant")]
        [TestCase("sr-latn")]
        [TestCase("es-419")]
        public void should_write_valid_language_tags(string lang)
        {
            var model = new MetronInfoModel
            {
                Series = new MetronInfoSeries { Name = "X", Language = lang, AlternativeNames = [new MetronInfoAlternativeName { Name = "Y", Language = lang }] }
            };

            var series = XDocument.Parse(Subject.Write(model)).Root.Element("Series");

            series.Attribute("lang").Value.Should().Be(lang);

            if (lang != "en")
            {
                series.Element("AlternativeNames").Element("AlternativeName").Attribute("lang").Value.Should().Be(lang);
            }
        }

        [TestCase("e")]
        [TestCase("english")]
        [TestCase("en_US")]
        [TestCase("en-")]
        [TestCase("pt--br")]
        public void should_drop_invalid_language_tags(string lang)
        {
            var model = new MetronInfoModel
            {
                Series = new MetronInfoSeries { Name = "X", Language = lang, AlternativeNames = [new MetronInfoAlternativeName { Name = "Y", Language = lang }] }
            };

            var series = XDocument.Parse(Subject.Write(model)).Root.Element("Series");

            series.Attribute("lang").Value.Should().Be("und");
            series.Element("AlternativeNames").Element("AlternativeName").Attribute("lang").Value.Should().Be("und");
        }

        [TestCase("Ongoing", 1970, 1975, false)]
        [TestCase("Completed", 1976, 1975, false)]
        [TestCase("Completed", 1975, 1975, true)]
        [TestCase("Cancelled", null, 1975, true)]
        [TestCase(null, 1970, 1975, true)]
        public void should_only_write_valid_end_year(string status, int? startYear, int endYear, bool written)
        {
            var model = new MetronInfoModel
            {
                Series = new MetronInfoSeries { Name = "X", Status = status, StartYear = startYear, EndYear = endYear }
            };

            var series = XDocument.Parse(Subject.Write(model)).Root.Element("Series");

            (series.Element("EndYear") != null).Should().Be(written);
        }

        [TestCase("ongoing")]
        [TestCase("Unknown")]
        public void should_not_write_invalid_series_status(string status)
        {
            var model = new MetronInfoModel
            {
                Series = new MetronInfoSeries { Name = "X", Status = status }
            };

            XDocument.Parse(Subject.Write(model)).Root.Element("Series").Element("Status").Should().BeNull();
        }

        [Test]
        public void should_round_trip_sample_series()
        {
            const string series = @"<Series id=""65478"" lang=""en"">
    <Name>Justice League</Name>
    <SortName>Justice League</SortName>
    <Volume>2</Volume>
    <Format>Single Issue</Format>
    <StartYear>1970</StartYear>
    <EndYear>1975</EndYear>
    <Status>Completed</Status>
    <IssueCount>60</IssueCount>
    <VolumeCount>3</VolumeCount>
    <AlternativeNames>
      <AlternativeName id=""1234"">Foo</AlternativeName>
      <AlternativeName lang=""de"">Hüsker Dü</AlternativeName>
    </AlternativeNames>
    <Summary>The World's Greatest Super-Heroes unite to protect the Earth from threats too large for any single hero.</Summary>
  </Series>";

            var model = new MetronInfoXmlParser(TestLogger).Parse($"<MetronInfo>{series}</MetronInfo>");

            var written = XDocument.Parse(Subject.Write(model)).Root.Element("Series");

            XNode.DeepEquals(written, XElement.Parse(series)).Should().BeTrue();
        }
    }
}
