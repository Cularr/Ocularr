using System;
using System.Collections.Generic;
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
using NzbDrone.Core.History;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class HistorySpecificationFixture : CoreTest<HistorySpecification>
    {
        private const int FIRST_CHAPTER_ID = 1;
        private const int SECOND_CHAPTER_ID = 2;

        private HistorySpecification _upgradeHistory;

        private RemoteChapter _parseResultMulti;
        private RemoteChapter _parseResultSingle;
        private Tuple<QualityModel, Language> _upgradableQuality;
        private Tuple<QualityModel, Language> _notupgradableQuality;
        private Series _fakeSeries;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<UpgradableSpecification>();
            _upgradeHistory = Mocker.Resolve<HistorySpecification>();

            CustomFormatsTestHelpers.GivenCustomFormats();

            var singleChapterList = new List<Chapter> { new Chapter { Id = FIRST_CHAPTER_ID, VolumeNumber = 12, ChapterNumber = 3 } };
            var doubleChapterList = new List<Chapter>
            {
                                                            new Chapter { Id = FIRST_CHAPTER_ID, VolumeNumber = 12, ChapterNumber = 3 },
                                                            new Chapter { Id = SECOND_CHAPTER_ID, VolumeNumber = 12, ChapterNumber = 4 },
                                                            new Chapter { Id = 3, VolumeNumber = 12, ChapterNumber = 5 }
            };

            _fakeSeries = Builder<Series>.CreateNew()
                .With(c => c.QualityProfile = new QualityProfile
                {
                    UpgradeAllowed = true,
                    Cutoff = Quality.HybridFHD.Id,
                    FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("None"),
                    MinFormatScore = 0,
                    Items = Qualities.QualityFixture.GetDefaultQualities()
                })
                .Build();

            _parseResultMulti = new RemoteChapter
            {
                Series = _fakeSeries,
                ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.RetailSD, new Revision(version: 2)), Languages = new List<Language> { Language.English } },
                Chapters = doubleChapterList,
                CustomFormats = new List<CustomFormat>()
            };

            _parseResultSingle = new RemoteChapter
            {
                Series = _fakeSeries,
                ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.RetailSD, new Revision(version: 2)), Languages = new List<Language> { Language.English } },
                Chapters = singleChapterList,
                CustomFormats = new List<CustomFormat>()
            };

            _upgradableQuality = new Tuple<QualityModel, Language>(new QualityModel(Quality.ScanSD, new Revision(version: 1)), Language.English);

            _notupgradableQuality = new Tuple<QualityModel, Language>(new QualityModel(Quality.ScanFHD, new Revision(version: 2)), Language.English);

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.EnableCompletedDownloadHandling)
                  .Returns(true);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<ChapterHistory>(), It.IsAny<Series>()))
                  .Returns(new List<CustomFormat>());
        }

        private void GivenMostRecentForChapter(int chapterId, string downloadId, Tuple<QualityModel, Language> quality, DateTime date, ChapterHistoryEventType eventType)
        {
            Mocker.GetMock<IHistoryService>().Setup(s => s.MostRecentForChapter(chapterId))
                  .Returns(new ChapterHistory { DownloadId = downloadId, Quality = quality.Item1, Date = date, EventType = eventType, Languages = new List<Language> { quality.Item2 } });
        }

        private void GivenCdhDisabled()
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.EnableCompletedDownloadHandling)
                  .Returns(false);
        }

        [Test]
        public void should_return_true_if_it_is_a_search()
        {
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new ReleaseDecisionInformation(false, new VolumeSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_latest_history_item_is_null()
        {
            Mocker.GetMock<IHistoryService>().Setup(s => s.MostRecentForChapter(It.IsAny<int>())).Returns((ChapterHistory)null);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_latest_history_item_is_not_grabbed()
        {
            GivenMostRecentForChapter(FIRST_CHAPTER_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.DownloadFailed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        // [Test]
        //        public void should_return_true_if_latest_history_has_a_download_id_and_cdh_is_enabled()
        //        {
        //            GivenMostRecentForChapter(FIRST_CHAPTER_ID, "test", _notupgradableQuality, DateTime.UtcNow, HistoryEventType.Grabbed);
        //            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        //        }

        [Test]
        public void should_return_true_if_latest_history_item_is_older_than_twelve_hours()
        {
            GivenMostRecentForChapter(FIRST_CHAPTER_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow.AddHours(-13), ChapterHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_upgradable_if_only_chapter_is_upgradable()
        {
            GivenMostRecentForChapter(FIRST_CHAPTER_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_upgradable_if_both_chapters_are_upgradable()
        {
            GivenMostRecentForChapter(FIRST_CHAPTER_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.Grabbed);
            GivenMostRecentForChapter(SECOND_CHAPTER_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_be_upgradable_if_both_chapters_are_not_upgradable()
        {
            GivenMostRecentForChapter(FIRST_CHAPTER_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.Grabbed);
            GivenMostRecentForChapter(SECOND_CHAPTER_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_not_upgradable_if_only_first_chapters_is_upgradable()
        {
            GivenMostRecentForChapter(FIRST_CHAPTER_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.Grabbed);
            GivenMostRecentForChapter(FIRST_CHAPTER_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_not_upgradable_if_only_second_chapters_is_upgradable()
        {
            GivenMostRecentForChapter(FIRST_CHAPTER_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.Grabbed);
            GivenMostRecentForChapter(SECOND_CHAPTER_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_not_be_upgradable_if_chapter_is_of_same_quality_as_existing()
        {
            _fakeSeries.QualityProfile = new QualityProfile { Cutoff = Quality.HybridFHD.Id, Items = Qualities.QualityFixture.GetDefaultQualities() };
            _parseResultSingle.ParsedChapterInfo.Quality = new QualityModel(Quality.RetailFHD, new Revision(version: 1));
            _upgradableQuality = new Tuple<QualityModel, Language>(new QualityModel(Quality.RetailFHD, new Revision(version: 1)), Language.English);

            GivenMostRecentForChapter(FIRST_CHAPTER_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.Grabbed);

            _upgradeHistory.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_not_be_upgradable_if_cutoff_already_met()
        {
            _fakeSeries.QualityProfile = new QualityProfile { Cutoff = Quality.RetailFHD.Id, Items = Qualities.QualityFixture.GetDefaultQualities() };
            _parseResultSingle.ParsedChapterInfo.Quality = new QualityModel(Quality.RetailFHD, new Revision(version: 1));
            _upgradableQuality = new Tuple<QualityModel, Language>(new QualityModel(Quality.RetailFHD, new Revision(version: 1)), Language.Spanish);

            GivenMostRecentForChapter(FIRST_CHAPTER_ID, string.Empty, _upgradableQuality, DateTime.UtcNow, ChapterHistoryEventType.Grabbed);

            _upgradeHistory.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_latest_history_item_is_only_one_hour_old()
        {
            GivenMostRecentForChapter(FIRST_CHAPTER_ID, string.Empty, _notupgradableQuality, DateTime.UtcNow.AddHours(-1), ChapterHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_latest_history_has_a_download_id_and_cdh_is_disabled()
        {
            GivenCdhDisabled();
            GivenMostRecentForChapter(FIRST_CHAPTER_ID, "test", _upgradableQuality, DateTime.UtcNow.AddDays(-100), ChapterHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_cutoff_already_met_and_cdh_is_disabled()
        {
            GivenCdhDisabled();
            _fakeSeries.QualityProfile = new QualityProfile { Cutoff = Quality.RetailFHD.Id, Items = Qualities.QualityFixture.GetDefaultQualities() };
            _parseResultSingle.ParsedChapterInfo.Quality = new QualityModel(Quality.HybridFHD, new Revision(version: 1));
            _upgradableQuality = new Tuple<QualityModel, Language>(new QualityModel(Quality.RetailFHD, new Revision(version: 1)), Language.Spanish);

            GivenMostRecentForChapter(FIRST_CHAPTER_ID, "test", _upgradableQuality, DateTime.UtcNow.AddDays(-100), ChapterHistoryEventType.Grabbed);

            _upgradeHistory.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_only_chapter_is_not_upgradable_and_cdh_is_disabled()
        {
            GivenCdhDisabled();
            GivenMostRecentForChapter(FIRST_CHAPTER_ID, "test", _notupgradableQuality, DateTime.UtcNow.AddDays(-100), ChapterHistoryEventType.Grabbed);
            _upgradeHistory.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }
    }
}
