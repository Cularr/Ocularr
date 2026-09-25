using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class QueueSpecificationFixture : CoreTest<QueueSpecification>
    {
        private Series _series;
        private Chapter _chapter;
        private RemoteChapter _remoteChapter;

        private Series _otherSeries;
        private Chapter _otherChapter;

        private ReleaseInfo _releaseInfo;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<UpgradableSpecification>();

            CustomFormatsTestHelpers.GivenCustomFormats();

            _series = Builder<Series>.CreateNew()
                                     .With(e => e.QualityProfile = new QualityProfile
                                                                {
                                                                    UpgradeAllowed = true,
                                                                    Items = Qualities.QualityFixture.GetDefaultQualities(),
                                                                    FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(),
                                                                    MinFormatScore = 0
                                                                })
                                     .Build();

            _chapter = Builder<Chapter>.CreateNew()
                                       .With(e => e.SeriesId = _series.Id)
                                       .Build();

            _otherSeries = Builder<Series>.CreateNew()
                                          .With(s => s.Id = 2)
                                          .Build();

            _otherChapter = Builder<Chapter>.CreateNew()
                                            .With(e => e.SeriesId = _otherSeries.Id)
                                            .With(e => e.Id = 2)
                                            .With(e => e.VolumeNumber = 2)
                                            .With(e => e.ChapterNumber = 2)
                                            .Build();

            _releaseInfo = Builder<ReleaseInfo>.CreateNew()
                                               .Build();

            _remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                   .With(r => r.Series = _series)
                                                   .With(r => r.Chapters = new List<Chapter> { _chapter })
                                                   .With(r => r.ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.DVD), Languages = new List<Language> { Language.Spanish } })
                                                   .With(r => r.CustomFormats = new List<CustomFormat>())
                                                   .Build();

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<RemoteChapter>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());
        }

        private void GivenEmptyQueue()
        {
            Mocker.GetMock<IQueueService>()
                .Setup(s => s.GetQueue())
                .Returns(new List<Queue.Queue>());
        }

        private void GivenQueueFormats(List<CustomFormat> formats)
        {
            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<RemoteChapter>(), It.IsAny<long>()))
                  .Returns(formats);
        }

        private void GivenQueue(IEnumerable<RemoteChapter> remoteChapters, TrackedDownloadState trackedDownloadState = TrackedDownloadState.Downloading)
        {
            var queue = remoteChapters.Select(remoteChapter => new Queue.Queue
            {
                RemoteChapter = remoteChapter,
                TrackedDownloadState = trackedDownloadState
            });

            Mocker.GetMock<IQueueService>()
                .Setup(s => s.GetQueue())
                .Returns(queue.ToList());
        }

        [Test]
        public void should_return_true_when_queue_is_empty()
        {
            GivenEmptyQueue();
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_series_doesnt_match()
        {
            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(r => r.Series = _otherSeries)
                                                      .With(r => r.Chapters = new List<Chapter> { _chapter })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_everything_is_the_same()
        {
            _series.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                .With(r => r.Series = _series)
                .With(r => r.Chapters = new List<Chapter> { _chapter })
                .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Languages = new List<Language> { Language.Spanish }
                })
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .With(r => r.Release = _releaseInfo)
                .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_quality_in_queue_is_lower()
        {
            _series.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(r => r.Series = _series)
                                                      .With(r => r.Chapters = new List<Chapter> { _chapter })
                                                      .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.SDTV),
                                                                                           Languages = new List<Language> { Language.Spanish }
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_quality_in_queue_is_lower_but_language_is_higher()
        {
            _series.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(r => r.Series = _series)
                                                      .With(r => r.Chapters = new List<Chapter> { _chapter })
                                                      .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                                                      {
                                                          Quality = new QualityModel(Quality.SDTV),
                                                          Languages = new List<Language> { Language.English }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_chapter_doesnt_match()
        {
            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(r => r.Series = _series)
                                                      .With(r => r.Chapters = new List<Chapter> { _otherChapter })
                                                      .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.DVD)
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_qualities_are_the_same_and_languages_are_the_same_with_higher_custom_format_score()
        {
            _remoteChapter.CustomFormats = new List<CustomFormat> { new CustomFormat("My Format", new ResolutionSpecification { Value = (int)Resolution.R1080p }) { Id = 1 } };

            var lowFormat = new List<CustomFormat> { new CustomFormat("Bad Format", new ResolutionSpecification { Value = (int)Resolution.R1080p }) { Id = 2 } };

            CustomFormatsTestHelpers.GivenCustomFormats(_remoteChapter.CustomFormats.First(), lowFormat.First());

            _series.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("My Format");

            GivenQueueFormats(lowFormat);

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                .With(r => r.Series = _series)
                .With(r => r.Chapters = new List<Chapter> { _chapter })
                .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Languages = new List<Language> { Language.Spanish },
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = lowFormat)
                .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_qualities_are_the_same_and_languages_are_the_same()
        {
            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(r => r.Series = _series)
                                                      .With(r => r.Chapters = new List<Chapter> { _chapter })
                                                      .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.DVD),
                                                                                           Languages = new List<Language> { Language.Spanish },
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_quality_in_queue_is_better()
        {
            _series.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(r => r.Series = _series)
                                                      .With(r => r.Chapters = new List<Chapter> { _chapter })
                                                      .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.HDTV720p),
                                                                                           Languages = new List<Language> { Language.English }
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_matching_multi_chapter_is_in_queue()
        {
            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(r => r.Series = _series)
                                                      .With(r => r.Chapters = new List<Chapter> { _chapter, _otherChapter })
                                                      .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Languages = new List<Language> { Language.English }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_chapter_has_one_chapter_in_queue()
        {
            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(r => r.Series = _series)
                                                      .With(r => r.Chapters = new List<Chapter> { _chapter })
                                                      .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Languages = new List<Language> { Language.English }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            _remoteChapter.Chapters.Add(_otherChapter);

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_part_chapter_is_already_in_queue()
        {
            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(r => r.Series = _series)
                                                      .With(r => r.Chapters = new List<Chapter> { _chapter, _otherChapter })
                                                      .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Languages = new List<Language> { Language.English }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            _remoteChapter.Chapters.Add(_otherChapter);

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_part_chapter_has_two_chapters_in_queue()
        {
            var remoteChapters = Builder<RemoteChapter>.CreateListOfSize(2)
                                                       .All()
                                                       .With(r => r.Series = _series)
                                                       .With(r => r.CustomFormats = new List<CustomFormat>())
                                                       .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                                                                                        {
                                                                                            Quality =
                                                                                                new QualityModel(
                                                                                                Quality.HDTV720p),
                                                                                            Languages = new List<Language> { Language.English }
                                                                                        })
                                                       .With(r => r.Release = _releaseInfo)
                                                       .TheFirst(1)
                                                       .With(r => r.Chapters = new List<Chapter> { _chapter })
                                                       .TheNext(1)
                                                       .With(r => r.Chapters = new List<Chapter> { _otherChapter })
                                                       .Build();

            _remoteChapter.Chapters.Add(_otherChapter);
            GivenQueue(remoteChapters);
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_quality_in_queue_meets_cutoff()
        {
            _series.QualityProfile.Value.Cutoff = _remoteChapter.ParsedChapterInfo.Quality.Quality.Id;

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                                                      .With(r => r.Series = _series)
                                                      .With(r => r.Chapters = new List<Chapter> { _chapter })
                                                      .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Languages = new List<Language> { Language.Spanish }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_quality_are_the_same_language_is_better_and_upgrade_allowed_is_false_for_language_profile()
        {
            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                .With(r => r.Series = _series)
                .With(r => r.Chapters = new List<Chapter> { _chapter })
                .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Languages = new List<Language> { Language.English }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_quality_is_better_languages_are_the_same_and_upgrade_allowed_is_false_for_quality_profile()
        {
            _series.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;
            _series.QualityProfile.Value.UpgradeAllowed = false;

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                .With(r => r.Series = _series)
                .With(r => r.Chapters = new List<Chapter> { _chapter })
                .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                {
                    Quality = new QualityModel(Quality.Bluray1080p),
                    Languages = new List<Language> { Language.Spanish }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_everything_is_the_same_for_failed_pending()
        {
            _series.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                .With(r => r.Series = _series)
                .With(r => r.Chapters = new List<Chapter> { _chapter })
                .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Languages = new List<Language> { Language.Spanish }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter }, TrackedDownloadState.FailedPending);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_same_quality_non_proper_in_queue_and_download_propers_is_do_not_upgrade()
        {
            _remoteChapter.ParsedChapterInfo.Quality = new QualityModel(Quality.HDTV720p, new Revision(2));
            _series.QualityProfile.Value.Cutoff = _remoteChapter.ParsedChapterInfo.Quality.Quality.Id;

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotUpgrade);

            var remoteChapter = Builder<RemoteChapter>.CreateNew()
                .With(r => r.Series = _series)
                .With(r => r.Chapters = new List<Chapter> { _chapter })
                .With(r => r.ParsedChapterInfo = new ParsedChapterInfo
                {
                    Quality = new QualityModel(Quality.HDTV720p),
                    Languages = new List<Language> { Language.English }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteChapter> { remoteChapter });

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }
    }
}
