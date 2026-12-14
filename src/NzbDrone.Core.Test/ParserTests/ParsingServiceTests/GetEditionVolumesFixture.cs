using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetEditionVolumesFixture : CoreTest<ParsingService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private int _nextId;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series" };
            _seriesWorks = new SeriesWorks();
            _nextId = 0;
        }

        private WorkCollection GivenCollection(string editionName, string language = "en")
        {
            var collection = new WorkCollection { Id = ++_nextId, SeriesId = 1, Kind = WorkKind.Volume, Language = language, EditionName = editionName, ForeignCollectionId = Guid.NewGuid() };
            _seriesWorks.Collections.Add(collection);

            return collection;
        }

        private Work GivenVolume(WorkCollection collection, string isbn, int number = 1)
        {
            var work = new Work { Id = ++_nextId, SeriesId = 1, Kind = WorkKind.Volume, Number = number, Isbn = isbn };
            _seriesWorks.Works.Add(work);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = collection.Id, WorkId = work.Id });

            return work;
        }

        [Test]
        public void should_put_file_into_edition_of_its_language_when_importing_into_matching_edition()
        {
            var japanese = GivenCollection(null, "ja");
            japanese.Monitored = true;
            _series.SelectedCollectionId = japanese.Id;
            GivenVolume(japanese, null);
            var english = GivenVolume(GivenCollection(null), null);
            var info = new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumbers = [1], FullVolume = true, Languages = new List<Language> { Language.English } };

            Mocker.GetMock<IConfigService>().SetupGet(s => s.EditionImportMode).Returns(EditionImportMode.MatchingEdition);

            Subject.GetWorks(info, _series, _seriesWorks).Should().Equal(english);
        }

        [Test]
        public void should_keep_collected_edition_volume_matching_isbn_of_plain_file_name()
        {
            GivenVolume(GivenCollection(null), "9780000000011");
            var omnibus = GivenVolume(GivenCollection("Omnibus Edition"), "9780000000028");
            var info = new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumbers = [1], FullVolume = true, Languages = new List<Language> { Language.English }, Isbns = new List<string> { "9780000000028" } };

            Subject.GetWorks(info, _series, _seriesWorks).Should().Equal(omnibus);
        }

        [Test]
        public void should_keep_multi_volume_file_in_one_edition_when_isbn_matches_other_edition()
        {
            var full = GivenCollection(null);
            var first = GivenVolume(full, null, 16);
            var second = GivenVolume(full, null, 17);
            GivenVolume(GivenCollection("Special Edition"), "9780000000011", 16);
            var info = new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumbers = [16, 17], FullVolume = true, Languages = new List<Language> { Language.English }, Isbns = new List<string> { "9780000000011" } };

            Subject.GetWorks(info, _series, _seriesWorks).Should().BeEquivalentTo(new[] { first, second });
        }

        [Test]
        public void should_keep_multi_volume_file_in_collected_edition_when_isbn_matches_one_of_its_volumes()
        {
            var standard = GivenCollection(null);
            GivenVolume(standard, null, 1);
            GivenVolume(standard, null, 2);
            var omnibus = GivenCollection("Omnibus Edition");
            var first = GivenVolume(omnibus, "9780000000011", 1);
            var second = GivenVolume(omnibus, null, 2);
            var info = new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumbers = [1, 2], FullVolume = true, Languages = new List<Language> { Language.English }, Isbns = new List<string> { "9780000000011" } };

            Subject.GetWorks(info, _series, _seriesWorks).Should().BeEquivalentTo(new[] { first, second });
        }

        [Test]
        public void should_keep_multi_volume_file_in_isbn_edition_when_another_volume_holds_the_same_chapters()
        {
            var standard = GivenCollection(null);
            var first = GivenVolume(standard, "9780000000011", 1);
            var second = GivenVolume(standard, null, 2);
            var hardcover = GivenVolume(GivenCollection("Hardcover"), null, 1);
            GivenChapters(first, 1, 2);
            GivenChapters(second, 3, 4);
            _seriesWorks.Bindings.AddRange(_seriesWorks.GetChildren(first).Concat(_seriesWorks.GetChildren(second)).Select(c => new WorkBinding { SeriesId = 1, ParentWorkId = hardcover.Id, ChildWorkId = c.Id }));
            var info = new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumbers = [1, 2], FullVolume = true, Languages = new List<Language> { Language.English }, Isbns = new List<string> { "9780000000011" } };

            Subject.GetWorks(info, _series, _seriesWorks).Should().BeEquivalentTo(new[] { first, second });
        }

        [Test]
        public void should_pick_one_edition_for_multi_volume_file_among_editions_left_by_the_volume_filter()
        {
            var omnibus = GivenCollection("Omnibus Edition");
            GivenVolume(omnibus, null, 2);
            GivenVolume(omnibus, null, 3);
            _series.SelectedCollectionId = omnibus.Id;
            var french = GivenCollection(null, "fr");
            var second = GivenVolume(french, null, 2);
            var third = GivenVolume(french, null, 3);
            GivenVolume(GivenCollection(null, "de"), null, 3);
            var info = new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumbers = [2, 3], FullVolume = true, Languages = new List<Language> { Language.German } };

            Subject.GetWorks(info, _series, _seriesWorks).Should().BeEquivalentTo(new[] { second, third });
        }

        [Test]
        public void should_keep_multi_volume_file_in_selected_edition_holding_all_its_volumes()
        {
            var standard = GivenCollection(null);
            var first = GivenVolume(standard, null, 1);
            var second = GivenVolume(standard, null, 2);
            var deluxe = GivenVolume(GivenCollection("Hardcover"), null, 1);
            _series.SelectedCollectionId = standard.Id;
            GivenChapters(first, 1, 2);
            GivenChapters(second, 3, 4);
            _seriesWorks.Bindings.AddRange(_seriesWorks.GetChildren(first).Concat(_seriesWorks.GetChildren(second)).Select(c => new WorkBinding { SeriesId = 1, ParentWorkId = deluxe.Id, ChildWorkId = c.Id }));
            var info = new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumbers = [1, 2], FullVolume = true, Languages = new List<Language> { Language.English } };

            Subject.GetWorks(info, _series, _seriesWorks).Should().BeEquivalentTo(new[] { first, second });
        }

        [TestCase(WorkCollectionMedium.Digital)]
        [TestCase(WorkCollectionMedium.Paperback)]
        public void should_prefer_edition_of_release_medium(WorkCollectionMedium medium)
        {
            GivenVolume(GivenMediumCollection(medium == WorkCollectionMedium.Digital ? WorkCollectionMedium.Paperback : WorkCollectionMedium.Digital), null);
            var expected = GivenVolume(GivenMediumCollection(medium), null);
            var info = GivenMediumRelease(medium == WorkCollectionMedium.Digital ? Quality.DigitalMQ : Quality.RetailMQ, QualityDetectionSource.Name, 1);

            Subject.GetWorks(info, _series, _seriesWorks).Should().Equal(expected);
        }

        [Test]
        public void should_prefer_digital_edition_for_multi_volume_digital_release()
        {
            var paperback = GivenMediumCollection(WorkCollectionMedium.Paperback);
            GivenVolume(paperback, null, 1);
            GivenVolume(paperback, null, 2);
            var digital = GivenMediumCollection(WorkCollectionMedium.Digital);
            var first = GivenVolume(digital, null, 1);
            var second = GivenVolume(digital, null, 2);

            Subject.GetWorks(GivenMediumRelease(Quality.DigitalMQ, QualityDetectionSource.Name, 1, 2), _series, _seriesWorks).Should().BeEquivalentTo(new[] { first, second });
        }

        [Test]
        public void should_keep_selected_edition_when_source_comes_from_extension()
        {
            GivenVolume(GivenMediumCollection(WorkCollectionMedium.Paperback), null);
            var digital = GivenMediumCollection(WorkCollectionMedium.Digital);
            var expected = GivenVolume(digital, null);
            _series.SelectedCollectionId = digital.Id;

            Subject.GetWorks(GivenMediumRelease(Quality.ScanLQ, QualityDetectionSource.Extension, 1), _series, _seriesWorks).Should().Equal(expected);
        }

        private WorkCollection GivenMediumCollection(WorkCollectionMedium medium)
        {
            var collection = GivenCollection(null);
            collection.Medium = medium;

            return collection;
        }

        private static ParsedWorkInfo GivenMediumRelease(Quality quality, QualityDetectionSource detectionSource, params int[] volumes)
        {
            return new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumbers = volumes.ToList(), FullVolume = true, Languages = new List<Language> { Language.English }, Quality = new QualityModel(quality) { SourceDetectionSource = detectionSource } };
        }

        private void GivenChapters(Work volume, params int[] numbers)
        {
            foreach (var number in numbers)
            {
                var chapter = new Work { Id = ++_nextId, SeriesId = 1, Kind = WorkKind.Chapter, Number = number };
                _seriesWorks.Works.Add(chapter);
                _seriesWorks.Bindings.Add(new WorkBinding { SeriesId = 1, ParentWorkId = volume.Id, ChildWorkId = chapter.Id });
            }
        }
    }
}
