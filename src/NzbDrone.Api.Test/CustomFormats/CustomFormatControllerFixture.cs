using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.CustomFormats;
using Ocularr.Http.ClientSchema;

namespace NzbDrone.Api.Test.CustomFormats
{
    [TestFixture]
    public class CustomFormatControllerFixture : TestBase<CustomFormatController>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ILocalizationService>()
                .Setup(s => s.GetLocalizedString(It.IsAny<string>(), It.IsAny<Dictionary<string, object>>()))
                .Returns<string, Dictionary<string, object>>((s, d) => s);

            SchemaBuilder.Initialize(Mocker.Container);

            Mocker.SetConstant(new List<ICustomFormatSpecification>
            {
                new ReleaseTitleSpecification(),
                new LanguageSpecification(),
                new ColorSpecification(),
                new TranslationSpecification(),
                new UpscaleSpecification(),
                new WebtoonSpecification(),
                new CoverToCoverSpecification(),
                new EditedSpecification()
            });

            Mocker.GetMock<ICustomFormatService>().Setup(s => s.All()).Returns(new List<CustomFormat>());
        }

        private List<CustomFormatSpecificationSchema> GetPresets()
        {
            return Subject.GetTemplates().Value.SelectMany(s => s.Presets).ToList();
        }

        private object GetValue(string preset)
        {
            return GetPresets().Single(p => p.Name == preset).Fields.Single(f => f.Name == "value").Value;
        }

        [Test]
        public void should_offer_comic_presets()
        {
            GetPresets().Select(p => new { p.Name, p.Implementation }).Should().BeEquivalentTo(new[]
            {
                new { Name = "Preferred Words", Implementation = nameof(ReleaseTitleSpecification) },
                new { Name = "Raw", Implementation = nameof(ReleaseTitleSpecification) },
                new { Name = "English", Implementation = nameof(LanguageSpecification) },
                new { Name = "Colored", Implementation = nameof(ColorSpecification) },
                new { Name = "Fan Translation", Implementation = nameof(TranslationSpecification) },
                new { Name = "Machine Translation", Implementation = nameof(TranslationSpecification) },
                new { Name = "Upscaled", Implementation = nameof(UpscaleSpecification) },
                new { Name = "Webtoon", Implementation = nameof(WebtoonSpecification) },
                new { Name = "C2C", Implementation = nameof(CoverToCoverSpecification) },
                new { Name = "Edited", Implementation = nameof(EditedSpecification) }
            });

            GetValue("English").Should().Be(Language.English.Id);
            GetValue("Colored").Should().Be((int)ComicColor.Color);
            GetValue("Fan Translation").Should().Be((int)ComicTranslation.Fan);
            GetValue("Machine Translation").Should().Be((int)ComicTranslation.Machine);
        }

        [TestCase("チェンソーマン 9", true)]
        [TestCase("[Raw] Chainsaw Man v09", true)]
        [TestCase("怪獣8号 第1巻", true)]
        [TestCase("나 혼자만 레벨업 1권", true)]
        [TestCase("Chainsaw Man v09 (Digital)", false)]
        [TestCase("Drawing v01", false)]
        public void raw_preset_should_match_raw_titles(string title, bool matches)
        {
            var specification = new ReleaseTitleSpecification { Value = (string)GetValue("Raw") };

            specification.IsSatisfiedBy(new CustomFormatInput { ChapterInfo = new ParsedWorkInfo { ReleaseTitle = title } }).Should().Be(matches);
        }
    }
}
