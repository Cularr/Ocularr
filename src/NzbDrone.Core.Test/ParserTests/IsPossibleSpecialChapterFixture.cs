using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class IsPossibleSpecialChapterFixture
    {
        [Test]
        public void should_not_treat_files_without_a_series_title_as_a_special()
        {
            var parsedWorkInfo = new ParsedWorkInfo
            {
                ChapterNumbers = new decimal[] { 7 },
                VolumeNumbers = [1],
                SeriesTitle = ""
            };

            parsedWorkInfo.IsPossibleSpecialChapter.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_chapter_numbers_is_empty()
        {
            var parsedWorkInfo = new ParsedWorkInfo
            {
                VolumeNumbers = [1],
                SeriesTitle = ""
            };

            parsedWorkInfo.IsPossibleSpecialChapter.Should().BeTrue();
        }

        [TestCase("Title.the.Series.v02.Special-Inside.Chesters.Mill.ScanSD-BAJSKORV")]
        [TestCase("Title.the.Series.v02.Special-Inside.Chesters.Mill.ScanHD-BAJSKORV")]
        [TestCase("Title.the.Series.v05.Special.ScanSD-2HD")]
        public void IsPossibleSpecialChapter_should_be_true(string title)
        {
            Parser.Parser.ParseTitle(title).IsPossibleSpecialChapter.Should().BeTrue();
        }

        [TestCase("Title.the.Series.v11.Ch.000.A.Christmas.Carol.Special.ScanHD-FieldOfView")]
        public void IsPossibleSpecialChapter_should_be_true_if_ch000_special(string title)
        {
            Parser.Parser.ParseTitle(title).IsPossibleSpecialChapter.Should().BeTrue();
        }

        [TestCase("Big.Special.Comic.v05.ScanSD-2HD")]
        public void IsPossibleSpecialChapter_should_be_false_for_Special_in_title(string title)
        {
            Parser.Parser.ParseTitle(title).IsPossibleSpecialChapter.Should().BeFalse();
        }
    }
}
