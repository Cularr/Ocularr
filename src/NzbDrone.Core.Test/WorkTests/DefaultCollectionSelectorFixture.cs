using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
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

        private WorkCollection GivenCollection(WorkKind kind, string language, int size)
        {
            var collection = new WorkCollection { Id = _collections.Count + 1, Kind = kind, Language = language };

            _collections.Add(collection);
            _members.AddRange(Enumerable.Range(1, size).Select(i => new WorkCollectionMember { CollectionId = collection.Id, WorkId = (collection.Id * 1000) + i }));

            return collection;
        }

        private WorkCollection Select(Order ordering, List<Language> preferred = null, Dictionary<int, int> fileCounts = null)
        {
            return DefaultCollectionSelector.Select(ordering, _collections, _members, preferred ?? new List<Language>(), fileCounts);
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
    }
}
