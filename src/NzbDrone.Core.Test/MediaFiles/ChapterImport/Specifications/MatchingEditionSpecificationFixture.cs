using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class MatchingEditionSpecificationFixture : CoreTest<MatchingEditionSpecification>
    {
        private SeriesWorks _seriesWorks;
        private Series _series;
        private int _nextId;

        [SetUp]
        public void Setup()
        {
            _seriesWorks = new SeriesWorks();
            _series = new Series { Id = 1, OriginalLanguage = Language.Japanese };
            _nextId = 1;

            Mocker.GetMock<IConfigService>().SetupGet(s => s.EditionImportMode).Returns(EditionImportMode.MatchingEdition);
        }

        private WorkCollection GivenEdition(string language, params int[] volumeNumbers)
        {
            var collection = new WorkCollection { Id = _seriesWorks.Collections.Count + 1, Kind = WorkKind.Volume, Language = language };
            _seriesWorks.Collections.Add(collection);

            foreach (var number in volumeNumbers)
            {
                var volume = new Work { Id = _nextId++, SeriesId = 1, Kind = WorkKind.Volume, Number = number };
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

        private LocalWork FileIn(Language language, params Work[] works)
        {
            return new LocalWork { Series = _series, SeriesWorks = _seriesWorks, Works = works.ToList(), Languages = new List<Language> { language }, LanguageDetected = true };
        }

        [Test]
        public void should_accept_file_of_edition_language()
        {
            var english = GivenEdition("en", 1);

            Subject.IsSatisfiedBy(FileIn(Language.English, VolumeOf(english, 1)), null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_file_without_edition_in_its_language()
        {
            var english = GivenEdition("en", 1);
            GivenEdition("ja", 1);

            var decision = Subject.IsSatisfiedBy(FileIn(Language.Spanish, VolumeOf(english, 1)), null);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(ImportRejectionReason.NoMatchingEdition);
        }

        [Test]
        public void should_reject_file_when_edition_of_its_language_lacks_the_volume()
        {
            GivenEdition("de", 1, 2);
            var english = GivenEdition("en", 1, 2, 3, 4, 5);

            Subject.IsSatisfiedBy(FileIn(Language.German, VolumeOf(english, 5)), null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_untagged_file_in_edition_of_original_language()
        {
            var japanese = GivenEdition("ja", 1);
            GivenEdition("en", 1);

            Subject.IsSatisfiedBy(FileIn(Language.Original, VolumeOf(japanese, 1)), null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_volume_whose_edition_has_no_language()
        {
            var unknown = GivenEdition(null, 1);

            Subject.IsSatisfiedBy(FileIn(Language.Spanish, VolumeOf(unknown, 1)), null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_volume_without_edition()
        {
            var volume = new Work { Id = 99, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 };
            _seriesWorks.Works.Add(volume);

            Subject.IsSatisfiedBy(FileIn(Language.Spanish, volume), null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_chapter_file()
        {
            GivenEdition("en", 1);
            var chapter = new Work { Id = 98, SeriesId = 1, Kind = WorkKind.Chapter, Number = 1 };

            Subject.IsSatisfiedBy(FileIn(Language.Spanish, chapter), null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_untagged_file_whose_language_came_from_the_assigned_translation()
        {
            GivenEdition("ja", 1);
            var english = GivenEdition("en", 1);
            var localWork = FileIn(Language.English, VolumeOf(english, 1));
            localWork.LanguageDetected = false;

            Subject.IsSatisfiedBy(localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_file_whose_parsed_isbn_belongs_to_the_assigned_volume()
        {
            var english = GivenEdition("en", 1);
            VolumeOf(english, 1).Isbn = "9780000000001";
            var localWork = FileIn(Language.Spanish, VolumeOf(english, 1));
            localWork.FileChapterInfo = new ParsedWorkInfo { Isbns = new List<string> { "9780000000001" } };

            Subject.IsSatisfiedBy(localWork, null).Accepted.Should().BeTrue();
        }

        [TestCase(21.5, null, "en", true)]
        [TestCase(null, "Special", "en", true)]
        [TestCase(21.5, null, "es", false)]
        [TestCase(null, "Special", "es", false)]
        public void should_check_special_volume_against_its_own_edition(double? number, string label, string fileLanguage, bool accepted)
        {
            var english = GivenEdition("en", 1);
            GivenEdition("ja", 1);
            var special = new Work { Id = 97, SeriesId = 1, Kind = WorkKind.Volume, Number = (decimal?)number, NumberLabel = label };
            _seriesWorks.Works.Add(special);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = english.Id, WorkId = special.Id });

            Subject.IsSatisfiedBy(FileIn(IsoLanguages.Find(fileLanguage).Language, special), null).Accepted.Should().Be(accepted);
        }

        [Test]
        public void should_accept_any_file_when_importing_into_monitored_edition()
        {
            var english = GivenEdition("en", 1);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.EditionImportMode).Returns(EditionImportMode.MonitoredEdition);

            Subject.IsSatisfiedBy(FileIn(Language.Spanish, VolumeOf(english, 1)), null).Accepted.Should().BeTrue();
        }
    }
}
