using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Editions;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class EditionSelectionFromDiskFixture : CoreTest<EditionSelectionService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private List<Language> _preferred;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                .With(s => s.Id = 1)
                .With(s => s.Ordering = Order.Hierarchical)
                .With(s => s.SelectedCollectionId = 1)
                .With(s => s.AddOptions = new AddSeriesOptions { Monitor = MonitorTypes.All })
                .Build();

            _seriesWorks = new SeriesWorks();
            _preferred = new List<Language>();

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);

            Mocker.GetMock<IEditionProfileService>()
                  .Setup(s => s.GetOrDefault(It.IsAny<int>()))
                  .Returns(() => new EditionProfile { Items = new List<EditionProfileItem> { new(EditionProfileItemType.Language, _preferred.Select(l => l.Id.ToString()).ToArray()) } });
        }

        private WorkCollection GivenEdition(string language, int first, int last)
        {
            var collection = new WorkCollection { Id = _seriesWorks.Collections.Count + 1, Kind = WorkKind.Volume, Language = language };
            _seriesWorks.Collections.Add(collection);

            for (var number = first; number <= last; number++)
            {
                var volume = new Work { Id = _seriesWorks.Works.Count + 1, SeriesId = 1, Kind = WorkKind.Volume, Number = number };
                _seriesWorks.Works.Add(volume);
                _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = collection.Id, WorkId = volume.Id });
            }

            return collection;
        }

        private LocalWork FileOf(WorkCollection picked, int number, Language language)
        {
            var ids = _seriesWorks.GetMemberIds(picked.Id);
            var volume = _seriesWorks.Works.Single(w => ids.Contains(w.Id) && w.Number == number);

            return new LocalWork { Series = _series, Works = new List<Work> { volume }, Languages = new List<Language> { language }, LanguageDetected = true };
        }

        [Test]
        public void should_select_edition_most_files_belong_to_when_editions_hold_the_same_volumes()
        {
            var japanese = GivenEdition("ja", 1, 9);
            var english = GivenEdition("en", 1, 9);
            var files = Enumerable.Range(1, 6).Select(n => FileOf(japanese, n, Language.English))
                .Concat(new[] { FileOf(japanese, 7, Language.Japanese), FileOf(japanese, 8, Language.Japanese) })
                .ToList();

            Subject.SelectFromDisk(_series, files).Should().BeTrue();

            _series.SelectedCollectionId.Should().Be(english.Id);
            Mocker.GetMock<ISeriesService>().Verify(s => s.UpdateSeries(_series, It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_break_tie_by_edition_holding_more_of_the_files_volumes()
        {
            var japanese = GivenEdition("ja", 1, 3);
            var english = GivenEdition("en", 1, 9);
            _preferred.Add(Language.Japanese);
            var files = new List<LocalWork> { FileOf(japanese, 2, Language.Japanese), FileOf(english, 8, Language.English) };

            Subject.SelectFromDisk(_series, files).Should().BeTrue();

            _series.SelectedCollectionId.Should().Be(english.Id);
        }

        [Test]
        public void should_break_remaining_tie_by_language_preference()
        {
            var japanese = GivenEdition("ja", 1, 9);
            var german = GivenEdition("de", 1, 9);
            _preferred.Add(Language.German);
            var files = new List<LocalWork> { FileOf(japanese, 1, Language.Japanese), FileOf(japanese, 2, Language.German) };

            Subject.SelectFromDisk(_series, files).Should().BeTrue();

            _series.SelectedCollectionId.Should().Be(german.Id);
        }

        [Test]
        public void should_select_edition_with_most_volumes_over_matching_medium_when_no_edition_matches_the_language()
        {
            var japanese = GivenEdition("ja", 1, 6);
            var english = GivenEdition("en", 1, 5);
            english.Medium = WorkCollectionMedium.Digital;
            _series.SelectedCollectionId = english.Id;
            var files = Enumerable.Range(1, 3).Select(n => FileOf(english, n, Language.Spanish)).ToList();
            files.ForEach(f => f.Quality = new QualityModel(Quality.DigitalHQ) { SourceDetectionSource = QualityDetectionSource.Name });

            Subject.SelectFromDisk(_series, files).Should().BeTrue();

            _series.SelectedCollectionId.Should().Be(japanese.Id);
        }

        [Test]
        public void should_not_change_selection_for_chapter_files()
        {
            GivenEdition("ja", 1, 9);
            GivenEdition("en", 1, 9);
            var chapter = new Work { Id = 100, SeriesId = 1, Kind = WorkKind.Chapter, Number = 1 };
            var files = new List<LocalWork> { new() { Series = _series, Works = new List<Work> { chapter }, Languages = new List<Language> { Language.English } } };

            Subject.SelectFromDisk(_series, files).Should().BeFalse();

            _series.SelectedCollectionId.Should().Be(1);
            Mocker.GetMock<ISeriesService>().Verify(s => s.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_not_update_when_files_belong_to_selected_edition()
        {
            var japanese = GivenEdition("ja", 1, 9);
            GivenEdition("en", 1, 9);

            Subject.SelectFromDisk(_series, new List<LocalWork> { FileOf(japanese, 1, Language.Japanese) }).Should().BeFalse();

            Mocker.GetMock<ISeriesService>().Verify(s => s.UpdateSeries(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());
        }

        [TestCase(true, true)]
        [TestCase(false, false)]
        public void should_monitor_edition_on_disk_next_to_several_editions_of_profile(bool germanMonitored, bool monitored)
        {
            GivenEdition("ja", 1, 9).Monitored = true;
            GivenEdition("de", 1, 8).Monitored = germanMonitored;
            var english = GivenEdition("en", 1, 6);

            Subject.SelectFromDisk(_series, new List<LocalWork> { FileOf(english, 1, Language.English) }).Should().BeTrue();

            english.Monitored.Should().Be(monitored);
        }

        [Test]
        public void should_select_edition_of_fractional_volume_files()
        {
            var japanese = GivenEdition("ja", 21, 21);
            var english = GivenEdition("en", 21, 21);

            foreach (var collection in new[] { japanese, english })
            {
                var special = new Work { Id = _seriesWorks.Works.Count + 1, SeriesId = 1, Kind = WorkKind.Volume, Number = 21.5m };
                _seriesWorks.Works.Add(special);
                _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = collection.Id, WorkId = special.Id });
            }

            var file = new LocalWork { Series = _series, Works = new List<Work> { _seriesWorks.Works[2] }, Languages = new List<Language> { Language.English }, LanguageDetected = true };

            Subject.SelectFromDisk(_series, new List<LocalWork> { file }).Should().BeTrue();

            _series.SelectedCollectionId.Should().Be(english.Id);
        }
    }
}
