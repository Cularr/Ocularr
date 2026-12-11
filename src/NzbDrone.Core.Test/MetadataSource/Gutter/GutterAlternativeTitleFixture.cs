using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    [TestFixture]
    public class GutterAlternativeTitleFixture : CoreTest
    {
        private static TitleResource Title(string note, int kind = 3)
        {
            return new TitleResource("Title", null, kind, false, note, null);
        }

        [TestCase("English", "English")]
        [TestCase("Deutsch", "German")]
        [TestCase("Deutsch (unofficial) - fan title", "German")]
        [TestCase("Japanese", "Japanese")]
        [TestCase("Japanese (Romanized)", "Japanese")]
        [TestCase("한국어", "Korean")]
        [TestCase("中文 (繁體)", "Chinese")]
        [TestCase("Português (Brasil)", "Portuguese (Brazil)")]
        [TestCase("Português", "Portuguese")]
        [TestCase("Español (Latinoamérica)", "Spanish (Latino)")]
        [TestCase("Español", "Spanish")]
        [TestCase("Unknown", "Unknown")]
        [TestCase("Klingon", "Unknown")]
        public void should_map_language_from_note(string comment, string language)
        {
            GutterTitleMapper.MapAlternativeTitleLanguage(Title(comment), Language.Japanese).Name.Should().Be(language);
        }

        [TestCase("pl", "Polish")]
        [TestCase("ms", "Malay")]
        [TestCase("ja-Latn", "Japanese")]
        [TestCase("pt-br", "Portuguese (Brazil)")]
        [TestCase("es-la", "Spanish (Latino)")]
        [TestCase("es-mx", "Spanish (Latino)")]
        [TestCase("es-419", "Spanish (Latino)")]
        [TestCase("zh-Hans", "Chinese")]
        public void should_map_language_from_language_code(string code, string language)
        {
            var title = new TitleResource("Title", code, 3, false, "Klingon", null);

            GutterTitleMapper.MapAlternativeTitleLanguage(title, Language.Japanese).Name.Should().Be(language);
        }

        [TestCase("Polski", "Polish")]
        [TestCase("Bahasa Melayu", "Malay")]
        public void should_map_new_languages_from_note(string comment, string language)
        {
            GutterTitleMapper.MapAlternativeTitleLanguage(Title(comment), Language.Japanese).Name.Should().Be(language);
        }

        [Test]
        public void should_mark_latin_script_language_as_romanized()
        {
            GutterTitleMapper.MapAlternativeTitleType(new TitleResource("Title", "ja-Latn", 3, false, "Japanese", null)).Should().Be(AlternativeTitleType.Romanized);
        }

        [TestCase(4, AlternativeTitleType.Alternative)]
        [TestCase(5, AlternativeTitleType.Abbreviation)]
        public void should_map_alternative_and_abbreviation_kinds(int kind, AlternativeTitleType type)
        {
            GutterTitleMapper.MapAlternativeTitleType(Title("English", kind)).Should().Be(type);
        }

        [Test]
        public void should_use_original_language_for_primary_romanized_title()
        {
            GutterTitleMapper.MapAlternativeTitleLanguage(Title("Romanized", 2), Language.Korean).Should().Be(Language.Korean);
        }

        [Test]
        public void should_not_mark_romanized_from_note_text()
        {
            GutterTitleMapper.MapAlternativeTitleType(Title("English - Compare with Japanese (Romanized)", 3)).Should().Be(AlternativeTitleType.Translation);
        }

        [Test]
        public void should_mark_romanized_note_as_romanized()
        {
            GutterTitleMapper.MapAlternativeTitleType(Title("Korean (Romanized)", 3)).Should().Be(AlternativeTitleType.Romanized);
        }
    }
}
