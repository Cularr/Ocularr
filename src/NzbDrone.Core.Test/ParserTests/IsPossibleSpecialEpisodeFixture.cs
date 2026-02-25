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
            var parsedChapterInfo = new ParsedChapterInfo
                                    {
                                        ChapterNumbers = new[] { 7 },
                                        VolumeNumber = 1,
                                        SeriesTitle = ""
                                    };

            parsedChapterInfo.IsPossibleSpecialChapter.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_chapter_numbers_is_empty()
        {
            var parsedChapterInfo = new ParsedChapterInfo
            {
                VolumeNumber = 1,
                SeriesTitle = ""
            };

            parsedChapterInfo.IsPossibleSpecialChapter.Should().BeTrue();
        }

        [TestCase("Title.the.Series.S02.Special-Inside.Chesters.Mill.HDTV.x264-BAJSKORV")]
        [TestCase("Title.the.Series.S02.Special-Inside.Chesters.Mill.720p.HDTV.x264-BAJSKORV")]
        [TestCase("Title.the.Series.S05.Special.HDTV.x264-2HD")]
        public void IsPossibleSpecialChapter_should_be_true(string title)
        {
            Parser.Parser.ParseTitle(title).IsPossibleSpecialChapter.Should().BeTrue();
        }

        [TestCase("Title.the.Series.S11E00.A.Christmas.Carol.Special.720p.HDTV-FieldOfView")]
        public void IsPossibleSpecialChapter_should_be_true_if_e00_special(string title)
        {
            Parser.Parser.ParseTitle(title).IsPossibleSpecialChapter.Should().BeTrue();
        }

        [TestCase("Big.Special.Show.S05.HDTV.x264-2HD")]
        public void IsPossibleSpecialChapter_should_be_false_for_Special_in_title(string title)
        {
            Parser.Parser.ParseTitle(title).IsPossibleSpecialChapter.Should().BeFalse();
        }
    }
}
