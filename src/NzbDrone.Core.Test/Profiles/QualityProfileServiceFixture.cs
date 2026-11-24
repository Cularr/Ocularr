using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Profiles
{
    [TestFixture]
    public class QualityProfileServiceFixture : CoreTest<QualityProfileService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IImportListFactory>()
                  .Setup(s => s.All())
                  .Returns(new List<ImportListDefinition>());
        }

        [Test]
        public void default_profile_should_group_qualities_by_tier_except_cam_and_master()
        {
            Mocker.GetMock<ICustomFormatService>()
                  .Setup(s => s.All())
                  .Returns(new List<CustomFormat>());

            var profile = Subject.GetDefaultProfile("Test", Quality.ScanMQ, Quality.ScanMQ);

            profile.Items.Where(i => i.Quality == null).Select(i => i.Name).Should().Equal("ELQ", "LQ", "MQ", "HQ", "UHQ");

            var mq = profile.Items.Single(i => i.Name == "MQ");
            mq.Items.Select(i => i.Quality).Should().Equal(Quality.WebRipMQ, Quality.ScanMQ, Quality.RetailMQ, Quality.HybridMQ, Quality.DigitalMQ);
            mq.Allowed.Should().BeTrue();
            profile.Cutoff.Should().Be(mq.Id);

            profile.Items.Single(i => i.Quality == Quality.CamMQ).Allowed.Should().BeFalse();
            profile.Items.Single(i => i.Quality == Quality.Master).Allowed.Should().BeFalse();
            profile.Items.Should().Contain(i => i.Quality == Quality.DigitalVector);
            profile.Items.Should().Contain(i => i.Quality == Quality.MasterVector);
        }

        [Test]
        public void init_should_add_default_profiles()
        {
            Mocker.GetMock<ICustomFormatService>()
                  .Setup(s => s.All())
                  .Returns(new List<CustomFormat>());

            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IQualityProfileRepository>()
                .Verify(v => v.Insert(It.IsAny<QualityProfile>()), Times.Exactly(7));
        }

        [Test]

        // This confirms that new profiles are added only if no other profiles exists.
        // We don't want to keep adding them back if a user deleted them on purpose.
        public void Init_should_skip_if_any_profiles_already_exist()
        {
            Mocker.GetMock<IQualityProfileRepository>()
                  .Setup(s => s.All())
                  .Returns(Builder<QualityProfile>.CreateListOfSize(2).Build().ToList());

            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IQualityProfileRepository>()
                .Verify(v => v.Insert(It.IsAny<QualityProfile>()), Times.Never());
        }

        [Test]
        public void should_not_be_able_to_delete_profile_if_assigned_to_series()
        {
            var profile = Builder<QualityProfile>.CreateNew()
                                          .With(p => p.Id = 2)
                                          .Build();

            var seriesList = Builder<Series>.CreateListOfSize(3)
                                            .Random(1)
                                            .With(c => c.QualityProfileId = profile.Id)
                                            .Build().ToList();

            Mocker.GetMock<ISeriesService>().Setup(c => c.GetAllSeries()).Returns(seriesList);
            Mocker.GetMock<IQualityProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);

            Assert.Throws<QualityProfileInUseException>(() => Subject.Delete(profile.Id));

            Mocker.GetMock<IQualityProfileRepository>().Verify(c => c.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_delete_profile_if_not_assigned_to_series()
        {
            var seriesList = Builder<Series>.CreateListOfSize(3)
                                            .All()
                                            .With(c => c.QualityProfileId = 2)
                                            .Build().ToList();

            Mocker.GetMock<ISeriesService>().Setup(c => c.GetAllSeries()).Returns(seriesList);

            Subject.Delete(1);

            Mocker.GetMock<IQualityProfileRepository>().Verify(c => c.Delete(1), Times.Once());
        }

        [Test]
        public void should_not_be_able_to_delete_profile_if_root_folder_default()
        {
            Mocker.GetMock<IQualityProfileRepository>().Setup(c => c.Get(1)).Returns(new QualityProfile { Id = 1, Name = "Comics" });
            Mocker.GetMock<ISeriesService>().Setup(c => c.GetAllSeries()).Returns(new List<Series>());
            Mocker.GetMock<IRootFolderRepository>().Setup(c => c.All()).Returns(new List<RootFolder> { new RootFolder { DefaultQualityProfileId = 1 } });

            Assert.Throws<QualityProfileInUseException>(() => Subject.Delete(1));

            Mocker.GetMock<IQualityProfileRepository>().Verify(c => c.Delete(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_not_be_able_to_delete_profile_if_assigned_to_import_list()
        {
            var profile = Builder<QualityProfile>.CreateNew()
                                                 .With(p => p.Id = 1)
                                                 .Build();

            var seriesList = Builder<Series>.CreateListOfSize(3)
                                            .All()
                                            .With(c => c.QualityProfileId = 2)
                                            .Build().ToList();

            var importLists = Builder<ImportListDefinition>.CreateListOfSize(3)
                                                           .Random(1)
                                                           .Build().ToList();

            Mocker.GetMock<IQualityProfileRepository>().Setup(c => c.Get(profile.Id)).Returns(profile);
            Mocker.GetMock<ISeriesService>().Setup(c => c.GetAllSeries()).Returns(seriesList);

            Mocker.GetMock<IImportListFactory>()
                  .Setup(s => s.All())
                  .Returns(importLists);

            Assert.Throws<QualityProfileInUseException>(() => Subject.Delete(1));

            Mocker.GetMock<IQualityProfileRepository>().Verify(c => c.Delete(It.IsAny<int>()), Times.Never());
        }

        private void GivenLanguageFormats(params (Language Language, int Score, bool Negate, bool Except)[] formats)
        {
            var profile = new QualityProfile
            {
                Id = 7,
                FormatItems = formats.Select(f => new ProfileFormatItem
                {
                    Score = f.Score,
                    Format = new CustomFormat("Lang", new LanguageSpecification { Value = f.Language.Id, Negate = f.Negate, ExceptLanguage = f.Except })
                }).ToList()
            };

            Mocker.GetMock<IQualityProfileRepository>().Setup(s => s.Exists(7)).Returns(true);
            Mocker.GetMock<IQualityProfileRepository>().Setup(s => s.Get(7)).Returns(profile);
        }

        [Test]
        public void should_return_positively_scored_languages_by_score()
        {
            GivenLanguageFormats((Language.French, 5, false, false), (Language.German, 10, false, false), (Language.Spanish, -5, false, false));

            Subject.GetAcceptableLanguages(7, Language.Japanese).Should().Equal(Language.German, Language.French);
        }

        [Test]
        public void should_resolve_original_language()
        {
            GivenLanguageFormats((Language.Original, 10, false, false));

            Subject.GetAcceptableLanguages(7, Language.Korean).Should().Equal(Language.Korean);
        }

        [Test]
        public void should_ignore_negated_and_except_language_formats()
        {
            GivenLanguageFormats((Language.French, 10, true, false), (Language.German, 10, false, true));

            Subject.GetAcceptableLanguages(7, Language.Japanese).Should().BeEmpty();
        }
    }
}
