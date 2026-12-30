using System.Linq;
using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    [TestFixture]
    public class GutterWorkTitleFixture : CoreTest<GutterTitleMapper>
    {
        private string[] WorkTitles(string titles)
        {
            var json = $@"{{ ""id"": ""00000000-0000-0000-0000-000000000001"", ""titles"": [ {titles} ] }}";

            return Subject.MapWorkTitles(JsonSerializer.Deserialize(json, GutterJsonContext.Default.WorkResource).Titles)
                          .Select(t => $"{string.Join("+", new[] { t.Language }.Concat(t.AlsoIn ?? []).Select(l => l.Name))}: {t.Title}")
                          .ToArray();
        }

        [Test]
        public void should_keep_languages_a_title_is_also_in()
        {
            WorkTitles(@"{ ""language"": ""en"", ""title"": ""Shared Title"", ""alsoIn"": [""de"", ""zh-Hant"", ""fr""] }")
                .Should().Equal("English+German+French: Shared Title");
        }

        [Test]
        public void should_keep_shared_languages_of_a_skipped_language()
        {
            WorkTitles(@"{ ""language"": ""zh-Hant"", ""title"": ""Shared Title"", ""alsoIn"": [""zh-Hans""] }")
                .Should().Equal("Chinese: Shared Title");
        }

        [Test]
        public void should_skip_romanized_titles()
        {
            WorkTitles(@"{ ""language"": ""en"", ""title"": ""Shared Title"", ""alsoIn"": [""ja-Latn""] }, { ""language"": ""ja"", ""title"": ""Japanese Title"" }, { ""language"": ""ko-Latn"", ""title"": ""Romanized Title"" }")
                .Should().Equal("English: Shared Title", "Japanese: Japanese Title");
        }
    }
}
