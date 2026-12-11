using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.RootFolders;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Series;

namespace NzbDrone.Api.Test.Series
{
    [TestFixture]
    public class SeriesLookupControllerFixture : TestBase<SeriesLookupController>
    {
        private readonly string _root = @"C:\library".AsOsAgnostic();
        private readonly string _folder = @"C:\library\Series Title".AsOsAgnostic();
        private NzbDrone.Core.Comic.Series _primarySeries;
        private NzbDrone.Core.Comic.Series _other;
        private NzbDrone.Core.Comic.Series _byId;

        [SetUp]
        public void Setup()
        {
            _primarySeries = new NzbDrone.Core.Comic.Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Series Title" };
            _other = new NzbDrone.Core.Comic.Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Series Title of Other Series" };
            _byId = new NzbDrone.Core.Comic.Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000003"), Title = "Series Title (2012)" };

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Series Title", It.IsAny<Language>(), It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(() => new List<NzbDrone.Core.Comic.Series> { _primarySeries, _other, _byId });

            Mocker.GetMock<IRootFolderService>()
                  .Setup(s => s.All())
                  .Returns(new List<RootFolder> { new RootFolder { Path = _root } });
        }

        private void GivenGuess(NzbDrone.Core.Comic.Series series, IdentificationDecision decision, bool mixed = false)
        {
            var group = new LocalSeriesGroup(_folder, new List<LocalWorkEvidence>())
            {
                Candidate = series == null ? null : new CandidateSeries(series),
                Distance = new Distance(),
                Decision = decision,
                Mixed = mixed,
                Reasons = new List<string> { "no second agreeing fact" }
            };

            group.Distance.Add("title", 0.1);

            Mocker.GetMock<IFolderPresampleService>().Setup(s => s.Presample(_folder, It.IsAny<Language>())).Returns(group);
        }

        private List<string> Lookup(string path = null)
        {
            return Subject.Search("Series Title", Language.English.Id, path).Value.Select(r => r.Title).ToList();
        }

        [Test]
        public void should_put_presampled_guess_first()
        {
            GivenGuess(_byId, IdentificationDecision.NeedsReview);

            var results = Subject.Search("Series Title", Language.English.Id, _folder).Value.ToList();

            results.Select(r => r.Title).Should().Equal("Series Title (2012)", "Series Title", "Series Title of Other Series");
            results[0].MatchDecision.Should().Be(IdentificationDecision.NeedsReview);
            results[0].MatchDistance.Should().BeApproximately(0.1, 0.0001);
            results[0].MatchReasons.Should().Equal("no second agreeing fact");
            results[1].MatchDecision.Should().BeNull();
        }

