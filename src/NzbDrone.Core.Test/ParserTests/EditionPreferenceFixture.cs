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
    public class EditionPreferenceFixture : CoreTest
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

        private WorkCollection GivenEdition(string language, params int[] volumeNumbers)
        {
            var collection = new WorkCollection { Id = _seriesWorks.Collections.Count + 1, Kind = WorkKind.Volume, Language = language };
            _seriesWorks.Collections.Add(collection);

            foreach (var number in volumeNumbers)
            {
                GivenVolume(collection, number);
            }

            return collection;
        }

        private void GivenVolume(WorkCollection collection, int number)
        {
            var volume = new Work { Id = _nextId++, Kind = WorkKind.Volume, Number = number, Isbn = $"978000000{collection.Id:000}{number:0}" };
            _seriesWorks.Works.Add(volume);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = collection.Id, WorkId = volume.Id });
        }

        private Work VolumeOf(WorkCollection collection, int number)
        {
            var ids = _seriesWorks.Members.Where(m => m.CollectionId == collection.Id).Select(m => m.WorkId).ToHashSet();

            return _seriesWorks.Works.Single(w => ids.Contains(w.Id) && w.Number == number);
        }

        private Work Pick(ParsedWorkInfo parsedWorkInfo, int number)
        {
            var candidates = _seriesWorks.Works.Where(w => w.Number == number).ToList();

            return _seriesWorks.PickEditionWork(_series, parsedWorkInfo, candidates, new HashSet<int>());
        }

        [Test]
        public void should_pick_edition_of_file_isbn_over_release_language()
        {
            GivenEdition("en", 1);
            var german = GivenEdition("de", 1);
            var info = new ParsedWorkInfo { Languages = new List<Language> { Language.English }, VolumeNumbers = [1], Isbns = new List<string> { VolumeOf(german, 1).Isbn } };

            Pick(info, 1).Should().Be(VolumeOf(german, 1));
        }

        [Test]
        public void should_put_fan_translation_into_selected_edition_without_volume_in_its_language()
        {
            GivenEdition("en", 1);
            var japanese = GivenEdition("ja", 1, 2);
            _series.SelectedCollectionId = japanese.Id;
            var info = new ParsedWorkInfo { Languages = new List<Language> { Language.English }, VolumeNumbers = [2] };

            Pick(info, 2).Should().Be(VolumeOf(japanese, 2));
        }

        [Test]
        public void should_pick_one_edition_for_all_volumes_of_a_file()
        {
            GivenEdition("en", 14, 15, 16);
            var print = GivenEdition("en", 16, 17);
            var info = new ParsedWorkInfo { Languages = new List<Language> { Language.English }, VolumeNumbers = [16, 17], FullVolume = true };

            Pick(info, 16).Should().Be(VolumeOf(print, 16));
            Pick(info, 17).Should().Be(VolumeOf(print, 17));
        }

        [Test]
        public void should_not_split_file_across_editions_that_hold_all_its_volumes()
        {
            var first = GivenEdition("en", 1);
            GivenEdition("en", 1, 2);
            GivenVolume(first, 2);
            var info = new ParsedWorkInfo { Languages = new List<Language> { Language.English }, VolumeNumbers = [1, 2], FullVolume = true };

            var collections = new[] { Pick(info, 1), Pick(info, 2) }.Select(w => _seriesWorks.GetCollections(w).Single().Id);

            collections.Distinct().Should().ContainSingle();
        }

        [Test]
        public void should_put_all_volumes_of_file_into_edition_of_its_isbn()
        {
            var first = GivenEdition("en", 1);
            var second = GivenEdition("en", 1, 2);
            GivenVolume(first, 2);
            var info = new ParsedWorkInfo { Languages = new List<Language> { Language.English }, VolumeNumbers = [1, 2], FullVolume = true, Isbns = new List<string> { VolumeOf(second, 1).Isbn } };

            Pick(info, 1).Should().Be(VolumeOf(second, 1));
            Pick(info, 2).Should().Be(VolumeOf(second, 2));
        }

        [Test]
        public void should_use_tag_language_when_file_name_has_none()
        {
            GivenEdition("ja", 1);
            var english = GivenEdition("en", 1);
            var info = new ParsedWorkInfo { Languages = new List<Language> { Language.Unknown }, FallbackLanguage = Language.English, VolumeNumbers = [1] };

            Pick(info, 1).Should().Be(VolumeOf(english, 1));
        }

        [Test]
        public void should_read_original_language_marker_as_series_original_language()
        {
            var japanese = GivenEdition("ja", 1);
            var english = GivenEdition("en", 1);
            japanese.Monitored = true;
            english.Monitored = true;
            _series.SelectedCollectionId = english.Id;
            _series.OriginalLanguage = Language.Japanese;
            var info = new ParsedWorkInfo { Languages = new List<Language> { Language.Original }, VolumeNumbers = [1] };

            Pick(info, 1).Should().Be(VolumeOf(japanese, 1));
        }

        [Test]
        public void should_read_original_marker_of_folder_or_download_as_series_original_language()
        {
            var japanese = GivenEdition("ja", 1);
            var english = GivenEdition("en", 1);
            japanese.Monitored = true;
            english.Monitored = true;
            _series.SelectedCollectionId = english.Id;
            _series.OriginalLanguage = Language.Japanese;
            var info = new ParsedWorkInfo { Languages = new List<Language> { Language.Unknown }, FallbackLanguage = Language.Original, VolumeNumbers = [1] };

            Pick(info, 1).Should().Be(VolumeOf(japanese, 1));
        }
    }
}
