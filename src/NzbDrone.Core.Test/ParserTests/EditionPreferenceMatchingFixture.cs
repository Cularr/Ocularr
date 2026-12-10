using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class EditionPreferenceMatchingFixture : CoreTest
    {
        private SeriesWorks _seriesWorks;
        private Series _series;
        private int _nextId;

        [SetUp]
        public void Setup()
        {
            _seriesWorks = new SeriesWorks();
            _series = new Series { Id = 1 };
            _nextId = 1;
        }

        private WorkCollection GivenEdition(string language, bool monitored, params int[] volumeNumbers)
        {
            var collection = new WorkCollection { Id = _seriesWorks.Collections.Count + 1, Kind = WorkKind.Volume, Language = language, Monitored = monitored };
            _seriesWorks.Collections.Add(collection);

            foreach (var number in volumeNumbers)
            {
                var volume = new Work { Id = _nextId++, Kind = WorkKind.Volume, Number = number };
                _seriesWorks.Works.Add(volume);
                _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = collection.Id, WorkId = volume.Id });
            }

            return collection;
        }

        private Work VolumeOf(WorkCollection collection, int number)
        {
            var ids = _seriesWorks.Members.Where(m => m.CollectionId == collection.Id).Select(m => m.WorkId).ToHashSet();

            return _seriesWorks.Works.Single(w => ids.Contains(w.Id) && w.Number == number);
        }

        private Work GivenSpecialVolume(WorkCollection collection, decimal? number, string label)
        {
            var volume = new Work { Id = _nextId++, Kind = WorkKind.Volume, Number = number, NumberLabel = label };
            _seriesWorks.Works.Add(volume);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = collection.Id, WorkId = volume.Id });

            return volume;
        }

        [Test]
        public void should_find_shown_edition_as_matching_edition_of_untagged_file()
        {
            var japanese = GivenEdition("ja", false, 1, 2);
            var english = GivenEdition("en", false, 1);
            _series.SelectedCollectionId = english.Id;
            _series.OriginalLanguage = Language.Japanese;
            var localWork = new LocalWork { Works = new List<Work> { VolumeOf(japanese, 1) }, Languages = new List<Language> { Language.Japanese }, LanguageDetected = false };

            _seriesWorks.GetMatchingEdition(_series, localWork).Should().Be(english);
        }

        [TestCase(false, false, "Regular")]
        [TestCase(true, false, "Omnibus Edition")]
        [TestCase(false, true, "Full Color Edition")]
        public void should_pick_own_edition_that_matches_edition_markers(bool collected, bool colored, string expected)
        {
            var regular = GivenEdition("en", false, 1, 2, 3);
            regular.EditionName = "Regular";
            GivenEdition("en", false, 1, 2).EditionName = "Omnibus Edition";
            GivenEdition("en", false, 1).EditionName = "Full Color Edition";

            var localWork = new LocalWork
            {
                Works = new List<Work> { VolumeOf(regular, 1) },
                Languages = new List<Language> { Language.English },
                LanguageDetected = true,
                FileChapterInfo = new ParsedWorkInfo { CollectedEdition = collected, ColoredEdition = colored }
            };

            _seriesWorks.GetOwnEdition(_series, localWork).EditionName.Should().Be(expected);
        }

        [Test]
        public void should_find_own_edition_of_fractional_volume()
        {
            var english = GivenEdition("en", false, 21);
            var japanese = GivenEdition("ja", false, 21);
            var englishSpecial = GivenSpecialVolume(english, 21.5m, null);
            GivenSpecialVolume(japanese, 21.5m, null);
            var localWork = new LocalWork { Works = new List<Work> { englishSpecial }, Languages = new List<Language> { Language.Japanese }, LanguageDetected = true };

            _seriesWorks.GetMatchingEdition(_series, localWork).Should().Be(japanese);
        }

        [Test]
        public void should_carry_edition_markers_of_file_into_edition_info()
        {
            var localWork = new LocalWork
            {
                Works = new List<Work>(),
                Languages = new List<Language>(),
                FileChapterInfo = new ParsedWorkInfo { CollectedEdition = true, ColoredEdition = true }
            };

            var info = localWork.ToEditionInfo();

            info.CollectedEdition.Should().BeTrue();
            info.ColoredEdition.Should().BeTrue();
        }

        [Test]
        public void should_carry_fallback_language_of_download_into_edition_info()
        {
            var localWork = new LocalWork
            {
                Works = new List<Work>(),
                Languages = new List<Language> { Language.Japanese },
                DownloadClientChapterInfo = new ParsedWorkInfo { FallbackLanguage = Language.English }
            };

            localWork.ToEditionInfo().FallbackLanguage.Should().Be(Language.English);
        }
    }
}
