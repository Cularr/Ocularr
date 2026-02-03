using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class SeriesTranslationServiceFixture : DbTest<SeriesTranslationService, SeriesTranslation>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<ISeriesTranslationRepository>(Mocker.Resolve<SeriesTranslationRepository>());
        }

        private static SeriesTranslation Translation(Language language, string title, string overview = null)
        {
            return new SeriesTranslation { Language = language, Title = title, CleanTitle = title.ToLowerInvariant(), Overview = overview };
        }

        [Test]
        public void should_add_update_and_remove_translations()
        {
            Subject.UpdateTranslations(1, new List<SeriesTranslation> { Translation(Language.German, "Alt"), Translation(Language.French, "Titre") });

            Subject.UpdateTranslations(1, new List<SeriesTranslation> { Translation(Language.German, "Neu", "Beschreibung"), Translation(Language.Spanish, "Titulo") });

            var stored = Subject.GetTranslations(1);

            stored.Select(t => t.Language).Should().BeEquivalentTo(new[] { Language.German, Language.Spanish });
            stored.Single(t => t.Language == Language.German).Title.Should().Be("Neu");
            stored.Single(t => t.Language == Language.German).Overview.Should().Be("Beschreibung");
        }

        [Test]
        public void should_keep_translations_per_series()
        {
            Subject.UpdateTranslations(1, new List<SeriesTranslation> { Translation(Language.German, "Eins") });
            Subject.UpdateTranslations(2, new List<SeriesTranslation> { Translation(Language.German, "Zwei") });

            Subject.GetTranslations(1).Should().ContainSingle().Which.Title.Should().Be("Eins");
            Subject.GetTranslations().Should().HaveCount(2);
        }

        [Test]
        public void should_delete_translations_when_series_is_deleted()
        {
            Subject.UpdateTranslations(1, new List<SeriesTranslation> { Translation(Language.German, "Eins") });
            Subject.UpdateTranslations(2, new List<SeriesTranslation> { Translation(Language.German, "Zwei") });

            Subject.HandleAsync(new SeriesDeletedEvent(new List<Series> { new Series { Id = 1 } }, false, false));

            Subject.GetTranslations(1).Should().BeEmpty();
            Subject.GetTranslations(2).Should().ContainSingle();
        }
    }
}