        [Test]
        public void should_presample_unsorted_group_by_key()
        {
            var unsorted = @"C:\library\.unsorted".AsOsAgnostic();
            var group = new LocalSeriesGroup("title:seriestitle", new List<LocalWorkEvidence>()) { Candidate = new CandidateSeries(_byId), Distance = new Distance(), Decision = IdentificationDecision.NeedsReview };

            Mocker.GetMock<IFolderPresampleService>().Setup(s => s.PresampleGroup(unsorted, "title:seriestitle", It.IsAny<Language>())).Returns(group);

            Subject.Search("Series Title", Language.English.Id, unsorted, null, "title:seriestitle").Value.First().Title.Should().Be("Series Title (2012)");

            Mocker.GetMock<IFolderPresampleService>().Verify(v => v.Presample(It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_add_guess_missing_from_title_results()
        {
            var unlisted = new NzbDrone.Core.Comic.Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000004"), Title = "Series Title Deluxe" };
            GivenGuess(unlisted, IdentificationDecision.Automatic);

            Lookup(_folder).Should().Equal("Series Title Deluxe", "Series Title", "Series Title of Other Series", "Series Title (2012)");
        }

        [Test]
        public void should_flag_mixed_folder_without_guess()
        {
            GivenGuess(null, IdentificationDecision.Unknown, true);

            var results = Subject.Search("Series Title", Language.English.Id, _folder).Value.ToList();

            results.Select(r => r.Title).Should().Equal("Series Title", "Series Title of Other Series", "Series Title (2012)");
            results[0].MatchDecision.Should().Be(IdentificationDecision.Unknown);
            results[0].MatchReasons.Should().Equal("folder holds several series");
        }

        [Test]
        public void should_use_title_results_without_guess()
        {
            GivenGuess(null, IdentificationDecision.Unknown);

            Lookup(_folder).Should().Equal("Series Title", "Series Title of Other Series", "Series Title (2012)");
        }

        [Test]
        public void should_ignore_path_outside_root_folders()
        {
            Lookup(@"C:\etc".AsOsAgnostic()).Should().Equal("Series Title", "Series Title of Other Series", "Series Title (2012)");

            Mocker.GetMock<IFolderPresampleService>().Verify(v => v.Presample(It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_ignore_path_escaping_root_folder()
        {
            Lookup(@"C:\library\..\etc".AsOsAgnostic()).Should().Equal("Series Title", "Series Title of Other Series", "Series Title (2012)");

            Mocker.GetMock<IFolderPresampleService>().Verify(v => v.Presample(It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_not_presample_without_path()
        {
            Lookup().Should().Equal("Series Title", "Series Title of Other Series", "Series Title (2012)");

            Mocker.GetMock<IFolderPresampleService>().Verify(v => v.Presample(It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_send_links_creators_and_publishers_of_search_results()
        {
            _primarySeries.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "MangaBaka", Url = "https://mangabaka.org/1" } };
            _primarySeries.Creators = new List<Creator> { new Creator { Name = "Moon K. Avenue", Roles = new List<CreatorRole> { CreatorRole.Story } } };
            _primarySeries.Publishers = new List<SeriesPublisher> { new SeriesPublisher { Name = "Carpet Comics", Type = PublisherType.Original } };

            var resource = Subject.Search("Series Title", Language.English.Id, null).Value.First();

            resource.ExternalLinks.Select(l => l.Url).Should().Equal("https://mangabaka.org/1");
            resource.Creators.Should().ContainSingle().Which.Roles.Should().Equal(CreatorRole.Story);
            resource.Publishers.Select(p => (p.Name, p.Type)).Should().Equal(("Carpet Comics", PublisherType.Original));
        }

        [Test]
        public void should_load_translations_and_links_for_series_in_library()
        {
            _primarySeries.Id = 7;

            Mocker.GetMock<ISeriesTranslationService>()
                  .Setup(s => s.GetTranslations(7))
                  .Returns(new List<SeriesTranslation> { new SeriesTranslation { SeriesId = 7, Language = Language.German, Title = "Alternate Title (DE)" } });

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(7))
                  .Returns(new List<ExternalLink> { new ExternalLink { SeriesId = 7, Name = "Metron", Url = "https://metron.cloud/series/series-title" } });

            var resource = Subject.Search("Series Title", Language.English.Id, null).Value.First();

            resource.Translations.Should().ContainSingle().Which.Title.Should().Be("Alternate Title (DE)");
            resource.ExternalLinks.Select(l => l.Url).Should().Equal("https://metron.cloud/series/series-title");
        }

        [Test]
        public void should_build_folder_from_main_title()
        {
            _primarySeries.MainTitle = "Alternate Title";
            Mocker.GetMock<IBuildFileNames>().Setup(s => s.GetSeriesFolder(_primarySeries, "Alternate Title", null)).Returns("Alternate Title");

            var resource = Subject.Search("Series Title", Language.English.Id, null).Value.First();

            resource.Title.Should().Be("Series Title");
            resource.MainTitle.Should().Be("Alternate Title");
            resource.Folder.Should().Be("Alternate Title");
        }

        [Test]
        public void should_return_main_overview()
        {
            _primarySeries.MainOverview = "Main Overview";

            Subject.Search("Series Title", Language.English.Id, null).Value.First().MainOverview.Should().Be("Main Overview");
        }

        [Test]
        public void should_build_folder_from_title_without_main_title()
        {
            Mocker.GetMock<IBuildFileNames>().Setup(s => s.GetSeriesFolder(_primarySeries, null)).Returns("Series Title");

            Subject.Search("Series Title", Language.English.Id, null).Value.First().Folder.Should().Be("Series Title");
        }

        [Test]
        public void should_pass_content_ratings_to_search()
        {
            Subject.Search("Series Title", Language.English.Id, null, new[] { "safe", "suggestive" });

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Series Title", It.IsAny<Language>(), It.Is<IReadOnlyCollection<string>>(r => r.SequenceEqual(new[] { "safe", "suggestive" }))), Times.Once());
        }

        [TestCase(ContentRatingLevel.Safe, new[] { "safe" })]
        [TestCase(ContentRatingLevel.Suggestive, new[] { "safe", "suggestive" })]
        [TestCase(ContentRatingLevel.Erotica, new[] { "safe", "suggestive", "erotica" })]
        public void should_use_configured_content_rating_when_none_is_sent(ContentRatingLevel level, string[] expected)
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MaxContentRating).Returns(level);

            Subject.Search("Series Title", Language.English.Id, null);

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Series Title", It.IsAny<Language>(), It.Is<IReadOnlyCollection<string>>(r => r.SequenceEqual(expected))), Times.Once());
        }

        [Test]
        public void should_use_configured_content_rating_when_empty_list_is_sent()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MaxContentRating).Returns(ContentRatingLevel.Safe);

            Subject.Search("Series Title", Language.English.Id, null, Array.Empty<string>());

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Series Title", It.IsAny<Language>(), It.Is<IReadOnlyCollection<string>>(r => r.SequenceEqual(new[] { "safe" }))), Times.Once());
        }

        [Test]
        public void should_not_filter_when_configured_content_rating_is_pornographic()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MaxContentRating).Returns(ContentRatingLevel.Pornographic);

            Subject.Search("Series Title", Language.English.Id, null);

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Series Title", It.IsAny<Language>(), null), Times.Once());
        }

        [Test]
        public void should_prefer_sent_content_ratings_over_configured_level()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MaxContentRating).Returns(ContentRatingLevel.Safe);

            Subject.Search("Series Title", Language.English.Id, null, new[] { "erotica" });

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Series Title", It.IsAny<Language>(), It.Is<IReadOnlyCollection<string>>(r => r.SequenceEqual(new[] { "erotica" }))), Times.Once());
        }

        private void GivenFolderFormats(string template, string templateDe)
        {
            _primarySeries.Year = 2012;
            _primarySeries.Translations = new List<SeriesTranslation> { new SeriesTranslation { Language = Language.German, Title = "Alternate Title DE" } };

            Mocker.GetMock<INamingConfigService>().Setup(s => s.GetConfig()).Returns(new NamingConfig { SeriesFolderFormat = "{Series Title} [{Series Year}]" });
            Mocker.GetMock<IBuildFileNames>().Setup(s => s.GetSeriesFolder(_primarySeries, null)).Returns(template);
            Mocker.GetMock<IBuildFileNames>().Setup(s => s.GetSeriesFolder(_primarySeries, "Alternate Title DE", null)).Returns(templateDe);
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetSeriesFolder(_primarySeries, It.IsAny<string>(), It.Is<NamingConfig>(c => c != null && c.SeriesFolderFormat == "{Series Title}")))
                  .Returns<NzbDrone.Core.Comic.Series, string, NamingConfig>((_, t, _) => t);
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetSeriesFolder(_primarySeries, It.IsAny<string>(), It.Is<NamingConfig>(c => c != null && c.SeriesFolderFormat == "{Series TitleYear}")))
                  .Returns<NzbDrone.Core.Comic.Series, string, NamingConfig>((_, t, _) => $"{t} (2012)");
        }

        [Test]
        public void should_send_folder_options_with_template_first()
        {
            GivenFolderFormats("Series Title [2012]", "Alternate Title DE [2012]");

            var resource = Subject.Search("Series Title", Language.English.Id, null).Value.First();

            resource.Folder.Should().Be("Series Title [2012]");
            resource.FolderOptions.Should().Equal("Series Title [2012]", "Series Title", "Series Title (2012)");
            resource.Folders.Single().FolderOptions.Should().Equal("Alternate Title DE [2012]", "Alternate Title DE", "Alternate Title DE (2012)");
        }

        [Test]
        public void should_not_repeat_folder_options()
        {
            GivenFolderFormats("Series Title", "Alternate Title DE");

            var resource = Subject.Search("Series Title", Language.English.Id, null).Value.First();

            resource.FolderOptions.Should().Equal("Series Title", "Series Title (2012)");
            resource.Folders.Single().FolderOptions.Should().Equal("Alternate Title DE", "Alternate Title DE (2012)");
        }
    }
}
