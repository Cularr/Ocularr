using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class CoMetXmlParserFixture : CoreTest<CoMetXmlParser>
    {
        private const string Sample = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<comet xmlns:comet=""http://www.denvog.com/comet/"" xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"">
  <character>Captain Science</character>
  <character>Gordon Dane</character>
  <coverImage>CaptainScience#1_01.jpg</coverImage>
  <date>1950-12-01</date>
  <description>A long example description</description>
  <format>Comic</format>
  <genre>Science Fiction</genre>
  <identifier>CVDB145269</identifier>
  <isVersionOf>Captain Science Alternate #001</isVersionOf>
  <issue>1</issue>
  <language>en</language>
  <lastMark>4</lastMark>
  <pages>5</pages>
  <penciller>Wally Wood</penciller>
  <price>0.10</price>
  <publisher>Bell Features</publisher>
  <rating>Teen</rating>
  <readingDirection>ltr</readingDirection>
  <rights>Copyright (c) 1950 Bell Features</rights>
  <series>Captain Science</series>
  <title>The Beginning</title>
  <volume>1</volume>
  <writer>Joe Orlando</writer>
</comet>";

        [Test]
        public void should_map_sample_fields()
        {
            var model = Subject.Parse(Sample);

            model.Title.Should().Be("The Beginning");
            model.Series.Should().Be("Captain Science");
            model.Number.Should().Be("1");
            model.Volume.Should().Be(1);
            model.Summary.Should().Be("A long example description");
            model.Publisher.Should().Be("Bell Features");
            model.PageCount.Should().Be(5);
            model.Format.Should().Be("Comic");
            model.LanguageISO.Should().Be("en");
            model.AgeRating.Should().Be("Teen");
            model.AlternateSeries.Should().Be("Captain Science Alternate #001");
            model.Genre.Should().Be("Science Fiction");
            model.Characters.Should().Be("Captain Science, Gordon Dane");
            model.Writer.Should().Be("Joe Orlando");
            model.Penciller.Should().Be("Wally Wood");
            model.Year.Should().Be(1950);
            model.Month.Should().Be(12);
            model.Day.Should().Be(1);
            model.Manga.Should().Be("No");
            model.GTIN.Should().BeNull();
            model.OtherElements.Should().BeNullOrEmpty();
        }

        [Test]
        public void should_map_credits()
        {
            var model = Subject.Parse("<comet><writer>A</writer><writer>B</writer><inker>I</inker><colorist>C</colorist><letterer>L</letterer><coverDesigner>CD</coverDesigner><editor>E</editor></comet>");

            model.Writer.Should().Be("A, B");
            model.Inker.Should().Be("I");
            model.Colorist.Should().Be("C");
            model.Letterer.Should().Be("L");
            model.CoverArtist.Should().Be("CD");
            model.Editor.Should().Be("E");
        }

        [Test]
        public void should_read_namespaced_elements()
        {
            var model = Subject.Parse("<comet:comet xmlns:comet=\"http://www.denvog.com/comet/\"><comet:series>Batman</comet:series><comet:issue>5</comet:issue></comet:comet>");

            model.Series.Should().Be("Batman");
            model.Number.Should().Be("5");
        }

        [Test]
        public void should_map_right_to_left_reading_direction()
        {
            Subject.Parse("<comet><series>Naruto</series><readingDirection>rtl</readingDirection></comet>").Manga.Should().Be("YesAndRightToLeft");
        }

        [TestCase("1950", 1950, null, null)]
        [TestCase("1950-12", 1950, 12, null)]
        [TestCase("1950-02-30", null, null, null)]
        [TestCase("1950-13", null, null, null)]
        [TestCase("December 1950", null, null, null)]
        [TestCase("２０２４-01-01", null, null, null)]
        public void should_parse_date(string date, int? year, int? month, int? day)
        {
            var model = Subject.Parse($"<comet><series>X</series><date>{date}</date></comet>");

            model.Series.Should().Be("X");
            model.Year.Should().Be(year);
            model.Month.Should().Be(month);
            model.Day.Should().Be(day);
        }

        [TestCase("9780306406157", "9780306406157")]
        [TestCase("978-0-306-40615-7", "9780306406157")]
        [TestCase("0306406152", "0306406152")]
        [TestCase("080442957X", "080442957X")]
        [TestCase("036000291452", "036000291452")]
        [TestCase("9780306406158", null)]
        [TestCase("0306406153", null)]
        [TestCase("CVDB145269", null)]
        public void should_only_keep_valid_gtin(string identifier, string gtin)
        {
            Subject.Parse($"<comet><series>X</series><identifier>{identifier}</identifier></comet>").GTIN.Should().Be(gtin);
        }

        [Test]
        public void should_return_null_for_other_root()
        {
            Subject.Parse("<ComicInfo><Series>X</Series></ComicInfo>").Should().BeNull();
        }

        [Test]
        public void should_return_null_for_invalid_xml()
        {
            var result = Subject.Parse("<comet><series>");

            ExceptionVerification.ExpectedWarns(1);
            result.Should().BeNull();
        }
    }
}
