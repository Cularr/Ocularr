using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MetronInfoXmlParserFixture : CoreTest<MetronInfoXmlParser>
    {
        [Test]
        public void should_parse_minimal_xml()
        {
            var xml = ReadAllText("Files/Comics/MetronInfo/minimal.xml");
            var result = Subject.Parse(xml);

            result.Should().NotBeNull();
            result.Number.Should().BeNull();
            result.PageCount.Should().Be(0);
        }

        [TestCase("12", 12)]
        [TestCase(" 12 ", 12)]
        [TestCase("12.0", 0)]
        [TestCase("12.5", 0)]
        [TestCase("2147483648", 0)]
        [TestCase("abc", 0)]
        public void should_parse_page_count_like_comicinfo(string value, int expected)
        {
            var result = Subject.Parse($"<?xml version=\"1.0\"?><MetronInfo><PageCount>{value}</PageCount></MetronInfo>");

            result.PageCount.Should().Be(expected);
        }

        [Test]
        public void should_parse_ids_with_primary_flag()
        {
            var xml = ReadAllText("Files/Comics/MetronInfo/full.xml");
            var result = Subject.Parse(xml);

            result.Ids.Should().HaveCount(2);
            result.Ids[0].Source.Should().Be(MetronInformationSource.Metron);
            result.Ids[0].Value.Should().Be("12345");
            result.Ids[0].IsPrimary.Should().BeTrue();
            result.Ids[1].Source.Should().Be(MetronInformationSource.ComicVine);
            result.Ids[1].Value.Should().Be("67890");
            result.Ids[1].IsPrimary.Should().BeFalse();
        }

        [Test]
        public void should_parse_publisher_with_imprint()
        {
            var xml = ReadAllText("Files/Comics/MetronInfo/full.xml");
            var result = Subject.Parse(xml);

            result.Publisher.Should().NotBeNull();
            result.Publisher.Name.Should().Be("Stellar Comics");
            result.Publisher.Imprint.Should().NotBeNull();
            result.Publisher.Imprint.Value.Should().Be("Cosmic Division");
        }

        [Test]
        public void should_parse_series_name_language_volume()
        {
            var xml = ReadAllText("Files/Comics/MetronInfo/full.xml");
            var result = Subject.Parse(xml);

            result.Series.Should().NotBeNull();
            result.Series.Name.Should().Be("The Amazing Adventures");
            result.Series.Language.Should().Be("en");
            result.Series.Volume.Should().Be(3);
        }

        [Test]
        public void should_parse_number_and_page_count()
        {
            var xml = ReadAllText("Files/Comics/MetronInfo/full.xml");
            var result = Subject.Parse(xml);

            result.Number.Should().Be("42");
            result.PageCount.Should().Be(24);
        }

        [Test]
        public void should_parse_summary_and_notes()
        {
            var xml = ReadAllText("Files/Comics/MetronInfo/full.xml");
            var result = Subject.Parse(xml);

            result.Summary.Should().Be("A thrilling adventure across dimensions.");
            result.Notes.Should().Be("Collected edition notes.");
        }

        [Test]
        public void should_parse_cover_date_and_store_date()
        {
            var xml = ReadAllText("Files/Comics/MetronInfo/full.xml");
            var result = Subject.Parse(xml);

            result.CoverDate.Should().Be(new DateTime(2023, 7, 1));
            result.StoreDate.Should().Be(new DateTime(2023, 6, 15));
        }

        [Test]
        public void should_parse_age_rating_enum()
        {
            var xml = ReadAllText("Files/Comics/MetronInfo/full.xml");
            var result = Subject.Parse(xml);

            result.AgeRating.Should().Be(MetronAgeRating.Teen);
        }

        [Test]
        public void should_parse_genres_and_tags()
        {
            var xml = ReadAllText("Files/Comics/MetronInfo/full.xml");
            var result = Subject.Parse(xml);

            result.Genres.Should().HaveCount(2);
            result.Genres[0].Value.Should().Be("Superhero");
            result.Genres[1].Value.Should().Be("Adventure");

            result.Tags.Should().HaveCount(2);
            result.Tags[0].Value.Should().Be("Aliens");
            result.Tags[1].Value.Should().Be("Time Travel");
        }

        [Test]
        public void should_parse_story_arcs()
        {
            var xml = ReadAllText("Files/Comics/MetronInfo/full.xml");
            var result = Subject.Parse(xml);

            result.Arcs.Should().HaveCount(1);
            result.Arcs[0].Name.Should().Be("The Dimensional Wars");
            result.Arcs[0].Number.Should().Be(2);
        }

        [Test]
        public void should_parse_credits_with_multiple_roles()
        {
            var xml = ReadAllText("Files/Comics/MetronInfo/with-credits.xml");
            var result = Subject.Parse(xml);

            result.Credits.Should().HaveCount(4);

            result.Credits[0].Creator.Value.Should().Be("Jane Smith");
            result.Credits[0].Roles.Should().HaveCount(1);
            result.Credits[0].Roles[0].Name.Should().Be("Writer");

            result.Credits[1].Creator.Value.Should().Be("John Doe");
            result.Credits[1].Roles.Should().HaveCount(2);
            result.Credits[1].Roles[0].Name.Should().Be("Penciller");
            result.Credits[1].Roles[1].Name.Should().Be("Inker");

            result.Credits[2].Creator.Value.Should().Be("Alice Green");
            result.Credits[2].Roles[0].Name.Should().Be("Colorist");

            result.Credits[3].Creator.Value.Should().Be("Mark Lee");
            result.Credits[3].Roles[0].Name.Should().Be("Letterer");
        }

        [Test]
        public void should_return_null_for_malformed_xml()
        {
            var result = Subject.Parse("<MetronInfo><UnclosedTag>");

            ExceptionVerification.ExpectedWarns(1);
            result.Should().BeNull();
        }

        [Test]
        public void should_return_null_for_wrong_root_element()
        {
            var result = Subject.Parse("<NotMetronInfo/>");

            result.Should().BeNull();
        }

        [Test]
        public void should_reject_dtd_injection()
        {
            const string xml = "<!DOCTYPE foo [<!ENTITY xxe SYSTEM \"file:///etc/passwd\">]><MetronInfo/>";

            var result = Subject.Parse(xml);

            ExceptionVerification.ExpectedWarns(1);
            result.Should().BeNull();
        }

        [Test]
        public void should_round_trip_through_writer()
        {
            var writer = new MetronInfoXmlWriter();
            var original = new MetronInfoModel
            {
                Number = "12",
                PageCount = 24,
                Summary = "Test summary",
                Series = new MetronInfoSeries { Name = "Test Series", Language = "en", Volume = 2 },
                Publisher = new MetronInfoPublisher { Name = "Test Publisher" },
                AgeRating = MetronAgeRating.Teen,
                Ids = [new MetronInfoId { Source = MetronInformationSource.Metron, Value = "99999", IsPrimary = true }],
                Genres = [new MetronInfoResource { Value = "Action" }],
                Tags = [new MetronInfoResource { Value = "Robots" }],
                Arcs = [new MetronInfoArc { Name = "Test Arc", Number = 1 }],
                Credits =
                [
                    new MetronInfoCredit
                    {
                        Creator = new MetronInfoResource { Value = "Test Writer" },
                        Roles = [new MetronInfoRole { Name = "Writer" }]
                    }
                ]
            };

            var xml = writer.Write(original);
            var result = Subject.Parse(xml);

            result.Number.Should().Be("12");
            result.PageCount.Should().Be(24);
            result.Summary.Should().Be("Test summary");
            result.Series.Name.Should().Be("Test Series");
            result.Series.Language.Should().Be("en");
            result.Series.Volume.Should().Be(2);
            result.Publisher.Name.Should().Be("Test Publisher");
            result.AgeRating.Should().Be(MetronAgeRating.Teen);
            result.Ids.Should().HaveCount(1);
            result.Genres.Should().HaveCount(1);
            result.Tags.Should().HaveCount(1);
            result.Arcs.Should().HaveCount(1);
            result.Credits.Should().HaveCount(1);
        }

        [Test]
        public void should_parse_alternative_number_and_community_rating()
        {
            var xml = "<MetronInfo><Series><Name>Captain</Name></Series><Number>13</Number><AlternativeNumber>783</AlternativeNumber>" +
                      "<CommunityRating><AverageRating>4.5</AverageRating><RatingCount>1250</RatingCount></CommunityRating></MetronInfo>";

            var result = Subject.Parse(xml);

            result.Number.Should().Be("13");
            result.AlternativeNumber.Should().Be("783");
            result.CommunityRating.AverageRating.Should().Be(4.5m);
            result.CommunityRating.RatingCount.Should().Be(1250);
        }

        [Test]
        public void should_ignore_community_rating_outside_range()
        {
            var xml = "<MetronInfo><Series><Name>Captain</Name></Series><CommunityRating><AverageRating>7</AverageRating></CommunityRating></MetronInfo>";

            var result = Subject.Parse(xml);

            result.CommunityRating.Should().BeNull();
        }

        private const string SampleSeries = @"<Series id=""65478"" lang=""en"">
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

        [Test]
        public void should_parse_v1_2_series()
        {
            var result = Subject.Parse($"<MetronInfo>{SampleSeries}</MetronInfo>");

            result.Series.Language.Should().Be("en");
            result.Series.StartYear.Should().Be(1970);
            result.Series.EndYear.Should().Be(1975);
            result.Series.Status.Should().Be("Completed");
            result.Series.IssueCount.Should().Be(60);
            result.Series.VolumeCount.Should().Be(3);
            result.Series.Summary.Should().Be("The World's Greatest Super-Heroes unite to protect the Earth from threats too large for any single hero.");
            result.Series.AlternativeNames[1].Language.Should().Be("de");
        }

        [Test]
        public void should_keep_bcp47_language_tags()
        {
            var result = Subject.Parse("<MetronInfo><Series lang=\"pt-BR\"><Name>X</Name><AlternativeNames><AlternativeName lang=\"zh-Hant\">Y</AlternativeName></AlternativeNames></Series></MetronInfo>");

            result.Series.Language.Should().Be("pt-BR");
            result.Series.AlternativeNames[0].Language.Should().Be("zh-Hant");
        }

        [TestCase("1975", 1975)]
        [TestCase("1975Z", 1975)]
        [TestCase("1975+05:00", 1975)]
        public void should_parse_end_year_with_time_zone(string value, int expected)
        {
            Subject.Parse($"<MetronInfo><Series><Name>X</Name><EndYear>{value}</EndYear></Series></MetronInfo>").Series.EndYear.Should().Be(expected);
        }

        [TestCase("ongoing")]
        [TestCase("Unknown")]
        [TestCase("Ended")]
        public void should_ignore_invalid_series_status(string status)
        {
            Subject.Parse($"<MetronInfo><Series><Name>X</Name><Status>{status}</Status></Series></MetronInfo>").Series.Status.Should().BeNull();
        }
    }
}
