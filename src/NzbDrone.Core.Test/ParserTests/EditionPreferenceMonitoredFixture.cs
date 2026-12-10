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
    public class EditionPreferenceMonitoredFixture : CoreTest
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

        private Work Pick(ParsedWorkInfo parsedWorkInfo, int number)
        {
            var candidates = _seriesWorks.Works.Where(w => w.Number == number).ToList();

            return _seriesWorks.PickEditionWork(_series, parsedWorkInfo, candidates, new HashSet<int>());
        }

        private static ParsedWorkInfo FileIn(Language language, params int[] volumeNumbers)
        {
            return new ParsedWorkInfo { Languages = new List<Language> { language }, VolumeNumbers = volumeNumbers.ToList(), FullVolume = true };
        }

        [Test]
        public void should_pick_the_one_monitored_edition_whatever_the_file_language()
        {
            GivenEdition("en", false, 1);
            var japanese = GivenEdition("ja", true, 1);

            Pick(FileIn(Language.English, 1), 1).Should().Be(VolumeOf(japanese, 1));
        }

        [Test]
        public void should_pick_by_language_among_several_monitored_editions()
        {
            GivenEdition("ja", true, 1);
            var english = GivenEdition("en", true, 1);
            GivenEdition("de", false, 1);
            _series.SelectedCollectionId = 1;

            Pick(FileIn(Language.English, 1), 1).Should().Be(VolumeOf(english, 1));
        }

        [Test]
        public void should_pick_selected_edition_when_none_is_monitored()
        {
            GivenEdition("en", false, 1);
            var japanese = GivenEdition("ja", false, 1);
            _series.SelectedCollectionId = japanese.Id;

            Pick(FileIn(Language.English, 1), 1).Should().Be(VolumeOf(japanese, 1));
        }

        [Test]
        public void should_use_existing_order_when_none_is_monitored_and_selected_lacks_the_volume()
        {
            var japanese = GivenEdition("ja", false, 1);
            GivenEdition("en", false, 2);
            var german = GivenEdition("de", false, 2);
            _series.SelectedCollectionId = japanese.Id;

            Pick(FileIn(Language.German, 2), 2).Should().Be(VolumeOf(german, 2));
        }

        [Test]
        public void should_ignore_monitored_edition_without_the_volume()
        {
            GivenEdition("ja", true, 1);
            var english = GivenEdition("en", false, 1, 2);
            GivenEdition("de", false, 2);
            _series.SelectedCollectionId = english.Id;

            Pick(FileIn(Language.German, 2), 2).Should().Be(VolumeOf(english, 2));
        }

        [Test]
        public void should_put_multi_volume_file_into_monitored_edition_with_all_its_volumes()
        {
            GivenEdition("en", false, 1, 2);
            var japanese = GivenEdition("ja", true, 1, 2);

            Pick(FileIn(Language.English, 1, 2), 1).Should().Be(VolumeOf(japanese, 1));
            Pick(FileIn(Language.English, 1, 2), 2).Should().Be(VolumeOf(japanese, 2));
        }

        [Test]
        public void should_prefer_monitored_edition_for_dated_chapters()
        {
            var english = new WorkCollection { Id = 1, Kind = WorkKind.Chapter, Language = "en", Monitored = false };
            var japanese = new WorkCollection { Id = 2, Kind = WorkKind.Chapter, Language = "ja", Monitored = true };
            _seriesWorks.Collections.AddRange(new[] { english, japanese });
            var enChapter = new Work { Id = 1, Kind = WorkKind.Chapter, Number = 1 };
            var jaChapter = new Work { Id = 2, Kind = WorkKind.Chapter, Number = 1 };
            _seriesWorks.Works.AddRange(new[] { enChapter, jaChapter });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = english.Id, WorkId = enChapter.Id });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = japanese.Id, WorkId = jaChapter.Id });

            var info = new ParsedWorkInfo { Languages = new List<Language> { Language.English } };

            _seriesWorks.PreferEdition(_series, info, new List<Work> { enChapter, jaChapter }).Should().BeEquivalentTo(new[] { jaChapter });
        }
    }
}
