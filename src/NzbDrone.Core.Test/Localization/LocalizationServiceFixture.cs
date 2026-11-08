using System;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicInfo;
using NzbDrone.Core.ImportLists.Comick;
using NzbDrone.Core.ImportLists.Hardcover;
using NzbDrone.Core.ImportLists.Kitsu;
using NzbDrone.Core.ImportLists.MangaBaka;
using NzbDrone.Core.ImportLists.MangaUpdates;
using NzbDrone.Core.ImportLists.Metron;
using NzbDrone.Core.ImportLists.MyAnimeList;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Localization
{
    [TestFixture]
    public class LocalizationServiceFixture : CoreTest<LocalizationService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IConfigService>().Setup(m => m.UILanguage).Returns((int)Language.English);

            Mocker.GetMock<IAppFolderInfo>().Setup(m => m.StartUpFolder).Returns(TestContext.CurrentContext.TestDirectory);
        }

        [Test]
        public void should_get_string_in_dictionary_if_lang_exists_and_string_exists()
        {
            var localizedString = Subject.GetLocalizedString("UiLanguage");

            localizedString.Should().Be("UI Language");
        }

        [Test]
        public void should_get_comic_info_chapter_metadata_help_text()
        {
            var helpText = typeof(ComicInfoMetadataSettings).GetProperty(nameof(ComicInfoMetadataSettings.ChapterMetadata))
                                                            .GetCustomAttribute<FieldDefinitionAttribute>()
                                                            .HelpText;

            Subject.GetLocalizedString(helpText).Should().Be("<filename>.xml next to each chapter archive; folders are skipped");
        }

        [TestCase(typeof(ComickStatus))]
        [TestCase(typeof(HardcoverStatus))]
        [TestCase(typeof(KitsuStatus))]
        [TestCase(typeof(MangaBakaStatus))]
        [TestCase(typeof(MangaUpdatesList))]
        [TestCase(typeof(MetronListType))]
        [TestCase(typeof(MyAnimeListStatus))]
        public void should_have_english_strings_for_import_list_options(Type options)
        {
            var labels = options.GetFields(BindingFlags.Public | BindingFlags.Static)
                                .Select(f => f.GetCustomAttribute<FieldOptionAttribute>()?.Label)
                                .Where(l => l != null);

            Subject.GetLocalizationDictionary().Keys.Should().Contain(labels);
        }

        [Test]
        public void should_get_string_in_french()
        {
            Mocker.GetMock<IConfigService>().Setup(m => m.UILanguage).Returns((int)Language.French);

            var localizedString = Subject.GetLocalizedString("UiLanguage");

            localizedString.Should().Be("Langue de l'interface utilisateur");

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_get_string_in_norwegian()
        {
            Mocker.GetMock<IConfigService>().Setup(m => m.UILanguage).Returns((int)Language.Norwegian);

            var localizedString = Subject.GetLocalizedString("UiLanguage");

            localizedString.Should().Be("Grensesnittspråk");
        }

        [Test]
        public void should_get_norwegian_bokmal_identifier_for_norwegian()
        {
            Mocker.GetMock<IConfigService>().Setup(m => m.UILanguage).Returns((int)Language.Norwegian);

            Subject.GetLanguageIdentifier().Should().Be("nb-NO");
        }

        [Test]
        public void should_get_string_in_default_dictionary_if_unknown_language_and_string_exists()
        {
            Mocker.GetMock<IConfigService>().Setup(m => m.UILanguage).Returns(0);
            var localizedString = Subject.GetLocalizedString("UiLanguage");

            localizedString.Should().Be("UI Language");
        }

        [Test]
        public void should_return_argument_if_string_doesnt_exists()
        {
            var localizedString = Subject.GetLocalizedString("badString");

            localizedString.Should().Be("badString");
        }

        [Test]
        public void should_return_argument_if_string_doesnt_exists_default_lang()
        {
            var localizedString = Subject.GetLocalizedString("badString");

            localizedString.Should().Be("badString");
        }

        [Test]
        public void should_throw_if_empty_string_passed()
        {
            Assert.Throws<ArgumentNullException>(() => Subject.GetLocalizedString(""));
        }

        [Test]
        public void should_throw_if_null_string_passed()
        {
            Assert.Throws<ArgumentNullException>(() => Subject.GetLocalizedString(null));
        }
    }
}
