using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class UpgradeSpecificationFixture : CoreTest<UpgradeSpecification>
    {
        private Series _series;
        private LocalChapter _localChapter;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.SeriesType = SeriesTypes.Standard)
                                     .With(e => e.QualityProfile = new QualityProfile
                                        {
                                            Items = Qualities.QualityFixture.GetDefaultQualities(),
                                        })
                                     .Build();

            _localChapter = new LocalChapter
                                {
                                    Path = @"C:\Test\30 Rock\30.rock.s01e01.avi",
                                    Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 1)),
                                    Languages = new List<Language> { Language.Spanish },
                                    Series = _series
                                };
        }

        [Test]
        public void should_return_true_if_no_existing_chapterFile()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 0)
                                                     .With(e => e.ChapterFile = null)
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_no_existing_chapterFile_for_multi_chapters()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 0)
                                                     .With(e => e.ChapterFile = null)
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_upgrade_for_existing_chapterFile()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                                                new ChapterFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.SDTV, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.Spanish }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_language_upgrade_for_existing_chapterFile_and_quality_is_same()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                                                new ChapterFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_language_upgrade_for_existing_chapterFile_and_quality_is_worse()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                                                new ChapterFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_upgrade_for_existing_chapterFile_for_multi_chapters()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                                                new ChapterFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.SDTV, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_language_upgrade_for_existing_chapterFile_for_multi_chapters_and_quality_is_same()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                                                new ChapterFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_language_upgrade_for_existing_chapterFile_for_multi_chapters_and_quality_is_worse()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                                                new ChapterFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_an_upgrade_for_existing_chapterFile()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                                                new ChapterFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray720p, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_an_upgrade_for_existing_chapterFile_for_multi_chapters()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                                                new ChapterFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray720p, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_an_upgrade_for_one_existing_chapterFile_for_multi_chapter()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(2)
                                                     .TheFirst(1)
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                                                new ChapterFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.SDTV, new Revision(version: 1))
                                                                                }))
                                                     .TheNext(1)
                                                     .With(e => e.ChapterFileId = 2)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                                                new ChapterFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray720p, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_a_revision_upgrade_and_prefers_propers()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.PreferAndUpgrade);

            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                         new ChapterFile
                                                         {
                                                             Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 2)),
                                                             Languages = new List<Language> { Language.Spanish }
                                                         }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_it_is_a_preferred_word_downgrade_and_language_downgrade_and_a_quality_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<ChapterFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteChapter>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localChapter.Quality = new QualityModel(Quality.Bluray2160p);

            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                         new ChapterFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p),
                                                             Languages = new List<Language> { Language.French }
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localChapter.FileChapterInfo = Builder<ParsedChapterInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_it_is_a_preferred_word_downgrade_but_a_language_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<ChapterFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteChapter>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localChapter.Quality = new QualityModel(Quality.Bluray1080p);

            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                         new ChapterFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p),
                                                             Languages = new List<Language> { Language.English }
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localChapter.FileChapterInfo = Builder<ParsedChapterInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_not_a_revision_upgrade_and_does_not_prefer_propers()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                         new ChapterFile
                                                         {
                                                             Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 2))
                                                         }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_comparing_to_a_lower_quality_proper()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            _localChapter.Quality = new QualityModel(Quality.Bluray1080p);

            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                         new ChapterFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 2))
                                                         }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_it_is_a_preferred_word_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<ChapterFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteChapter>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localChapter.Quality = new QualityModel(Quality.Bluray1080p);

            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                         new ChapterFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p)
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localChapter.FileChapterInfo = Builder<ParsedChapterInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_it_has_an_equal_preferred_word_score()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<ChapterFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteChapter>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localChapter.Quality = new QualityModel(Quality.Bluray1080p);

            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(
                                                         new ChapterFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p)
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localChapter.FileChapterInfo = Builder<ParsedChapterInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_chapter_file_is_null()
        {
            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.ChapterFileId = 1)
                                                     .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(null))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_upgrade_to_custom_format_score()
        {
            var chapterFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var chapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.Bluray1080p)
            };

            _series.QualityProfile.Value.FormatItems = chapterFileCustomFormats.Select(c => new ProfileFormatItem
            {
                Format = c,
                Score = 10
            })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(chapterFile))
                .Returns(chapterFileCustomFormats);

            _localChapter.Quality = new QualityModel(Quality.Bluray1080p);
            _localChapter.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localChapter.CustomFormatScore = 20;

            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                .All()
                .With(e => e.ChapterFileId = 1)
                .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(chapterFile))
                .Build()
                .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_not_upgrade_to_custom_format_score_but_is_upgrade_to_quality()
        {
            var chapterFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var chapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.Bluray720p)
            };

            _series.QualityProfile.Value.FormatItems = chapterFileCustomFormats.Select(c => new ProfileFormatItem
                {
                    Format = c,
                    Score = 50
                })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(chapterFile))
                .Returns(chapterFileCustomFormats);

            _localChapter.Quality = new QualityModel(Quality.Bluray1080p);
            _localChapter.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localChapter.CustomFormatScore = 20;

            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                .All()
                .With(e => e.ChapterFileId = 1)
                .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(chapterFile))
                .Build()
                .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_not_upgrade_to_custom_format_score()
        {
            var chapterFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var chapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.Bluray1080p)
            };

            _series.QualityProfile.Value.FormatItems = chapterFileCustomFormats.Select(c => new ProfileFormatItem
                {
                    Format = c,
                    Score = 50
                })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(chapterFile))
                .Returns(chapterFileCustomFormats);

            _localChapter.Quality = new QualityModel(Quality.Bluray1080p);
            _localChapter.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localChapter.CustomFormatScore = 20;

            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                .All()
                .With(e => e.ChapterFileId = 1)
                .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(chapterFile))
                .Build()
                .ToList();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_and_a_specific_reason_if_not_upgrade_to_custom_format_score_after_local_file_rename_but_was_before()
        {
            var chapterFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var chapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.Bluray1080p)
            };

            _series.QualityProfile.Value.FormatItems = chapterFileCustomFormats.Select(c => new ProfileFormatItem
                {
                    Format = c,
                    Score = 50
                })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(chapterFile))
                .Returns(chapterFileCustomFormats);

            _localChapter.Quality = new QualityModel(Quality.Bluray1080p);
            _localChapter.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localChapter.CustomFormatScore = 20;
            _localChapter.OriginalFileNameCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localChapter.OriginalFileNameCustomFormatScore = 60;

            _localChapter.Chapters = Builder<Chapter>.CreateListOfSize(1)
                .All()
                .With(e => e.ChapterFileId = 1)
                .With(e => e.ChapterFile = new LazyLoaded<ChapterFile>(chapterFile))
                .Build()
                .ToList();

            var result = Subject.IsSatisfiedBy(_localChapter, null);
            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.NotCustomFormatUpgradeAfterRename);
        }
    }
}
