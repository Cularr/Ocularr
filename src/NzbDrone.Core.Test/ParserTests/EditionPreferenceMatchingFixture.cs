using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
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
            var ids = _seriesWorks.GetMemberIds(collection.Id);

            return _seriesWorks.Works.Single(w => ids.Contains(w.Id) && w.Number == number);
        }

        private List<Work> Candidates(int number)
        {
            return _seriesWorks.Works.Where(w => w.Number == number).ToList();
        }

        private static ParsedWorkInfo FileIn(Language language, params int[] volumeNumbers)
        {
            return new ParsedWorkInfo { Languages = new List<Language> { language }, VolumeNumbers = volumeNumbers.ToList(), FullVolume = true };
        }

        [Test]
        public void should_pick_edition_of_file_language_over_monitored_edition()
        {
            var english = GivenEdition("en", false, 1);
            var japanese = GivenEdition("ja", true, 1);
            _series.SelectedCollectionId = japanese.Id;

            _seriesWorks.PickEditionWork(_series, FileIn(Language.English, 1), Candidates(1), new HashSet<int>(), EditionImportMode.MatchingEdition)
                        .Should().Be(VolumeOf(english, 1));
        }

        [Test]
        public void should_put_multi_volume_file_into_edition_of_its_language()
        {
            var english = GivenEdition("en", false, 1, 2);
            GivenEdition("ja", true, 1, 2);

            _seriesWorks.PickEditionWork(_series, FileIn(Language.English, 1, 2), Candidates(1), new HashSet<int>(), EditionImportMode.MatchingEdition)
                        .Should().Be(VolumeOf(english, 1));
        }

        [Test]
        public void should_prefer_works_of_file_language_over_monitored_edition_for_dated_chapters()
        {
            var english = GivenEdition("en", false, 1);
            var japanese = GivenEdition("ja", true, 1);
            _series.SelectedCollectionId = japanese.Id;

            _seriesWorks.PreferEdition(_series, FileIn(Language.English, 1), Candidates(1), EditionImportMode.MatchingEdition)
                        .Should().Equal(VolumeOf(english, 1));
        }

        private Work GivenSpecialVolume(WorkCollection collection, decimal? number, string label)
        {
            var volume = new Work { Id = _nextId++, Kind = WorkKind.Volume, Number = number, NumberLabel = label };
            _seriesWorks.Works.Add(volume);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = collection.Id, WorkId = volume.Id });

            return volume;
        }

        [TestCase(21.5, null, "en", true)]
        [TestCase(null, "Special", "en", true)]
        [TestCase(21.5, null, "es", false)]
        [TestCase(null, "Special", "es", false)]
        public void should_check_special_volume_against_its_own_edition(double? number, string label, string fileLanguage, bool fits)
        {
            var english = GivenEdition("en", true, 21);
            var special = GivenSpecialVolume(english, (decimal?)number, label);
            var file = new ParsedWorkInfo { Languages = new List<Language> { IsoLanguages.Find(fileLanguage).Language }, FullVolume = true };

            _seriesWorks.FitsMatchingEdition(_series, file, new List<Work> { special }).Should().Be(fits);
        }

        [Test]
        public void should_reject_file_assigned_to_edition_of_another_language()
        {
            GivenEdition("en", true, 1);
            var japanese = GivenEdition("ja", true, 1);

            _seriesWorks.FitsMatchingEdition(_series, FileIn(Language.English, 1), new List<Work> { VolumeOf(japanese, 1) }).Should().BeFalse();
        }

        [Test]
        public void should_accept_file_with_isbn_of_assigned_volume()
        {
            var english = GivenEdition("en", true, 1);
            var volume = VolumeOf(english, 1);
            volume.Isbn = "9780000000001";
            var file = FileIn(Language.Spanish, 1);
            file.Isbns = new List<string> { "9780000000001" };

            _seriesWorks.FitsMatchingEdition(_series, file, new List<Work> { volume }).Should().BeTrue();
        }

        [Test]
        public void should_put_untagged_file_into_shown_edition()
        {
            var english = GivenEdition("en", true, 1);
            GivenEdition("ja", true, 1);
            _series.SelectedCollectionId = english.Id;
            _series.OriginalLanguage = Language.Japanese;

            _seriesWorks.PickEditionWork(_series, FileIn(Language.Unknown, 1), Candidates(1), new HashSet<int>(), EditionImportMode.MatchingEdition)
                        .Should().Be(VolumeOf(english, 1));
        }

        [Test]
        public void should_put_untagged_file_into_largest_edition_when_shown_edition_lacks_the_volume()
        {
            var english = GivenEdition("en", true, 2);
            GivenEdition("de", true, 1);
            var japanese = GivenEdition("ja", true, 1, 3);
            _series.SelectedCollectionId = english.Id;
            _series.OriginalLanguage = Language.German;

            _seriesWorks.PickEditionWork(_series, FileIn(Language.Unknown, 1), Candidates(1), new HashSet<int>(), EditionImportMode.MatchingEdition)
                        .Should().Be(VolumeOf(japanese, 1));
        }

        [Test]
        public void should_put_untagged_multi_volume_file_into_shown_edition()
        {
            GivenEdition("ja", true, 1, 2);
            var english = GivenEdition("en", true, 1, 2);
            _series.SelectedCollectionId = english.Id;
            _series.OriginalLanguage = Language.Japanese;

            _seriesWorks.PickEditionWork(_series, FileIn(Language.Unknown, 1, 2), Candidates(1), new HashSet<int>(), EditionImportMode.MatchingEdition)
                        .Should().Be(VolumeOf(english, 1));
        }

        [Test]
        public void should_accept_untagged_file_assigned_to_translation()
        {
            var english = GivenEdition("en", true, 1);
            GivenEdition("ja", true, 1);
            _series.OriginalLanguage = Language.Japanese;

            _seriesWorks.FitsMatchingEdition(_series, FileIn(Language.Unknown, 1), new List<Work> { VolumeOf(english, 1) }).Should().BeTrue();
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
        public void should_accept_multi_volume_file_with_isbn_of_one_volume()
        {
            var english = GivenEdition("en", true, 1, 2);
            VolumeOf(english, 1).Isbn = "9780000000001";
            var file = FileIn(Language.Spanish, 1, 2);
            file.Isbns = new List<string> { "9780000000001" };

            _seriesWorks.FitsMatchingEdition(_series, file, new List<Work> { VolumeOf(english, 1), VolumeOf(english, 2) }).Should().BeTrue();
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
