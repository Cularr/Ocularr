using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Profiles.Editions;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class DefaultCollectionSelectorFixture
    {
        private List<WorkCollection> _collections;
        private List<WorkCollectionMember> _members;

        [SetUp]
        public void Setup()
        {
            _collections = new List<WorkCollection>();
            _members = new List<WorkCollectionMember>();
        }

        private WorkCollection GivenCollection(WorkKind kind, string language, int size, WorkCollectionMedium medium = WorkCollectionMedium.Unknown, string edition = null)
        {
            var collection = new WorkCollection { Id = _collections.Count + 1, Kind = kind, Language = language, Medium = medium, EditionName = edition };

            _collections.Add(collection);
            _members.AddRange(Enumerable.Range(1, size).Select(i => new WorkCollectionMember { CollectionId = collection.Id, WorkId = (collection.Id * 1000) + i }));

            return collection;
        }

        private static EditionProfileItem Item(EditionProfileItemType type, EditionProfileMonitor monitor, params string[] values)
        {
            return new EditionProfileItem(type, values) { Monitor = monitor };
        }

        private static EditionProfileItem Languages(params Language[] languages)
        {
            return Item(EditionProfileItemType.Language, EditionProfileMonitor.FirstAvailable, languages.Select(l => l.Id.ToString()).ToArray());
        }

        private List<WorkCollection> SelectAll(Order ordering, Dictionary<int, int> fileCounts, params EditionProfileItem[] items)
        {
            return SelectAll(SeriesType.Manga, fileCounts, items.Prepend(new EditionProfileItem(EditionProfileItemType.Ordering, ordering.ToString())).ToArray());
        }

        private List<WorkCollection> SelectAll(SeriesType seriesType, Dictionary<int, int> fileCounts, params EditionProfileItem[] items)
        {
            var series = new Series { SeriesType = seriesType, OriginalLanguage = Language.Japanese, Language = Language.English };

            return DefaultCollectionSelector.Select(series, _collections, _members, new EditionProfile { Items = items.ToList() }, fileCounts);
        }

        private WorkCollection Select(Order ordering, List<Language> preferred = null, Dictionary<int, int> fileCounts = null)
        {
            return SelectAll(ordering, fileCounts, Languages(preferred?.ToArray() ?? System.Array.Empty<Language>())).First();
        }

        private List<WorkCollection> SelectVolumes(params EditionProfileItem[] items)
        {
            return SelectAll(Order.Hierarchical, null, items);
        }

        [Test]
        public void hierarchical_should_pick_volume_edition_over_larger_chapter_edition()
        {
            var volumes = GivenCollection(WorkKind.Volume, "en", 113);
            GivenCollection(WorkKind.Chapter, null, 1197);

            Select(Order.Hierarchical).Should().Be(volumes);
        }

        [Test]
        public void sequential_should_pick_chapter_edition_over_larger_volume_edition()
        {
            GivenCollection(WorkKind.Volume, "en", 1500);
            var chapters = GivenCollection(WorkKind.Chapter, null, 1197);

            Select(Order.Sequential).Should().Be(chapters);
        }

        [Test]
        public void hierarchical_should_fall_back_to_chapter_edition_without_volume_edition()
        {
            var chapters = GivenCollection(WorkKind.Chapter, "en", 4);

            Select(Order.Hierarchical).Should().Be(chapters);
        }

        [Test]
        public void chronological_should_pick_magazine_over_larger_editions()
        {
            GivenCollection(WorkKind.Chapter, "ja", 2783);
            var magazine = GivenCollection(WorkKind.Magazine, "ja", 52);

            Select(Order.Chronological).Should().Be(magazine);
        }

        [Test]
        public void chronological_without_magazine_should_pick_largest_edition()
        {
            GivenCollection(WorkKind.Volume, "ja", 10);
            var chapters = GivenCollection(WorkKind.Chapter, "ja", 191);

            Select(Order.Chronological).Should().Be(chapters);
        }

        [Test]
        public void should_prefer_profile_language_within_ordering_kind()
        {
            GivenCollection(WorkKind.Volume, "en", 113);
            var german = GivenCollection(WorkKind.Volume, "de", 75);
            GivenCollection(WorkKind.Chapter, "de", 1197);

            Select(Order.Hierarchical, new List<Language> { Language.German }).Should().Be(german);
        }

        [Test]
        public void should_pick_largest_edition_without_profile_language_match()
        {
            var japanese = GivenCollection(WorkKind.Volume, "ja", 115);
            GivenCollection(WorkKind.Volume, "en", 113);

            Select(Order.Hierarchical, new List<Language> { Language.German }).Should().Be(japanese);
        }

        [Test]
        public void should_prefer_edition_covering_most_files_over_ordering_and_language()
        {
            GivenCollection(WorkKind.Chapter, "en", 1197);
            var german = GivenCollection(WorkKind.Volume, "de", 75);
            var english = GivenCollection(WorkKind.Volume, "en", 113);

            var fileCounts = new Dictionary<int, int> { { german.Id, 12 }, { english.Id, 2 } };

            Select(Order.Sequential, new List<Language> { Language.English }, fileCounts).Should().Be(german);
        }

        [Test]
        public void should_use_ordering_when_editions_cover_same_files()
        {
            var chapters = GivenCollection(WorkKind.Chapter, "en", 1197);
            var volumes = GivenCollection(WorkKind.Volume, "en", 113);

            var fileCounts = new Dictionary<int, int> { { chapters.Id, 20 }, { volumes.Id, 20 } };

            Select(Order.Hierarchical, null, fileCounts).Should().Be(volumes);
            Select(Order.Sequential, null, fileCounts).Should().Be(chapters);
        }

        [Test]
        public void should_ignore_file_counts_without_files()
        {
            var volumes = GivenCollection(WorkKind.Volume, "en", 113);
            GivenCollection(WorkKind.Chapter, "en", 1197);

            Select(Order.Hierarchical, null, new Dictionary<int, int>()).Should().Be(volumes);
        }

        [Test]
        public void should_prefer_original_paperback_of_standard_edition_by_default()
        {
            GivenCollection(WorkKind.Volume, "en", 26, WorkCollectionMedium.Paperback, "Standard Edition");
            GivenCollection(WorkKind.Volume, "ja", 42, WorkCollectionMedium.Digital, "Standard Edition");
            GivenCollection(WorkKind.Volume, "ja", 42, WorkCollectionMedium.Paperback, "Full Color Edition");
            var standard = GivenCollection(WorkKind.Volume, "ja", 34, WorkCollectionMedium.Paperback, "Standard Edition");

            SelectVolumes(new EditionProfile().Items.ToArray()).Should().Equal(standard);
        }

        [Test]
        public void should_use_metadata_language_without_edition_in_original_language()
        {
            GivenCollection(WorkKind.Volume, "de", 42);
            var english = GivenCollection(WorkKind.Volume, "en", 26);

            SelectVolumes(new EditionProfile().Items.ToArray()).Should().Equal(english);
        }

        [Test]
        public void should_decide_by_criteria_order()
        {
            var digital = GivenCollection(WorkKind.Volume, "en", 5, WorkCollectionMedium.Digital);
            var paperback = GivenCollection(WorkKind.Volume, "en", 42, WorkCollectionMedium.Paperback);
            var format = Item(EditionProfileItemType.Format, EditionProfileMonitor.FirstAvailable, "digital");
            var volumes = Item(EditionProfileItemType.MostVolumes, EditionProfileMonitor.FirstAvailable);

            SelectVolumes(format, volumes).Should().Equal(digital);
            SelectVolumes(volumes, format).Should().Equal(paperback);
            SelectVolumes(volumes, format, Item(EditionProfileItemType.Language, EditionProfileMonitor.OneForEach, Language.English.Id.ToString())).Should().Equal(paperback);
        }

        [Test]
        public void should_skip_criteria_that_are_not_allowed()
        {
            GivenCollection(WorkKind.Volume, "en", 5);
            var german = GivenCollection(WorkKind.Volume, "de", 42);
            var language = Languages(Language.English);
            language.Allowed = false;

            SelectVolumes(language).Should().Equal(german);
        }

        [Test]
        public void one_for_each_should_return_best_edition_of_every_value()
        {
            var digital = GivenCollection(WorkKind.Volume, "ja", 5, WorkCollectionMedium.Digital);
            GivenCollection(WorkKind.Volume, "ja", 10, WorkCollectionMedium.Paperback);
            var paperback = GivenCollection(WorkKind.Volume, "ja", 42, WorkCollectionMedium.Paperback);
            GivenCollection(WorkKind.Volume, "en", 50, WorkCollectionMedium.Paperback);

            SelectVolumes(Languages(Language.Japanese),
                Item(EditionProfileItemType.MostVolumes, EditionProfileMonitor.FirstAvailable),
                Item(EditionProfileItemType.Format, EditionProfileMonitor.OneForEach, "digital", "hardcover", "paperback")).Should().Equal(digital, paperback);
        }

        [Test]
        public void others_should_match_editions_without_listed_value()
        {
            var plain = GivenCollection(WorkKind.Volume, "ja", 42);
            var color = GivenCollection(WorkKind.Volume, "ja", 10, WorkCollectionMedium.Digital, "Full COLOR Edition");

            SelectVolumes(Item(EditionProfileItemType.Edition, EditionProfileMonitor.OneForEach, "Color", EditionProfileItem.Others)).Should().Equal(color, plain);
        }

        [Test]
        public void all_should_return_every_matching_edition_with_the_best_first()
        {
            var paperback = GivenCollection(WorkKind.Volume, "en", 42, WorkCollectionMedium.Paperback);
            var digital = GivenCollection(WorkKind.Volume, "en", 5, WorkCollectionMedium.Digital);
            GivenCollection(WorkKind.Volume, "de", 42, WorkCollectionMedium.Digital);

            SelectVolumes(Item(EditionProfileItemType.Language, EditionProfileMonitor.All, Language.English.Id.ToString()),
                Item(EditionProfileItemType.Format, EditionProfileMonitor.FirstAvailable, "digital")).Should().Equal(digital, paperback);
        }

        [Test]
        public void all_without_values_should_return_every_edition()
        {
            GivenCollection(WorkKind.Volume, "en", 42);
            GivenCollection(WorkKind.Volume, "de", 5);
            GivenCollection(WorkKind.Chapter, "ja", 500);

            SelectVolumes(Item(EditionProfileItemType.Language, EditionProfileMonitor.All)).Should().HaveCount(2);
        }

        [TestCase(SeriesType.Manga, 1)]
        [TestCase(SeriesType.Manhwa, 2)]
        [TestCase(SeriesType.Magazine, 3)]
        public void default_profile_should_order_by_series_type(SeriesType seriesType, int expected)
        {
            GivenCollection(WorkKind.Volume, "en", 10);
            GivenCollection(WorkKind.Chapter, "ja", 100);
            GivenCollection(WorkKind.Magazine, "en", 50);

            SelectAll(seriesType, null, new EditionProfile().Items.ToArray()).Should().ContainSingle().Which.Id.Should().Be(expected);
        }

        [Test]
        public void should_use_next_ordering_when_first_is_missing()
        {
            GivenCollection(WorkKind.Chapter, "ja", 100);
            var volumes = GivenCollection(WorkKind.Volume, "en", 10);

            SelectAll(SeriesType.Magazine, null, Item(EditionProfileItemType.Ordering, EditionProfileMonitor.FirstAvailable, "chronological", "hierarchical", "sequential")).Should().Equal(volumes);
        }
    }
}
