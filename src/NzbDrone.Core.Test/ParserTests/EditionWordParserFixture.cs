using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class EditionWordParserFixture : CoreTest
    {
        [TestCase("Series.シリーズタイトル 文庫版 第01-09巻 [Series. Title Bunko vol 01-09]", "Series シリーズタイトル", false)]
        [TestCase("SERIES TITLE -シリーズタイトル- 文庫版 第01-02巻", "SERIES TITLE -シリーズタイトル-", false)]
        [TestCase("SERIES TITLE -シリーズタイトル- ワイド版 第01-11巻 [Series Title – Wide Version vol 01-11]", "SERIES TITLE -シリーズタイトル-", false)]
        [TestCase("Series Title 新装版 第01-02巻", "Series Title", false)]
        [TestCase("(一般コミック)[山田花子] シリーズタイトル 愛蔵版 第01巻", "シリーズタイトル", false)]
        [TestCase("[松本誠] シリーズタイトル (豪華愛蔵版) 第06-09巻(完)", "シリーズタイトル", false)]
        [TestCase("シリーズ・タイトル【デジタル新装版】 第01-04巻", "シリーズ・タイトル", false)]
        [TestCase("Series Title (シリーズタイトル 愛蔵版) Vol 01-02", "Series Title (シリーズタイトル)", false)]
        [TestCase("20シリーズタイトル 完全版 第01-22巻 [20 Series Title kanzenban vol 01-22]", "20シリーズタイトル", true)]
        [TestCase("SERIESTITLE完全版 第01-07巻 [SERIESTITLE kanzenban vol 01-07]", "SERIESTITLE", true)]
        [TestCase("SERIES！シリーズタイトル 完全版 第01-05巻 [Series! Title Kanzenban vol 01-05]", "SERIES！シリーズタイトル", true)]
        public void should_remove_japanese_edition_words_from_title(string postTitle, string title, bool collected)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.CollectedEdition.Should().Be(collected);
        }
    }
}
