using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class RemoteSeriesCandidateSearchFixture : CoreTest<RemoteSeriesCandidateService>
    {
        private Series _saga;

        [SetUp]
        public void Setup()
        {
            _saga = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Saga", Year = 2012 };

            Mocker.SetConstant<ISeriesIdentificationService>(Mocker.Resolve<SeriesIdentificationService>());
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Saga", Language.English, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { _saga });
        }

        private static LocalSeriesGroup Group(string name, int? pages = null)
        {
            var file = new LocalWorkEvidence { Path = "/library/Saga/" + name, FolderTitle = "Saga", PageCount = pages, FileInfo = Parser.Parser.ParsePath(name) };

            return new LocalSeriesGroup("/library/Saga", new List<LocalWorkEvidence> { file });
        }

        [Test]
        public void should_not_trust_isbn_when_tags_name_several_series()
        {
            var batman = new LocalWorkEvidence { Path = "/library/Mixed/Batman v01.cbz", SeriesTitle = "Batman", FileInfo = Parser.Parser.ParsePath("Batman v01.cbz") };
            var detective = new LocalWorkEvidence { Path = "/library/Mixed/Detective Comics v01.cbz", SeriesTitle = "Detective Comics", FileInfo = Parser.Parser.ParsePath("Detective Comics v01.cbz") };
            batman.Isbns.Add("9781401235420");
            var group = new LocalSeriesGroup("/library/Mixed", new List<LocalWorkEvidence> { batman, detective });

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeriesByWorkId("isbn", "9781401235420", Language.English))
                  .Returns(new List<Series> { new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Batman", Year = 2011 } });

            Subject.Identify(group, Language.English, "Mixed");

            group.Mixed.Should().BeTrue();
            group.Decision.Should().NotBe(IdentificationDecision.Automatic);
        }

        [Test]
        public void should_load_works_of_automatic_candidate_when_files_have_cover_years()
        {
            var group = Group("Saga 001 (2012) (Digital).cbz");
            group.Files[0].Year = 2012;
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_saga.ForeignSeriesId, Language.English))
                  .Returns(new SeriesInfo { Series = _saga, Works = new List<Work> { new Work { Number = 1, ReleaseDate = "2012-03-14" } } });
            Mocker.GetMock<ISeriesCandidateService>()
                  .Setup(s => s.MapWorks(It.IsAny<CandidateSeries>(), It.IsAny<IEnumerable<LocalWorkEvidence>>(), It.IsAny<SeriesWorks>()))
                  .Callback<CandidateSeries, IEnumerable<LocalWorkEvidence>, SeriesWorks>((c, f, w) => c.MappedWorks = f.ToDictionary(e => e.Path, _ => w.Works));

            Subject.Identify(group, Language.English, "Saga");

            group.Decision.Should().Be(IdentificationDecision.Automatic);
            Mocker.GetMock<IProvideSeriesInfo>().Verify(s => s.GetSeriesInfo(_saga.ForeignSeriesId, Language.English), Times.Once());
        }

        [Test]
        public void should_load_works_of_review_candidate_when_files_have_cover_years()
        {
            var group = Group("Saga 001 (2012) (Digital).cbz");
            group.Files[0].Year = 2012;
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Saga", Language.English, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { _saga, new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Saga", Year = 2012 } });

            Subject.Identify(group, Language.English, "Saga");

            group.Decision.Should().Be(IdentificationDecision.NeedsReview);
            Mocker.GetMock<IProvideSeriesInfo>().Verify(s => s.GetSeriesInfo(It.IsAny<Guid>(), Language.English), Times.Once());
        }

        [Test]
        public void should_not_be_automatic_when_works_for_cover_years_cannot_be_loaded()
        {
            var group = Group("Saga 001 (2012) (Digital).cbz");
            group.Files[0].Year = 2012;
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_saga.ForeignSeriesId, Language.English))
                  .Throws(new HttpException(new HttpRequest("https://gutter.test"), new HttpResponse(new HttpRequest("https://gutter.test"), new HttpHeader(), "", HttpStatusCode.ServiceUnavailable)));

            Subject.Identify(group, Language.English, "Saga");

            group.Decision.Should().Be(IdentificationDecision.NeedsReview);
        }

        [Test]
        public void should_search_titles_within_allowed_content_ratings()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.MaxContentRating).Returns(ContentRatingLevel.Suggestive);

            Subject.Identify(Group("Saga 001.cbz"), Language.English, "Saga");

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Saga", Language.English, It.Is<IReadOnlyCollection<string>>(r => r.SequenceEqual(new[] { "safe", "suggestive" }))), Times.Once());
        }

        [Test]
        public void should_keep_search_result_when_work_lookup_times_out()
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_saga.ForeignSeriesId, Language.English))
                  .Throws(new WebException("timed out", WebExceptionStatus.Timeout));

            var group = Group("Saga 001.cbz", 44);
            Subject.Identify(group, Language.English, "Saga");

            group.Candidate.Series.Should().BeSameAs(_saga);
        }

        [Test]
        public void should_prefer_file_ids_over_stale_folder_ids()
        {
            var other = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Monstress", Year = 2015 };
            var fileLink = new ExternalLink { Name = "Metron", ExternalId = "1" };
            var folderLink = new ExternalLink { Name = "ComicVine", ExternalId = "2" };
            var group = Group("Saga 001.cbz");
            group.Files[0].Links.Add(fileLink);
            group.FolderLinks.Add(folderLink);

            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(fileLink, Language.English)).Returns(_saga);
            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(folderLink, Language.English)).Returns(other);

            Subject.Identify(group, Language.English, "Saga");

            group.Mixed.Should().BeFalse();
            group.Candidate.Series.Should().BeSameAs(_saga);
        }

        [Test]
        public void should_keep_a_title_search_after_unknown_isbns()
        {
            var group = new LocalSeriesGroup("/library/Folder", Enumerable.Range(1, 3).Select(i =>
            {
                var file = new LocalWorkEvidence { Path = $"/library/Folder/{i:D2}.cbz", SeriesTitle = "Saga", Sources = EvidenceSources.Tags };
                file.Isbns.Add($"978000000000{i}");
                return file;
            }).ToList());

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeriesByWorkId("isbn", It.IsAny<string>(), It.IsAny<Language>()))
                  .Returns(new List<Series>());

            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_saga);
        }

        [Test]
        public void should_lay_out_temporary_works_for_numbered_specials()
        {
            var special = new Work { ForeignWorkId = new Guid("00000000-0000-0000-0000-000000000101"), Kind = WorkKind.Volume, Number = 0 };
            var chapter = new Work { ForeignWorkId = new Guid("00000000-0000-0000-0000-000000000201"), Kind = WorkKind.Chapter, Number = 1 };
            var info = new SeriesInfo
            {
                Works = new List<Work> { special, chapter },
                Bindings = new List<ForeignWorkBinding> { new ForeignWorkBinding(special.ForeignWorkId, chapter.ForeignWorkId) }
            };

            info.ToTemporarySeriesWorks();

            special.VolumeNumber.Should().Be(0);
            chapter.VolumeNumber.Should().Be(0);
        }
    }
}
