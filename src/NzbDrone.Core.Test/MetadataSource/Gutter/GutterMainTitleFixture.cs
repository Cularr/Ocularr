using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    [TestFixture]
    public class GutterMainTitleFixture : CoreTest<GutterTitleMapper>
    {
        private string MainTitle(string originalLanguage, string titles)
        {
            var json = $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""originalLanguage"": {originalLanguage}, ""titles"": [ {titles} ] }}";

            return Subject.MapMainTitle(JsonSerializer.Deserialize(json, GutterJsonContext.Default.SeriesResource));
        }

        [Test]
        public void should_prefer_english_primary_title()
        {
            MainTitle(@"""ja""", @"{ ""title"": ""Native"", ""language"": ""ja"", ""kind"": 1, ""primary"": true }, { ""title"": ""English"", ""language"": ""en"", ""kind"": 0, ""primary"": true }")
                .Should().Be("English");
        }

        [Test]
        public void should_prefer_romanized_original_title_without_english()
        {
            MainTitle(@"""ja""", @"{ ""title"": ""Native"", ""language"": ""ja"", ""kind"": 1, ""primary"": true }, { ""title"": ""Romanized"", ""language"": ""ja-Latn"", ""kind"": 2, ""primary"": true }")
                .Should().Be("Romanized");
        }

        [Test]
        public void should_use_original_language_before_japanese()
        {
            MainTitle(@"""ko-KR""", @"{ ""title"": ""Japanese"", ""language"": ""ja"", ""kind"": 3, ""primary"": true }, { ""title"": ""Korean"", ""language"": ""ko"", ""kind"": 1, ""primary"": true }")
                .Should().Be("Korean");
        }

        [Test]
        public void should_skip_original_language_steps_without_original_language()
        {
            MainTitle("null", @"{ ""title"": ""French"", ""language"": ""fr"", ""kind"": 1, ""primary"": true }, { ""title"": ""Korean"", ""language"": ""ko-Latn"", ""kind"": 2, ""primary"": true }")
                .Should().Be("Korean");
        }

        [Test]
        public void should_prefer_primary_title_of_any_language()
        {
            MainTitle(@"""ja""", @"{ ""title"": ""English"", ""language"": ""en"", ""kind"": 3, ""primary"": false }, { ""title"": ""German"", ""language"": ""de"", ""kind"": 3, ""primary"": true }")
                .Should().Be("German");
        }

        [Test]
        public void should_skip_abbreviation_without_primary_title()
        {
            MainTitle(@"""ja""", @"{ ""title"": ""Abbreviation"", ""language"": ""en"", ""kind"": 5, ""primary"": false }, { ""title"": ""English"", ""language"": ""en"", ""kind"": 4, ""primary"": false }")
                .Should().Be("English");
        }

        [Test]
        public void should_compare_languages_ignoring_case()
        {
            MainTitle(@"""JA""", @"{ ""title"": ""Native"", ""language"": ""ja"", ""kind"": 1, ""primary"": true }, { ""title"": ""Romanized"", ""language"": ""JA-latn"", ""kind"": 2, ""primary"": true }")
                .Should().Be("Romanized");
        }
    }
}
