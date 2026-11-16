using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class UpgradeDiskSpecificationFixture : CoreTest<UpgradeDiskSpecification>
    {
        private UpgradeDiskSpecification _upgradeDisk;

        private RemoteWork _parseResultMulti;
        private RemoteWork _parseResultSingle;
        private WorkFile _firstFile;
        private WorkFile _secondFile;

        [SetUp]
        public void Setup()
        {
            GivenOwnFileCoverage();

            Mocker.Resolve<UpgradableSpecification>();
            Mocker.Resolve<PartialChapterUpgradableSpecification>();
            _upgradeDisk = Mocker.Resolve<UpgradeDiskSpecification>();

            CustomFormatsTestHelpers.GivenCustomFormats();

            _firstFile = new WorkFile { Quality = new QualityModel(Quality.HybridHQ, new Revision(version: 2)), DateAdded = DateTime.Now, Languages = new List<Language> { Language.English } };
            _secondFile = new WorkFile { Quality = new QualityModel(Quality.HybridHQ, new Revision(version: 2)), DateAdded = DateTime.Now, Languages = new List<Language> { Language.English } };

            var singleChapterList = new List<Work> { new Work { WorkFiles = new List<WorkFile> { _firstFile }, FileState = WorkFileState.Direct }, new Work { WorkFiles = new List<WorkFile>() } };
            var doubleChapterList = new List<Work> { new Work { WorkFiles = new List<WorkFile> { _firstFile }, FileState = WorkFileState.Direct }, new Work { WorkFiles = new List<WorkFile> { _secondFile }, FileState = WorkFileState.Direct }, new Work { WorkFiles = new List<WorkFile>() } };

            var fakeSeries = Builder<Series>.CreateNew()
                .With(c => c.QualityProfile = new QualityProfile
                {
                    UpgradeAllowed = true,
                    Cutoff = Quality.HybridHQ.Id,
                    Items = Qualities.QualityFixture.GetDefaultQualities(),
                    FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("None"),
                    MinFormatScore = 0,
                })
                .Build();

            _parseResultMulti = new RemoteWork
            {
                Series = fakeSeries,
                ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.RetailLQ, new Revision(version: 2)), Languages = new List<Language> { Language.English } },
                Works = doubleChapterList,
                CustomFormats = new List<CustomFormat>()
            };

            _parseResultSingle = new RemoteWork
            {
                Series = fakeSeries,
                ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.RetailLQ, new Revision(version: 2)), Languages = new List<Language> { Language.English } },
                Works = singleChapterList,
                CustomFormats = new List<CustomFormat>()
            };

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<WorkFile>()))
                  .Returns(new List<CustomFormat>());
        }

        private void GivenProfile(QualityProfile profile)
        {
            CustomFormatsTestHelpers.GivenCustomFormats();
            profile.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems();
            profile.MinFormatScore = 0;
            _parseResultMulti.Series.QualityProfile = profile;
            _parseResultSingle.Series.QualityProfile = profile;

            Console.WriteLine(profile.ToJson());
        }

        private void GivenFileQuality(QualityModel quality)
        {
            _firstFile.Quality = quality;
            _secondFile.Quality = quality;
        }

        private void GivenNewQuality(QualityModel quality)
        {
            _parseResultMulti.ParsedWorkInfo.Quality = quality;
            _parseResultSingle.ParsedWorkInfo.Quality = quality;
        }

        private void GivenOldCustomFormats(List<CustomFormat> formats)
        {
            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(x => x.ParseCustomFormat(It.IsAny<WorkFile>()))
                .Returns(formats);
        }

        private void GivenNewCustomFormats(List<CustomFormat> formats)
        {
            _parseResultMulti.CustomFormats = formats;
            _parseResultSingle.CustomFormats = formats;
        }

        private void WithFirstFileUpgradable()
        {
            _firstFile.Quality = new QualityModel(Quality.ScanLQ);
        }

        private void WithSecondFileUpgradable()
        {
            _secondFile.Quality = new QualityModel(Quality.ScanLQ);
        }

        [Test]
        public void should_return_true_if_chapter_has_no_existing_file()
        {
            _parseResultSingle.Works.ForEach(c => c.FileState = WorkFileState.Missing);
            _upgradeDisk.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_single_chapter_doesnt_exist_on_disk()
        {
            _parseResultSingle.Works = new List<Work>();

            _upgradeDisk.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_upgradable_if_only_chapter_is_upgradable()
        {
            WithFirstFileUpgradable();
            _upgradeDisk.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_upgradable_if_both_chapters_are_upgradable()
        {
            WithFirstFileUpgradable();
            WithSecondFileUpgradable();
            _upgradeDisk.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_not_upgradable_if_both_chapters_are_not_upgradable()
        {
            _upgradeDisk.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_not_upgradable_if_only_first_chapters_is_upgradable()
        {
            WithFirstFileUpgradable();
            _upgradeDisk.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_not_upgradable_if_only_second_chapters_is_upgradable()
        {
            WithSecondFileUpgradable();
            _upgradeDisk.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_not_be_upgradable_if_qualities_are_the_same()
        {
            _firstFile.Quality = new QualityModel(Quality.RetailHQ);
            _parseResultSingle.ParsedWorkInfo.Quality = new QualityModel(Quality.RetailHQ);
            _upgradeDisk.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_not_be_upgradable_if_revision_downgrade_and_preferred_word_upgrade_if_propers_are_preferred()
        {
            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<WorkFile>()))
                  .Returns(new List<CustomFormat>());

            _parseResultSingle.CustomFormatScore = 10;

            _firstFile.Quality = new QualityModel(Quality.RetailHQ, new Revision(2));
            _parseResultSingle.ParsedWorkInfo.Quality = new QualityModel(Quality.RetailHQ);
            _upgradeDisk.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_current_chapter_is_equal_to_cutoff()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanMQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            GivenFileQuality(new QualityModel(Quality.ScanMQ, new Revision(version: 2)));
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_current_chapter_is_greater_than_cutoff()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanMQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            GivenFileQuality(new QualityModel(Quality.HybridHQ, new Revision(version: 2)));
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_new_chapter_is_proper_but_existing_is_not()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanMQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            GivenFileQuality(new QualityModel(Quality.ScanMQ, new Revision(version: 1)));
            GivenNewQuality(new QualityModel(Quality.ScanMQ, new Revision(version: 2)));
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_cutoff_is_met_and_quality_is_higher()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanMQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            GivenFileQuality(new QualityModel(Quality.ScanMQ, new Revision(version: 2)));
            GivenNewQuality(new QualityModel(Quality.HybridHQ, new Revision(version: 2)));
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_quality_cutoff_is_met_and_quality_is_higher_but_language_is_met()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanMQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            GivenFileQuality(new QualityModel(Quality.ScanMQ, new Revision(version: 2)));
            GivenNewQuality(new QualityModel(Quality.HybridHQ, new Revision(version: 2)));
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_cutoff_is_met_and_quality_is_higher_and_language_is_higher()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanMQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            GivenFileQuality(new QualityModel(Quality.ScanMQ, new Revision(version: 2)));
            GivenNewQuality(new QualityModel(Quality.HybridHQ, new Revision(version: 2)));
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_cutoff_is_not_met_and_new_quality_is_higher_and_language_is_higher()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanMQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            GivenFileQuality(new QualityModel(Quality.ScanLQ, new Revision(version: 2)));
            GivenNewQuality(new QualityModel(Quality.HybridHQ, new Revision(version: 2)));
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_cutoff_is_not_met_and_language_is_higher()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanMQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            GivenFileQuality(new QualityModel(Quality.ScanLQ, new Revision(version: 2)));
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_custom_formats_is_met_and_quality_and_format_higher()
        {
            var customFormat = new CustomFormat("My Format", new ResolutionSpecification { Value = (int)ResolutionTier.HQ }) { Id = 1 };

            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanMQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                MinFormatScore = 0,
                FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("My Format"),
                UpgradeAllowed = true
            });

            GivenFileQuality(new QualityModel(Quality.ScanMQ));
            GivenNewQuality(new QualityModel(Quality.HybridHQ));

            GivenOldCustomFormats(new List<CustomFormat>());
            GivenNewCustomFormats(new List<CustomFormat> { customFormat });

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_cutoffs_are_met_but_is_a_revision_upgrade()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanHQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            GivenFileQuality(new QualityModel(Quality.RetailHQ, new Revision(version: 1)));
            GivenNewQuality(new QualityModel(Quality.RetailHQ, new Revision(version: 2)));

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_quality_profile_does_not_allow_upgrades_but_cutoff_is_set_to_highest_quality()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanHQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = false
            });

            GivenFileQuality(new QualityModel(Quality.RetailHQ));
            GivenNewQuality(new QualityModel(Quality.HybridHQ));

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_quality_profile_does_not_allow_upgrades_but_format_cutoff_is_above_current_score()
        {
            var customFormat = new CustomFormat("My Format", new ResolutionSpecification { Value = (int)ResolutionTier.HQ }) { Id = 1 };

            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanLQ.Id,
                MinFormatScore = 0,
                CutoffFormatScore = 10000,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("My Format"),
                UpgradeAllowed = false
            });

            _parseResultSingle.Series.QualityProfile.Value.FormatItems = new List<ProfileFormatItem>
            {
                new ProfileFormatItem
                {
                    Format = customFormat,
                    Score = 50
                }
            };

            GivenFileQuality(new QualityModel(Quality.RetailHQ));
            GivenNewQuality(new QualityModel(Quality.RetailHQ));

            GivenOldCustomFormats(new List<CustomFormat>());
            GivenNewCustomFormats(new List<CustomFormat> { customFormat });

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_quality_profile_does_not_allow_upgrades_but_format_cutoff_is_above_current_score_and_is_revision_upgrade()
        {
            var customFormat = new CustomFormat("My Format", new ResolutionSpecification { Value = (int)ResolutionTier.HQ }) { Id = 1 };

            Mocker.GetMock<IConfigService>()
                .SetupGet(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.ScanLQ.Id,
                MinFormatScore = 0,
                CutoffFormatScore = 10000,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("My Format"),
                UpgradeAllowed = false
            });

            _parseResultSingle.Series.QualityProfile.Value.FormatItems = new List<ProfileFormatItem>
            {
                new ProfileFormatItem
                {
                    Format = customFormat,
                    Score = 50
                }
            };

            GivenFileQuality(new QualityModel(Quality.RetailHQ, new Revision(version: 1)));
            GivenNewQuality(new QualityModel(Quality.RetailHQ, new Revision(version: 2)));

            GivenOldCustomFormats(new List<CustomFormat>());
            GivenNewCustomFormats(new List<CustomFormat> { customFormat });

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_volume_pack_when_mode_is_all_and_not_all_are_upgradable()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.HybridHQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.VolumePackUpgrade)
                  .Returns(VolumePackUpgradeType.All);

            _parseResultMulti.ParsedWorkInfo.FullVolume = true;
            _parseResultMulti.Works = new List<Work>
                                         {
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.ScanLQ) } }, FileState = WorkFileState.Direct },
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.HybridHQ) } }, FileState = WorkFileState.Direct }
                                         };

            _parseResultMulti.ParsedWorkInfo.Quality = new QualityModel(Quality.HybridHQ);

            var result = Subject.IsSatisfiedBy(_parseResultMulti, new());

            result.Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_for_volume_pack_not_meeting_threshold()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.HybridHQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            Mocker.GetMock<IConfigService>()
                .SetupGet(s => s.VolumePackUpgrade)
                .Returns(VolumePackUpgradeType.Threshold);

            Mocker.GetMock<IConfigService>()
                .SetupGet(s => s.VolumePackUpgradeThreshold)
                .Returns(90);

            _parseResultMulti.ParsedWorkInfo.FullVolume = true;
            _parseResultMulti.Works = new List<Work>
                                         {
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.ScanLQ) } }, FileState = WorkFileState.Direct },
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.ScanLQ) } }, FileState = WorkFileState.Direct },
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.ScanLQ) } }, FileState = WorkFileState.Direct },
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.ScanLQ) } }, FileState = WorkFileState.Direct },
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.ScanLQ) } }, FileState = WorkFileState.Direct },
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.ScanLQ) } }, FileState = WorkFileState.Direct },
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.ScanLQ) } }, FileState = WorkFileState.Direct },
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.HybridHQ) } }, FileState = WorkFileState.Direct },
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.HybridHQ) } }, FileState = WorkFileState.Direct },
                                             new Work { WorkFiles = new List<WorkFile>(), FileState = WorkFileState.Missing }
                                         };

            _parseResultMulti.ParsedWorkInfo.Quality = new QualityModel(Quality.HybridHQ);

            var result = Subject.IsSatisfiedBy(_parseResultMulti, new());

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(DownloadRejectionReason.DiskNotUpgrade);
        }

        [Test]
        public void should_accept_volume_pack_when_mode_is_any_and_at_least_one_upgradable()
        {
            GivenProfile(new QualityProfile
            {
                Cutoff = Quality.HybridHQ.Id,
                Items = Qualities.QualityFixture.GetDefaultQualities(),
                UpgradeAllowed = true
            });

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.VolumePackUpgrade)
                  .Returns(VolumePackUpgradeType.Any);

            _parseResultMulti.ParsedWorkInfo.FullVolume = true;
            _parseResultMulti.Works = new List<Work>
                                         {
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.ScanLQ) } }, FileState = WorkFileState.Direct },
                                             new Work { WorkFiles = new List<WorkFile> { new WorkFile { Quality = new QualityModel(Quality.HybridHQ) } }, FileState = WorkFileState.Direct }
                                         };

            _parseResultMulti.ParsedWorkInfo.Quality = new QualityModel(Quality.HybridHQ);

            var result = Subject.IsSatisfiedBy(_parseResultMulti, new());

            result.Accepted.Should().BeTrue();
        }

        private RemoteWork GivenVolumeReleaseOverChapterFiles(Quality release, params Quality[] chapterQualities)
        {
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, FileState = WorkFileState.Indirect, WorkFiles = new List<WorkFile>() };
            var seriesWorks = new SeriesWorks { Works = new List<Work> { volume } };
            var fileWorks = new Dictionary<WorkFile, List<Work>>();

            for (var i = 0; i < chapterQualities.Length; i++)
            {
                var file = new WorkFile { Id = 100 + i, Quality = new QualityModel(chapterQualities[i]), Languages = new List<Language> { Language.English } };
                var chapter = new Work { Id = 10 + i, Kind = WorkKind.Chapter, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { file } };

                seriesWorks.Works.Add(chapter);
                seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = chapter.Id });
                fileWorks[file] = new List<Work> { chapter };
            }

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(works => WorkCoverage.Build(works, seriesWorks, f => fileWorks[f]));

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.VolumePackUpgrade)
                  .Returns(VolumePackUpgradeType.All);

            return new RemoteWork
            {
                Series = _parseResultMulti.Series,
                ParsedWorkInfo = new ParsedWorkInfo { FullVolume = true, Quality = new QualityModel(release), Languages = new List<Language> { Language.English } },
                Works = new List<Work> { volume },
                CustomFormats = new List<CustomFormat>()
            };
        }

        [Test]
        public void should_not_upgrade_chapter_files_with_worse_volume_pack()
        {
            var remoteWork = GivenVolumeReleaseOverChapterFiles(Quality.ScanLQ, Quality.RetailLQ, Quality.RetailLQ);

            _upgradeDisk.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_upgrade_chapter_files_with_better_volume_pack()
        {
            var remoteWork = GivenVolumeReleaseOverChapterFiles(Quality.RetailLQ, Quality.ScanLQ, Quality.ScanLQ);

            _upgradeDisk.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_upgrade_when_only_some_chapters_of_volume_pack_are_upgradable()
        {
            var remoteWork = GivenVolumeReleaseOverChapterFiles(Quality.RetailLQ, Quality.ScanLQ, Quality.HybridHQ);

            _upgradeDisk.IsSatisfiedBy(remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_use_file_upgrade_reason_for_single_volume_release()
        {
            var file = new WorkFile { Id = 100, Quality = new QualityModel(Quality.DigitalLQ), Languages = new List<Language> { Language.English } };
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { file } };
            var seriesWorks = new SeriesWorks { Works = new List<Work> { volume } };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(works => WorkCoverage.Build(works, seriesWorks, f => new List<Work> { volume }));

            var remoteWork = new RemoteWork
            {
                Series = _parseResultMulti.Series,
                ParsedWorkInfo = new ParsedWorkInfo { FullVolume = true, Quality = new QualityModel(Quality.DigitalLQ), Languages = new List<Language> { Language.English } },
                Works = new List<Work> { volume },
                CustomFormats = new List<CustomFormat>()
            };

            var result = _upgradeDisk.IsSatisfiedBy(remoteWork, new());

            result.Accepted.Should().BeFalse();
            result.Message.Should().NotContain("Volume pack");
        }
    }
}
