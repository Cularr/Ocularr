using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Language;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters
{
    [TestFixture]
    public class AugmentLanguageFromMediaInfoFixture : CoreTest<AugmentLanguageFromMediaInfo>
    {
        private Language Augment(string languageIso)
        {
            var localWork = new LocalWork { MediaInfo = new ComicMediaInfoModel { LanguageISO = languageIso } };

            return Subject.AugmentLanguage(localWork, null).Languages.Should().ContainSingle().Subject;
        }

        [Test]
        public void should_keep_region_of_embedded_language()
        {
            Augment("pt-BR").Should().Be(Language.PortugueseBrazil);
        }

        [Test]
        public void should_fall_back_to_base_language_of_unknown_region()
        {
            Augment("de-AT").Should().Be(Language.German);
        }
    }
}
