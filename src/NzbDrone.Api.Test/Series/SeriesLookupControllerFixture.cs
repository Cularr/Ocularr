using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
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
        private readonly string _folder = @"C:\library\Saga".AsOsAgnostic();
        private NzbDrone.Core.Comic.Series _saga;
        private NzbDrone.Core.Comic.Series _other;
        private NzbDrone.Core.Comic.Series _byId;

        [SetUp]
        public void Setup()
        {
            _saga = new NzbDrone.Core.Comic.Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Saga" };
            _other = new NzbDrone.Core.Comic.Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Saga of Tanya" };
            _byId = new NzbDrone.Core.Comic.Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000003"), Title = "Saga (2012)" };

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Saga", It.IsAny<Language>(), It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(() => new List<NzbDrone.Core.Comic.Series> { _saga, _other, _byId });

            Mocker.GetMock<IRootFolderService>()
                  .Setup(s => s.All())
                  .Returns(new List<RootFolder> { new RootFolder { Path = _root } });
        }

        private void GivenLinks(params ExternalLink[] links)
        {
            Mocker.GetMock<ILibraryIdReader>().Setup(s => s.Read(_folder)).Returns(links.ToList());
        }

        private void GivenResolved(ExternalLink link, NzbDrone.Core.Comic.Series series)
        {
            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(link, It.IsAny<Language>())).Returns(series);
        }

        private List<string> Lookup(string path = null)
        {
            return Subject.Search("Saga", Language.English.Id, path).Value.Select(r => r.Title).ToList();
        }

        [Test]
        public void should_put_series_matched_by_stored_id_first()
        {
            var link = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };
            GivenLinks(link);
            GivenResolved(link, _byId);

            Lookup(_folder).Should().Equal("Saga (2012)", "Saga", "Saga of Tanya");
        }

        [Test]
        public void should_use_title_results_when_stored_ids_disagree()
        {
            var first = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };
            var second = new ExternalLink { Name = "Metron", ExternalId = "2185" };
            GivenLinks(first, second);
            GivenResolved(first, _byId);
            GivenResolved(second, _other);

            Lookup(_folder).Should().Equal("Saga", "Saga of Tanya", "Saga (2012)");
        }

        [Test]
        public void should_use_title_results_when_stored_ids_are_unknown()
        {
            GivenLinks(new ExternalLink { Name = "ComicVine", ExternalId = "1" });

            Lookup(_folder).Should().Equal("Saga", "Saga of Tanya", "Saga (2012)");
        }

        [Test]
        public void should_ignore_path_outside_root_folders()
        {
            Lookup(@"C:\etc".AsOsAgnostic()).Should().Equal("Saga", "Saga of Tanya", "Saga (2012)");

            Mocker.GetMock<ILibraryIdReader>().Verify(v => v.Read(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_ignore_path_escaping_root_folder()
        {
            Lookup(@"C:\library\..\etc".AsOsAgnostic()).Should().Equal("Saga", "Saga of Tanya", "Saga (2012)");

            Mocker.GetMock<ILibraryIdReader>().Verify(v => v.Read(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_not_read_ids_without_path()
        {
            Lookup().Should().Equal("Saga", "Saga of Tanya", "Saga (2012)");

            Mocker.GetMock<ILibraryIdReader>().Verify(v => v.Read(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_add_id_match_missing_from_title_results()
        {
            var unlisted = new NzbDrone.Core.Comic.Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000004"), Title = "Saga Deluxe" };
            var link = new ExternalLink { Url = "https://metron.cloud/series/saga-deluxe/" };
            GivenLinks(link);
            GivenResolved(link, unlisted);

            Lookup(_folder).Should().Equal("Saga Deluxe", "Saga", "Saga of Tanya", "Saga (2012)");
        }

        [Test]
        public void should_send_links_creators_and_publishers_of_search_results()
        {
            _saga.ExternalLinks = new List<ExternalLink> { new ExternalLink { Name = "MangaBaka", Url = "https://mangabaka.org/1" } };
            _saga.Creators = new List<Creator> { new Creator { Name = "Brian K. Vaughan", Roles = new List<CreatorRole> { CreatorRole.Story } } };
            _saga.Publishers = new List<SeriesPublisher> { new SeriesPublisher { Name = "Image Comics", Type = PublisherType.Original } };

            var resource = Subject.Search("Saga", Language.English.Id, null).Value.First();

            resource.ExternalLinks.Select(l => l.Url).Should().Equal("https://mangabaka.org/1");
            resource.Creators.Should().ContainSingle().Which.Roles.Should().Equal(CreatorRole.Story);
            resource.Publishers.Select(p => (p.Name, p.Type)).Should().Equal(("Image Comics", PublisherType.Original));
        }

        [Test]
        public void should_load_translations_and_links_for_series_in_library()
        {
            _saga.Id = 7;

            Mocker.GetMock<ISeriesTranslationService>()
                  .Setup(s => s.GetTranslations(7))
                  .Returns(new List<SeriesTranslation> { new SeriesTranslation { SeriesId = 7, Language = Language.German, Title = "Saga (DE)" } });

            Mocker.GetMock<IExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(7))
                  .Returns(new List<ExternalLink> { new ExternalLink { SeriesId = 7, Name = "Metron", Url = "https://metron.cloud/series/saga" } });

            var resource = Subject.Search("Saga", Language.English.Id, null).Value.First();

            resource.Translations.Should().ContainSingle().Which.Title.Should().Be("Saga (DE)");
            resource.ExternalLinks.Select(l => l.Url).Should().Equal("https://metron.cloud/series/saga");
        }

        [Test]
        public void should_not_put_novel_matched_by_stored_id_first()
        {
            var link = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };
            _byId.SeriesType = SeriesType.Novel;
            GivenLinks(link);
            GivenResolved(link, _byId);

            Lookup(_folder).Should().Equal("Saga", "Saga of Tanya", "Saga (2012)");
        }

        [Test]
        public void should_build_folder_from_main_title()
        {
            _saga.MainTitle = "Saga Main";
            Mocker.GetMock<IBuildFileNames>().Setup(s => s.GetSeriesFolder(_saga, "Saga Main", null)).Returns("Saga Main");

            var resource = Subject.Search("Saga", Language.English.Id, null).Value.First();

            resource.Title.Should().Be("Saga");
            resource.MainTitle.Should().Be("Saga Main");
            resource.Folder.Should().Be("Saga Main");
        }

        [Test]
        public void should_build_folder_from_title_without_main_title()
        {
            Mocker.GetMock<IBuildFileNames>().Setup(s => s.GetSeriesFolder(_saga, null)).Returns("Saga");

            Subject.Search("Saga", Language.English.Id, null).Value.First().Folder.Should().Be("Saga");
        }

        [Test]
        public void should_pass_content_ratings_to_search()
        {
            Subject.Search("Saga", Language.English.Id, null, new[] { "safe", "suggestive" });

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Saga", It.IsAny<Language>(), It.Is<IReadOnlyCollection<string>>(r => r.SequenceEqual(new[] { "safe", "suggestive" }))), Times.Once());
        }

        [TestCase(ContentRatingLevel.Safe, new[] { "safe" })]
        [TestCase(ContentRatingLevel.Suggestive, new[] { "safe", "suggestive" })]
        [TestCase(ContentRatingLevel.Erotica, new[] { "safe", "suggestive", "erotica" })]
        public void should_use_configured_content_rating_when_none_is_sent(ContentRatingLevel level, string[] expected)
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MaxContentRating).Returns(level);

            Subject.Search("Saga", Language.English.Id, null);

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Saga", It.IsAny<Language>(), It.Is<IReadOnlyCollection<string>>(r => r.SequenceEqual(expected))), Times.Once());
        }

        [Test]
        public void should_use_configured_content_rating_when_empty_list_is_sent()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MaxContentRating).Returns(ContentRatingLevel.Safe);

            Subject.Search("Saga", Language.English.Id, null, Array.Empty<string>());

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Saga", It.IsAny<Language>(), It.Is<IReadOnlyCollection<string>>(r => r.SequenceEqual(new[] { "safe" }))), Times.Once());
        }

        [Test]
        public void should_not_filter_when_configured_content_rating_is_pornographic()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MaxContentRating).Returns(ContentRatingLevel.Pornographic);

            Subject.Search("Saga", Language.English.Id, null);

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Saga", It.IsAny<Language>(), null), Times.Once());
        }

        [Test]
        public void should_prefer_sent_content_ratings_over_configured_level()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MaxContentRating).Returns(ContentRatingLevel.Safe);

            Subject.Search("Saga", Language.English.Id, null, new[] { "erotica" });

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Saga", It.IsAny<Language>(), It.Is<IReadOnlyCollection<string>>(r => r.SequenceEqual(new[] { "erotica" }))), Times.Once());
        }
    }
}
