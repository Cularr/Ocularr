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
        private static AlternativeTitleResource Title(string comment, int titleType = 3)
        {
            return new AlternativeTitleResource("Title", titleType, comment, null, null);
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
        public void should_map_language_from_comment(string comment, string language)
        {
            GutterProxy.MapAlternativeTitleLanguage(Title(comment), Language.Japanese).Name.Should().Be(language);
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
            var title = new AlternativeTitleResource("Title", 3, "Klingon", null, null, code);

            GutterProxy.MapAlternativeTitleLanguage(title, Language.Japanese).Name.Should().Be(language);
        }

        [TestCase("Polski", "Polish")]
        [TestCase("Bahasa Melayu", "Malay")]
        public void should_map_new_languages_from_comment(string comment, string language)
        {
            GutterProxy.MapAlternativeTitleLanguage(Title(comment), Language.Japanese).Name.Should().Be(language);
        }

        [Test]
        public void should_mark_latin_script_language_as_romanized()
        {
            GutterProxy.MapAlternativeTitleType(new AlternativeTitleResource("Title", 3, "Japanese", null, null, "ja-Latn")).Should().Be(AlternativeTitleType.Romanized);
        }

        [Test]
        public void should_use_original_language_for_primary_romanized_title()
        {
            GutterProxy.MapAlternativeTitleLanguage(Title("Romanized", 2), Language.Korean).Should().Be(Language.Korean);
        }

        [Test]
        public void should_not_mark_romanized_from_note_text()
        {
            GutterProxy.MapAlternativeTitleType(Title("English - Compare with Japanese (Romanized)", 3)).Should().Be(AlternativeTitleType.Translation);
        }

        [Test]
        public void should_mark_romanized_comment_as_romanized()
        {
            GutterProxy.MapAlternativeTitleType(Title("Korean (Romanized)", 3)).Should().Be(AlternativeTitleType.Romanized);
        }
    }
}
