using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class ImportDecisionMakerFixture : CoreTest<ImportDecisionMaker>
    {
        private List<string> _mediaFiles;
        private LocalWork _localWork;
        private Series _series;
        private QualityModel _quality;

        private Mock<IImportDecisionEngineSpecification> _pass1;
        private Mock<IImportDecisionEngineSpecification> _pass2;
        private Mock<IImportDecisionEngineSpecification> _pass3;

        private Mock<IImportDecisionEngineSpecification> _fail1;
        private Mock<IImportDecisionEngineSpecification> _fail2;
        private Mock<IImportDecisionEngineSpecification> _fail3;

        [SetUp]
        public void Setup()
        {
            _pass1 = new Mock<IImportDecisionEngineSpecification>();
            _pass2 = new Mock<IImportDecisionEngineSpecification>();
            _pass3 = new Mock<IImportDecisionEngineSpecification>();

            _fail1 = new Mock<IImportDecisionEngineSpecification>();
            _fail2 = new Mock<IImportDecisionEngineSpecification>();
            _fail3 = new Mock<IImportDecisionEngineSpecification>();

            _pass1.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(ImportSpecDecision.Accept());
            _pass2.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(ImportSpecDecision.Accept());
            _pass3.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(ImportSpecDecision.Accept());

            _fail1.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(ImportSpecDecision.Reject(ImportRejectionReason.Unknown, "_fail1"));
            _fail2.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(ImportSpecDecision.Reject(ImportRejectionReason.Unknown, "_fail2"));
            _fail3.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(ImportSpecDecision.Reject(ImportRejectionReason.Unknown, "_fail3"));

            _series = Builder<Series>.CreateNew()
                                     .With(e => e.Path = @"C:\Test\Series Title".AsOsAgnostic())
                                     .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                                     .Build();

            _quality = new QualityModel(Quality.ScanMQ);

            Mocker.SetConstant<ISplitChapterGroupingService>(Mocker.Resolve<SplitChapterGroupingService>());

            _localWork = new LocalWork
            {
                Series = _series,
                Quality = _quality,
                Languages = new List<Language> { Language.Spanish },
                Works = new List<Work> { new Work() },
                Path = @"C:\Test\Unsorted\Series Title V03C115 ScanHD Spanish - DCP .cbz"
            };

            GivenVideoFiles(new List<string> { @"C:\Test\Unsorted\Series Title V03C115 ScanHD Spanish - DCP .cbz".AsOsAgnostic() });
        }

        private void GivenSpecifications(params Mock<IImportDecisionEngineSpecification>[] mocks)
        {
            Mocker.SetConstant(mocks.Select(c => c.Object));
        }

        private void GivenVideoFiles(IEnumerable<string> videoFiles)
        {
            _mediaFiles = videoFiles.ToList();

            Mocker.GetMock<IMediaFileService>()
                  .Setup(c => c.FilterExistingFiles(_mediaFiles, It.IsAny<Series>()))
                  .Returns(_mediaFiles);
        }

        private void GivenAugmentationSuccess()
        {
            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Callback<LocalWork, DownloadClientItem>((localWork, downloadClientItem) =>
                  {
                      localWork.Works = _localWork.Works;
                  });
        }

        [TestCase(SeriesType.OneShot, true)]
        [TestCase(SeriesType.Comic, false)]
        public void should_parse_one_shot_files_by_title(SeriesType seriesType, bool expected)
        {
            ParsedWorkInfo fileChapterInfo = null;
            _series.SeriesType = seriesType;
            GivenSpecifications(_pass1);
            GivenVideoFiles(new List<string> { @"C:\Test\Unsorted\Series Title - The Complete Collection (2021) (Digital) (Group).cbz".AsOsAgnostic() });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Callback<LocalWork, DownloadClientItem>((localWork, _) => fileChapterInfo = localWork.FileChapterInfo);

            Subject.GetImportDecisions(_mediaFiles, _series);

            (fileChapterInfo?.IsVolumeTitle ?? false).Should().Be(expected);
        }

        [Test]
        public void should_not_parse_one_shot_file_by_title_when_download_was_parsed()
        {
            ParsedWorkInfo fileChapterInfo = null;
            _series.SeriesType = SeriesType.OneShot;
            GivenSpecifications(_pass1);
            GivenVideoFiles(new List<string> { @"C:\Test\Unsorted\scan.cbz".AsOsAgnostic() });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Callback<LocalWork, DownloadClientItem>((localWork, _) => fileChapterInfo = localWork.FileChapterInfo);

            Subject.GetImportDecisions(_mediaFiles, _series, null, new ParsedWorkInfo { ChapterNumbers = [1m] }, null, false);

            fileChapterInfo.Should().BeNull();
        }

        [Test]
        public void should_call_all_specifications()
        {
            var downloadClientItem = Builder<DownloadClientItem>.CreateNew().Build();
            GivenAugmentationSuccess();
            GivenSpecifications(_pass1, _pass2, _pass3, _fail1, _fail2, _fail3);

            Subject.GetImportDecisions(_mediaFiles, _series, downloadClientItem, null, null, false, true);

            _fail1.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), downloadClientItem), Times.Once());
            _fail2.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), downloadClientItem), Times.Once());
            _fail3.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), downloadClientItem), Times.Once());
            _pass1.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), downloadClientItem), Times.Once());
            _pass2.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), downloadClientItem), Times.Once());
            _pass3.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), downloadClientItem), Times.Once());
        }

        [Test]
        public void should_load_series_works_once_for_all_files()
        {
            var seriesWorks = new SeriesWorks();
            var snapshots = new List<SeriesWorks>();
            GivenSpecifications(_pass1);
            GivenVideoFiles(new List<string>
            {
                @"C:\Test\Unsorted\Series Title - Ch01.cbz".AsOsAgnostic(),
                @"C:\Test\Unsorted\Series Title - Ch02.cbz".AsOsAgnostic(),
                @"C:\Test\Unsorted\Series Title - Ch03.cbz".AsOsAgnostic()
            });

            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(_series.Id)).Returns(seriesWorks);
            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Callback<LocalWork, DownloadClientItem>((localWork, _) => snapshots.Add(localWork.SeriesWorks));

            Subject.GetImportDecisions(_mediaFiles, _series);

            snapshots.Should().HaveCount(3).And.OnlyContain(s => s == seriesWorks);
            Mocker.GetMock<IWorkService>().Verify(s => s.GetSeriesWorks(_series.Id), Times.Once());
        }

        [Test]
        public void should_return_rejected_if_single_specs_fail()
        {
            GivenSpecifications(_fail1);

            var result = Subject.GetImportDecisions(_mediaFiles, _series);

            result.Single().Approved.Should().BeFalse();
        }

        [Test]
        public void should_return_rejected_if_one_of_specs_fail()
        {
            GivenSpecifications(_pass1, _fail1, _pass2, _pass3);

            var result = Subject.GetImportDecisions(_mediaFiles, _series);

            result.Single().Approved.Should().BeFalse();
        }

        [Test]
        public void should_return_approved_if_all_specs_pass()
        {
            GivenAugmentationSuccess();
            GivenSpecifications(_pass1, _pass2, _pass3);

            var result = Subject.GetImportDecisions(_mediaFiles, _series);

            result.Single().Approved.Should().BeTrue();
        }

        [Test]
        public void should_have_same_number_of_rejections_as_specs_that_failed()
        {
            GivenAugmentationSuccess();
            GivenSpecifications(_pass1, _pass2, _pass3, _fail1, _fail2, _fail3);

            var result = Subject.GetImportDecisions(_mediaFiles, _series);
            result.Single().Rejections.Should().HaveCount(3);
        }

        [Test]
        public void should_not_blowup_the_process_due_to_failed_parse()
        {
            GivenSpecifications(_pass1);

            Mocker.GetMock<IAggregationService>()
                  .Setup(c => c.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Throws<TestException>();

            _mediaFiles = new List<string>
                {
                    "Series Title V03C115 ScanHD - DCP .cbz",
                    "Series Title V03C115 ScanHD - DCP .cbz",
                    "Series Title V03C115 ScanHD - DCP .cbz"
                };

            GivenVideoFiles(_mediaFiles);

            Subject.GetImportDecisions(_mediaFiles, _series);

            Mocker.GetMock<IAggregationService>()
                  .Verify(c => c.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Exactly(_mediaFiles.Count));

            ExceptionVerification.ExpectedErrors(3);
        }

        [Test]
        public void should_not_throw_if_chapters_are_not_found()
        {
            GivenSpecifications(_pass1);

            _mediaFiles = new List<string>
                {
                    "Series Title V03C115 ScanHD - DCP .cbz",
                    "Series Title V03C115 ScanHD - DCP .cbz",
                    "Series Title V03C115 ScanHD - DCP .cbz"
                };

            GivenVideoFiles(_mediaFiles);

            var decisions = Subject.GetImportDecisions(_mediaFiles, _series);

            Mocker.GetMock<IAggregationService>()
                  .Verify(c => c.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Exactly(_mediaFiles.Count));

            decisions.Should().HaveCount(3);
            decisions.First().Rejections.Should().NotBeEmpty();
        }

        [Test]
        public void should_return_a_decision_when_exception_is_caught()
        {
            Mocker.GetMock<IAggregationService>()
                  .Setup(c => c.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Throws<TestException>();

            _mediaFiles = new List<string>
                {
                    "Series Title V03C115 ScanHD - DCP .cbz"
                };

            GivenVideoFiles(_mediaFiles);

            Subject.GetImportDecisions(_mediaFiles, _series).Should().HaveCount(1);

            ExceptionVerification.ExpectedErrors(1);
        }

        [TestCase(2, true)]
        [TestCase(1, false)]
        public void should_only_allow_replacing_existing_split_parts_with_a_complete_set(int parts, bool approved)
        {
            var duplicate = new Mock<IImportDecisionEngineSpecification>();
            duplicate.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                     .Returns(ImportSpecDecision.Reject(ImportRejectionReason.SplitChapterDuplicate, "duplicate"));

            GivenSpecifications(_pass1, duplicate);
            GivenAugmentationSuccess();
            GivenVideoFiles(Enumerable.Range(1, parts).Select(p => $@"C:\Test\Unsorted\Series Title v03 Ch.115.Part.{p}.of.2.cbz".AsOsAgnostic()));

            var result = Subject.GetImportDecisions(_mediaFiles, _series);

            result.Should().HaveCount(parts);
            result.Should().OnlyContain(d => d.Approved == approved);
        }

        [Test]
        public void should_use_multi_volume_pack_release_type_from_download_client_item()
        {
            GivenAugmentationSuccess();
            GivenSpecifications(_pass1);

            var downloadClientItemInfo = Parser.Parser.ParseTitle("Series Title v01-03 (Digital) (Group)");

            var result = Subject.GetImportDecisions(_mediaFiles, _series, new DownloadClientItem(), downloadClientItemInfo, null, true);

            result.Single().LocalWork.ReleaseType.Should().Be(ReleaseType.MultiVolumePack);
            result.Single().LocalWork.ToWorkFile().ReleaseType.Should().Be(ReleaseType.MultiVolumePack);
        }

        [Test]
        public void should_reject_password_protected_file_without_works_as_password_protected()
        {
            GivenSpecifications(_pass1);
            GivenVideoFiles(new List<string> { @"C:\Test\Unsorted\a8f3c2e1.cbz".AsOsAgnostic() });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Callback<LocalWork, DownloadClientItem>((localWork, _) => localWork.MediaInfo = new ComicMediaInfoModel { IsEncrypted = true });

            var result = Subject.GetImportDecisions(_mediaFiles, _series);

            result.Single().Rejections.Should().ContainSingle().Which.Reason.Should().Be(ImportRejectionReason.PasswordProtected);
        }

        [Test]
        public void should_reject_unparsable_password_protected_file_as_password_protected()
        {
            GivenSpecifications(_pass1);
            GivenVideoFiles(new List<string> { @"C:\Test\Unsorted\a8f3c2e1.cbz".AsOsAgnostic() });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Callback<LocalWork, DownloadClientItem>((localWork, _) => localWork.MediaInfo = new ComicMediaInfoModel { IsEncrypted = true })
                  .Throws(new AugmentingFailedException("Unable to parse chapter info"));

            var result = Subject.GetImportDecisions(_mediaFiles, _series);

            result.Single().Rejections.Should().ContainSingle().Which.Reason.Should().Be(ImportRejectionReason.PasswordProtected);
        }

        [Test]
        public void should_count_short_numbered_special_as_another_media_file()
        {
            GivenAugmentationSuccess();
            GivenSpecifications(_pass1);
            GivenVideoFiles(new List<string>
            {
                @"C:\Test\Unsorted\Series Title - Vol01 Ch05.cbz".AsOsAgnostic(),
                @"C:\Test\Unsorted\Series Title - SP05.cbz".AsOsAgnostic()
            });

            Mocker.GetMock<IDetectSample>()
                  .Setup(s => s.IsSample(It.IsAny<Series>(), It.IsAny<string>(), It.IsAny<bool>()))
                  .Returns<Series, string, bool>((_, path, isSpecial) => path.Contains("SP05") && !isSpecial ? DetectSampleResult.Sample : DetectSampleResult.NotSample);

            var downloadClientItemInfo = Parser.Parser.ParseTitle("Series Title - Vol01 Ch05 (Digital)");

            var result = Subject.GetImportDecisions(_mediaFiles, _series, new DownloadClientItem(), downloadClientItemInfo, null, true);

            result.Should().OnlyContain(d => d.LocalWork.OtherMediaFiles);
        }
    }
}
