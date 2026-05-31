using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagServiceFixture : CoreTest<ComicTagService>
    {
        private WorkFile _file;

        [SetUp]
        public void Setup()
        {
            _file = new WorkFile
            {
                Series = new Series { Title = "Test Manga", OriginalLanguage = Language.Japanese },
                Works = new List<Work> { new Work { Number = 1 } },
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" }
            };
        }

        [Test]
        public void should_write_translated_file_language_instead_of_series_original_language()
        {
            var result = Subject.GetChapterMetadata(_file);

            result.LanguageISO.Should().Be("en");
            _file.Series.Value.OriginalLanguage.Should().Be(Language.Japanese);
        }

        [Test]
        public void should_use_file_language_when_embedded_language_is_missing()
        {
            _file.MediaInfo.LanguageISO = null;

            var result = Subject.GetChapterMetadata(_file);

            result.LanguageISO.Should().Be("en");
        }

        [Test]
        public void should_preserve_embedded_language_when_file_language_is_unknown()
        {
            _file.Languages = new List<Language> { Language.Unknown };

            var result = Subject.GetChapterMetadata(_file);

            result.LanguageISO.Should().Be("en");
        }

        [Test]
        public void should_write_japanese_for_a_japanese_file()
        {
            _file.Languages = new List<Language> { Language.Japanese };
            _file.MediaInfo.LanguageISO = "ja";

            var result = Subject.GetChapterMetadata(_file);

            result.LanguageISO.Should().Be("ja");
        }
    }
}
