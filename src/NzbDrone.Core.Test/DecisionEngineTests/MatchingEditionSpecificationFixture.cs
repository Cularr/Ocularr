using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class MatchingEditionSpecificationFixture : CoreTest<MatchingEditionSpecification>
    {
        private SeriesWorks _seriesWorks;
        private Series _series;
        private Work _englishVolume;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, OriginalLanguage = Language.Japanese };
            _englishVolume = new Work { Id = 1, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 };
            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { _englishVolume, new Work { Id = 2, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 } },
                Collections = new List<WorkCollection>
                {
                    new WorkCollection { Id = 1, Kind = WorkKind.Volume, Language = "en" },
                    new WorkCollection { Id = 2, Kind = WorkKind.Volume, Language = "ja", Monitored = true }
                },
                Members = new List<WorkCollectionMember>
                {
                    new WorkCollectionMember { CollectionId = 1, WorkId = 1 },
                    new WorkCollectionMember { CollectionId = 2, WorkId = 2 }
                }
            };

            Mocker.GetMock<IConfigService>().SetupGet(s => s.EditionImportMode).Returns(EditionImportMode.MatchingEdition);
        }

        private RemoteWork ReleaseIn(Language language)
        {
            return new RemoteWork
            {
                Series = _series,
                SeriesWorks = _seriesWorks,
                Works = new List<Work> { _englishVolume },
                Languages = new List<Language> { language },
                ParsedWorkInfo = new ParsedWorkInfo { VolumeNumbers = [1], FullVolume = true, Languages = new List<Language> { language } },
                Release = new ReleaseInfo { Title = "Series Title v01" }
            };
        }

        [Test]
        public void should_accept_release_in_language_of_an_edition()
        {
            Subject.IsSatisfiedBy(ReleaseIn(Language.English), new ReleaseDecisionInformation()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_release_without_edition_in_its_language()
        {
            var decision = Subject.IsSatisfiedBy(ReleaseIn(Language.Spanish), new ReleaseDecisionInformation());

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.NoMatchingEdition);
        }

        [TestCase(21.5, null, "en", true)]
        [TestCase(null, "Special", "en", true)]
        [TestCase(21.5, null, "es", false)]
        [TestCase(null, "Special", "es", false)]
        public void should_check_special_volume_against_its_own_edition(double? number, string label, string releaseLanguage, bool accepted)
        {
            var special = new Work { Id = 3, SeriesId = 1, Kind = WorkKind.Volume, Number = (decimal?)number, NumberLabel = label };
            _seriesWorks.Works.Add(special);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 1, WorkId = special.Id });
            var release = ReleaseIn(IsoLanguages.Find(releaseLanguage).Language);
            release.Works = new List<Work> { special };
            release.ParsedWorkInfo.VolumeNumbers = [];

            Subject.IsSatisfiedBy(release, new ReleaseDecisionInformation()).Accepted.Should().Be(accepted);
        }

        [Test]
        public void should_accept_any_release_when_importing_into_monitored_edition()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.EditionImportMode).Returns(EditionImportMode.MonitoredEdition);

            Subject.IsSatisfiedBy(ReleaseIn(Language.Spanish), new ReleaseDecisionInformation()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_use_language_of_release_over_parsed_language()
        {
            var release = ReleaseIn(Language.Spanish);
            release.ParsedWorkInfo.Languages = new List<Language> { Language.English };

            Subject.IsSatisfiedBy(release, new ReleaseDecisionInformation()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_untagged_release_that_fell_back_to_original_language()
        {
            var release = ReleaseIn(Language.Japanese);
            release.ParsedWorkInfo.Languages = new List<Language> { Language.Unknown };

            Subject.IsSatisfiedBy(release, new ReleaseDecisionInformation()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_release_with_indexer_language_without_edition()
        {
            var release = ReleaseIn(Language.Japanese);
            release.ParsedWorkInfo.Languages = new List<Language> { Language.Unknown };
            release.Release.Languages = new List<Language> { Language.Japanese };

            Subject.IsSatisfiedBy(release, new ReleaseDecisionInformation()).Accepted.Should().BeFalse();
        }
    }
}
