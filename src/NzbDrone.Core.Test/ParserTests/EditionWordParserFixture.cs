using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class EditionWordParserFixture : CoreTest
    {
        [TestCase("Dr.スランプ 文庫版 第01-09巻 [Dr. Slump Bunko vol 01-09]", "Dr スランプ", false)]
        [TestCase("RED -レッド- 文庫版 第01-02巻", "RED -レッド-", false)]
        [TestCase("TOUCH -タッチ- ワイド版 第01-11巻 [Touch – Wide Version vol 01-11]", "TOUCH -タッチ-", false)]
        [TestCase("Base Boys 新装版 第01-02巻", "Base Boys", false)]
        [TestCase("(一般コミック)[上田倫子] リョウ 愛蔵版 第01巻", "リョウ", false)]
        [TestCase("[桂正和] 電影少女 (豪華愛蔵版) 第06-09巻(完)", "電影少女", false)]
        [TestCase("マザー・ルーシー【デジタル新装版】 第01-04巻", "マザー・ルーシー", false)]
        [TestCase("Bunchou-sama to Watashi (文鳥様と私 愛蔵版) Vol 01-02", "Bunchou-sama to Watashi (文鳥様と私)", false)]
        [TestCase("20世紀少年 完全版 第01-22巻 [20 Seiki Shounen kanzenban vol 01-22]", "20世紀少年", true)]
        [TestCase("ARIA完全版 第01-07巻 [ARIA kanzenban vol 01-07]", "ARIA", true)]
        [TestCase("IKENAI！いんびテーション 完全版 第01-05巻 [Ikenai! Inbiteshon Kanzenban vol 01-05]", "IKENAI！いんびテーション", true)]
        public void should_remove_japanese_edition_words_from_title(string postTitle, string title, bool collected)
        {
            var result = Parser.Parser.ParseTitle(postTitle);
            result.SeriesTitle.Should().Be(title);
            result.CollectedEdition.Should().Be(collected);
        }
    }
}
