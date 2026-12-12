using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class IssueLabelParserFixture : CoreTest
    {
        [TestCase("All-New Series Title 1.MU v2 (2017).cbr", "All-New Series Title", "1.MU")]
        [TestCase("Series-Title #078.BEY (2022) (Digital) (Zone-Empire).cbr", "Series-Title", "078.BEY")]
        [TestCase("Series-Title #078.bey (2022).cbr", "Series-Title", "078.bey")]
        [TestCase("Series Title #27AU (2013) (Digital).cbz", "Series Title", "27AU")]
        [TestCase("Series Title #27AU(2013).cbz", "Series Title", "27AU")]
        [TestCase("Series Title Issue #27AU (2013).cbz", "Series Title", "27AU")]
        [TestCase("Series Title Issue#27AU (2013).cbz", "Series Title", "27AU")]
        [TestCase("Series-Title #078.bey(2022).cbr", "Series-Title", "078.bey")]
        [TestCase("seriestitle #B01 title (DC).cbz", "seriestitle", "B01")]
        [TestCase("Series Title X #X (2001).cbr", "Series Title X", "X")]
        [TestCase("Series Title X #X (Digital).cbr", "Series Title X", "X")]
        [TestCase("Series Title - Volume Title #Alpha (2014).cbz", "Series Title - Volume Title", "Alpha")]
        [TestCase("Series Title - Subtitle (2014) Volume 01 Issue Alpha.cbz", "Series Title - Subtitle (2014)", "Alpha")]
        [TestCase("Series Title - Subtitle (2014) Volume 01 Issue Alpha (1).cbz", "Series Title - Subtitle (2014)", "Alpha")]
        [TestCase("#6AU - Series Title (2013) Volume 01.cbz", "Series Title (2013)", "6AU")]
        [TestCase("Series Title (2011) Volume 02 Issue 1.MU.cbz", "Series Title (2011)", "1.MU")]
        [TestCase("Series Title (2011) Volume 02 Issue 1.MU (1).cbz", "Series Title (2011)", "1.MU")]
        [TestCase("Series Title (2011) Volume 02 Issue 1.MU - Issue Title.cbz", "Series Title (2011)", "1.MU")]
        [TestCase("#1.MU - Series Title-Other (2016) Volume 01.cbz", "Series Title-Other (2016)", "1.MU")]
        [TestCase("Series X (2000) Volume 01 Issue 00X.cbz", "Series X (2000)", "X")]
        [TestCase("Series X (1999) Volume 01 Issue 00X (1).cbz", "Series X (1999)", "X")]
        [TestCase("Series X (1999) Volume 01 Issue 00X - Issue X.cbz", "Series X (1999)", "X")]
        [TestCase("Series X (1999) Volume 01 Issue X - Issue X.cbz", "Series X (1999)", "X")]
        [TestCase("#00X - Series X (2000) Volume 01.cbz", "Series X (2000)", "X")]
        public void should_parse_issue_label(string postTitle, string title, string label)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.Should().NotBeNull();
            result.SeriesTitle.Should().Be(title);
            result.IssueLabel.Should().Be(label);
            result.ChapterNumbers.Should().BeEmpty();
            result.AbsoluteChapterNumbers.Should().BeEmpty();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("The.Uncanny.Series-Title.-001.(1997).cbr", "The Uncanny Series-Title")]
        [TestCase("Uncanny Series-Title #-1 (1997) (Digital).cbz", "Uncanny Series-Title")]
        public void should_parse_negative_issue(string postTitle, string title)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().Equal(-1m);
            result.IssueLabel.Should().BeNull();
        }

        [TestCase("Action Comic #008 [GroupY] [ScanFHD].cbz", "Action Comic", 8)]
        [TestCase("Series Title #½.cbr", "Series Title", 0.5)]
        [TestCase("Series Title (2011) #001.Colored English.cbz", "Series Title (2011)", 1)]
        [TestCase("Series Title (2011) #001.Ocularr.cbz", "Series Title (2011)", 1)]
        [TestCase("Series Title (2011) #018.Title.cbz", "Series Title (2011)", 18)]
        [TestCase("Series Title (2011) #001.German.cbz", "Series Title (2011)", 1)]
        [TestCase("Series Title (1997) Volume 01 Issue 001.Thai.cbz", "Series Title (1997)", 1)]
        [TestCase("Series Title (1997) #001.Thai.cbz", "Series Title (1997)", 1)]
        [TestCase("#001.Thai", "", 1)]
        [TestCase("#001.Thai - Series Title (1997) Volume 01.cbz", "Series Title (1997)", 1)]
        [TestCase("Series Title (1996) #½.cbz", "Series Title (1996)", 0.5)]
        [TestCase("Series Title (1996) Volume 01 Issue ½.cbz", "Series Title (1996)", 0.5)]
        [TestCase("Series Title (1996) Volume 01 Issue 1½.cbz", "Series Title (1996)", 1.5)]
        [TestCase("Series Title (1993) Volume 01 Issue ¼.cbz", "Series Title (1993)", 0.25)]
        [TestCase("Series Title (1993) Volume 01 Issue ¾.cbz", "Series Title (1993)", 0.75)]
        [TestCase("#00½ - Series Title (1987) Volume 02.cbz", "Series Title (1987)", 0.5)]
        [TestCase("Series Title - Subtitle (2013) Volume 01 Issue .1.cbz", "Series Title - Subtitle (2013)", 0.1)]
        [TestCase("#.1 - Series Title (2013) Volume 01.cbz", "Series Title (2013)", 0.1)]
        [TestCase("Series Title - Issue#12 (2020).cbz", "Series Title", 12)]
        public void should_keep_plain_issue_numbers(string postTitle, string title, double number)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be(title);
            result.AbsoluteChapterNumbers.Should().Equal((decimal)number);
            result.IssueLabel.Should().BeNull();
            result.FullVolume.Should().BeFalse();
        }

        [TestCase("Series Title (2011) Volume 02 Issue 23.1.Issue Title Words.cbz")]
        [TestCase("Series Title (2011) Volume 02 Issue 23.1.Name Title Words.cbz")]
        public void should_keep_decimal_issue_before_dotted_title(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be("Series Title (2011)");
            result.IssueLabel.Should().BeNull();
            result.AbsoluteChapterNumbers.Should().Equal(23m);
            result.IsDecimalChapterPart.Should().BeTrue();
            result.ChapterPart.Should().Be(1);
        }

        [TestCase("Series Title (2011) #001.English.cbz")]
        [TestCase("Series Title (2011) Volume 01 Issue 001.English.cbz")]
        public void should_keep_dotted_language_separate_from_issue_number(string postTitle)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be("Series Title (2011)");
            result.AbsoluteChapterNumbers.Should().Equal(1m);
            result.IssueLabel.Should().BeNull();
            result.Languages.Should().Equal(Language.English);
        }

        [TestCase("Series Title - Ch.010a [Group].cbz")]
        [TestCase("Series.Title.Vol.01.Ch.001.WEB.cbz")]
        [TestCase("Series Title v01 c001.HQ.cbz")]
        [TestCase("シリーズタイトル ＃アザーシリーズ 第01-02巻 [Series Title #Other Series vol 01-02]")]
        [TestCase("Some show 69. Blm (29.10.2023) ScanFHD Digital #turkseed")]
        [TestCase("Dubbed show 79.BLM Sezon Finali(25.06.2023) ScanHD Digital")]
        [TestCase("Series Title Ch 001.HQ (2020).cbz")]
        [TestCase("Series Title 001.FHD (2020).cbz")]
        public void should_not_parse_manga_release_as_issue_label(string postTitle)
        {
            Parser.Parser.ParseTitle(postTitle).IssueLabel.Should().BeNull();
        }

        [Test]
        public void should_parse_chapter_with_quality_suffix()
        {
            var result = Parser.Parser.ParseTitle("Series Title Ch 001.HQ (2020).cbz");

            result.SeriesTitle.Should().Be("Series Title");
            result.ChapterNumbers.Concat(result.AbsoluteChapterNumbers).Should().Equal(1m);
        }

        [TestCase("Series Title Ch. 001.HQ (2020).cbz", 1)]
        [TestCase("Series Title Chapter 001.HQ (2020).cbz", 1)]
        [TestCase("Series Title Ch. 012.LQ.cbz", 12)]
        public void should_parse_spaced_chapter_with_quality_suffix(string postTitle, int chapter)
        {
            var result = Parser.Parser.ParseTitle(postTitle);

            result.SeriesTitle.Should().Be("Series Title");
            result.IssueLabel.Should().BeNull();
            result.ChapterNumbers.Concat(result.AbsoluteChapterNumbers).Should().Equal((decimal)chapter);
        }
    }
}
