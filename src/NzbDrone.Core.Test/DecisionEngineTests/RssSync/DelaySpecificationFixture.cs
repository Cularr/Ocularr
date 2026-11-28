using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.WorkTests;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class DelaySpecificationFixture : CoreTest<DelaySpecification>
    {
        private QualityProfile _profile;
        private DelayProfile _delayProfile;
        private RemoteWork _remoteWork;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenOwnFileCoverage();

            _profile = Builder<QualityProfile>.CreateNew()
                                       .Build();

            _delayProfile = Builder<DelayProfile>.CreateNew()
                                                 .With(d => d.PreferredProtocol = DownloadProtocol.Usenet)
                                                 .Build();

            var series = Builder<Series>.CreateNew()
                                        .With(s => s.QualityProfile = _profile)
                                        .Build();

            _remoteWork = Builder<RemoteWork>.CreateNew()
                                             .With(r => r.Series = series)
                                             .Build();

            _profile.Items = new List<QualityProfileQualityItem>();
            _profile.Items.Add(new QualityProfileQualityItem { Allowed = true, Quality = Quality.ScanMQ });
            _profile.Items.Add(new QualityProfileQualityItem { Allowed = true, Quality = Quality.RetailMQ });
            _profile.Items.Add(new QualityProfileQualityItem { Allowed = true, Quality = Quality.HybridMQ });

            _profile.Cutoff = Quality.RetailMQ.Id;

            _remoteWork.ParsedWorkInfo = new ParsedWorkInfo();
            _remoteWork.Release = new ReleaseInfo();
            _remoteWork.Release.DownloadProtocol = DownloadProtocol.Usenet;

            _remoteWork.Works = Builder<Work>.CreateListOfSize(1).Build().ToList();
            _remoteWork.Works.First().FileState = WorkFileState.Missing;

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(_delayProfile);

            Mocker.GetMock<IPendingReleaseService>()
                  .Setup(s => s.GetPendingRemoteWorks(It.IsAny<int>()))
                  .Returns(new List<RemoteWork>());
        }

        private void GivenExistingFile(QualityModel quality, Language language)
        {
            _remoteWork.Works.First().FileState = WorkFileState.Direct;

            _remoteWork.Works.First().FileState = WorkFileState.Direct;
            _remoteWork.Works.First().WorkFiles = new List<WorkFile>
            {
                new WorkFile
                {
                    Quality = quality,
                    Languages = new List<Language> { language },
                    SceneName = "Series.Title.S01E01.720p.HDTV.x264-Ocularr"
                }
            };
        }

        private void GivenUpgradeForExistingFile()
        {
            Mocker.GetMock<IUpgradableSpecification>()
                  .Setup(s => s.IsUpgradable(It.IsAny<QualityProfile>(), It.IsAny<QualityModel>(), It.IsAny<List<CustomFormat>>(), It.IsAny<QualityModel>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(UpgradeableRejectReason.None);
        }

        [Test]
        public void should_be_true_when_user_invoked_search()
        {
            Subject.IsSatisfiedBy(new RemoteWork(), new ReleaseDecisionInformation(false, new SingleChapterSearchCriteria { UserInvokedSearch = true })).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_when_system_invoked_search_and_release_is_younger_than_delay()
        {
            _remoteWork.ParsedWorkInfo.Quality = new QualityModel(Quality.ScanLQ);
            _remoteWork.Release.PublishDate = DateTime.UtcNow;

            _delayProfile.UsenetDelay = 720;

            Subject.IsSatisfiedBy(_remoteWork, new ReleaseDecisionInformation(false, new SingleChapterSearchCriteria())).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_true_when_profile_does_not_have_a_delay()
        {
            _delayProfile.UsenetDelay = 0;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_when_quality_and_language_is_last_allowed_in_profile_and_bypass_disabled()
        {
            _remoteWork.Release.PublishDate = DateTime.UtcNow;
            _remoteWork.ParsedWorkInfo.Quality = new QualityModel(Quality.HybridMQ);
            _remoteWork.ParsedWorkInfo.Languages = new List<Language> { Language.French };

            _delayProfile.UsenetDelay = 720;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_true_when_quality_and_language_is_last_allowed_in_profile_and_bypass_enabled()
        {
            _delayProfile.UsenetDelay = 720;
            _delayProfile.BypassIfHighestQuality = true;

            _remoteWork.Release.PublishDate = DateTime.UtcNow;
            _remoteWork.ParsedWorkInfo.Quality = new QualityModel(Quality.HybridMQ);
            _remoteWork.ParsedWorkInfo.Languages = new List<Language> { Language.French };

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_when_release_is_older_than_delay()
        {
            _remoteWork.ParsedWorkInfo.Quality = new QualityModel(Quality.ScanMQ);
            _remoteWork.Release.PublishDate = DateTime.UtcNow.AddHours(-10);

            _delayProfile.UsenetDelay = 60;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_when_release_is_younger_than_delay()
        {
            _remoteWork.ParsedWorkInfo.Quality = new QualityModel(Quality.ScanLQ);
            _remoteWork.Release.PublishDate = DateTime.UtcNow;

            _delayProfile.UsenetDelay = 720;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_true_when_release_is_a_proper_for_existing_chapter()
        {
            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.PreferAndUpgrade);

            _remoteWork.ParsedWorkInfo.Quality = new QualityModel(Quality.ScanMQ, new Revision(version: 2));
            _remoteWork.Release.PublishDate = DateTime.UtcNow;

            GivenExistingFile(new QualityModel(Quality.ScanMQ), Language.English);
            GivenUpgradeForExistingFile();

            Mocker.GetMock<IUpgradableSpecification>()
                  .Setup(s => s.IsRevisionUpgrade(It.IsAny<QualityModel>(), It.IsAny<QualityModel>()))
                  .Returns(true);

            _delayProfile.UsenetDelay = 720;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_when_release_is_a_proper_only_for_another_series_file()
        {
            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.PreferAndUpgrade);

            _remoteWork.ParsedWorkInfo.Quality = new QualityModel(Quality.ScanMQ, new Revision(version: 2));
            _remoteWork.Release.PublishDate = DateTime.UtcNow;

            GivenExistingFile(new QualityModel(Quality.HybridMQ), Language.English);
            _remoteWork.Works.First().WorkFiles.Value[0].SeriesId = _remoteWork.Series.Id;
            _remoteWork.Works.First().WorkFiles.Value.Add(new WorkFile { Id = 99, SeriesId = _remoteWork.Series.Id + 1, Quality = new QualityModel(Quality.ScanMQ), Languages = new List<Language> { Language.English } });

            _delayProfile.UsenetDelay = 720;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_true_when_release_is_a_real_for_existing_chapter()
        {
            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.PreferAndUpgrade);
            _remoteWork.ParsedWorkInfo.Quality = new QualityModel(Quality.ScanMQ, new Revision(real: 1));
            _remoteWork.Release.PublishDate = DateTime.UtcNow;

            GivenExistingFile(new QualityModel(Quality.ScanMQ), Language.English);
            GivenUpgradeForExistingFile();

            Mocker.GetMock<IUpgradableSpecification>()
                  .Setup(s => s.IsRevisionUpgrade(It.IsAny<QualityModel>(), It.IsAny<QualityModel>()))
                  .Returns(true);

            _delayProfile.UsenetDelay = 720;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_when_repacks_are_not_preferred()
        {
            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotUpgrade);
            _remoteWork.ParsedWorkInfo.Quality = new QualityModel(Quality.ScanMQ, new Revision(version: 2));
            _remoteWork.Release.PublishDate = DateTime.UtcNow;

            GivenExistingFile(new QualityModel(Quality.ScanMQ), Language.English);
            GivenUpgradeForExistingFile();

            Mocker.GetMock<IUpgradableSpecification>()
                  .Setup(s => s.IsRevisionUpgrade(It.IsAny<QualityModel>(), It.IsAny<QualityModel>()))
                  .Returns(true);

            _delayProfile.UsenetDelay = 720;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_when_release_is_proper_for_existing_chapter_of_different_quality()
        {
            _remoteWork.ParsedWorkInfo.Quality = new QualityModel(Quality.RetailMQ, new Revision(version: 2));
            _remoteWork.Release.PublishDate = DateTime.UtcNow;

            GivenExistingFile(new QualityModel(Quality.ScanMQ), Language.English);

            _delayProfile.UsenetDelay = 720;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_when_custom_format_score_is_above_minimum_but_bypass_disabled()
        {
            _remoteWork.Release.PublishDate = DateTime.UtcNow;
            _remoteWork.CustomFormatScore = 100;

            _delayProfile.UsenetDelay = 720;
            _delayProfile.MinimumCustomFormatScore = 50;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_when_custom_format_score_is_above_minimum_and_bypass_enabled_but_under_minimum()
        {
            _remoteWork.Release.PublishDate = DateTime.UtcNow;
            _remoteWork.CustomFormatScore = 5;

            _delayProfile.UsenetDelay = 720;
            _delayProfile.BypassIfAboveCustomFormatScore = true;
            _delayProfile.MinimumCustomFormatScore = 50;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_true_when_custom_format_score_is_above_minimum_and_bypass_enabled()
        {
            _remoteWork.Release.PublishDate = DateTime.UtcNow;
            _remoteWork.CustomFormatScore = 100;

            _delayProfile.UsenetDelay = 720;
            _delayProfile.BypassIfAboveCustomFormatScore = true;
            _delayProfile.MinimumCustomFormatScore = 50;

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }
    }
}
