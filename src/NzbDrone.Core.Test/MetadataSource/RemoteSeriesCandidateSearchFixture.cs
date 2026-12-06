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
        private Series _primarySeries;

        [SetUp]
        public void Setup()
        {
            _primarySeries = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Series Title", Year = 2012 };

            Mocker.SetConstant<ISeriesIdentificationService>(Mocker.Resolve<SeriesIdentificationService>());
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Series Title", Language.English, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { _primarySeries });
        }

        private static LocalSeriesGroup Group(string name, int? pages = null)
        {
            var file = new LocalWorkEvidence { Path = "/library/Series Title/" + name, FolderTitle = "Series Title", PageCount = pages, FileInfo = Parser.Parser.ParsePath(name) };

            return new LocalSeriesGroup("/library/Series Title", new List<LocalWorkEvidence> { file });
        }

        [Test]
        public void should_not_trust_isbn_when_tags_name_several_series()
        {
            var thirdEvidence = new LocalWorkEvidence { Path = "/library/Mixed/Third Series v01.cbz", SeriesTitle = "Third Series", FileInfo = Parser.Parser.ParsePath("Third Series v01.cbz") };
            var detective = new LocalWorkEvidence { Path = "/library/Mixed/Other Series v01.cbz", SeriesTitle = "Other Series", FileInfo = Parser.Parser.ParsePath("Other Series v01.cbz") };
            thirdEvidence.Isbns.Add("9781401235420");
            var group = new LocalSeriesGroup("/library/Mixed", new List<LocalWorkEvidence> { thirdEvidence, detective });

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeriesByWorkId("isbn", "9781401235420", Language.English))
                  .Returns(new List<Series> { new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Third Series", Year = 2011 } });

            Subject.Identify(group, Language.English, "Mixed");

            group.Mixed.Should().BeTrue();
            group.Decision.Should().NotBe(IdentificationDecision.Automatic);
        }

        [Test]
        public void should_load_works_of_automatic_candidate_when_files_have_cover_years()
        {
            var group = Group("Series Title 001 (2012) (Digital).cbz");
            group.Files[0].Year = 2012;
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_primarySeries.ForeignSeriesId, Language.English))
                  .Returns(new SeriesInfo { Series = _primarySeries, Works = new List<Work> { new Work { Number = 1, ReleaseDate = "2012-03-14" } } });
            Mocker.GetMock<ISeriesCandidateService>()
                  .Setup(s => s.MapWorks(It.IsAny<CandidateSeries>(), It.IsAny<IEnumerable<LocalWorkEvidence>>(), It.IsAny<SeriesWorks>()))
                  .Callback<CandidateSeries, IEnumerable<LocalWorkEvidence>, SeriesWorks>((c, f, w) => c.MappedWorks = f.ToDictionary(e => e.Path, _ => w.Works));

            Subject.Identify(group, Language.English, "Series Title");

            group.Decision.Should().Be(IdentificationDecision.Automatic);
            Mocker.GetMock<IProvideSeriesInfo>().Verify(s => s.GetSeriesInfo(_primarySeries.ForeignSeriesId, Language.English), Times.Once());
        }

        [Test]
        public void should_load_works_of_review_candidate_when_files_have_cover_years()
        {
            var group = Group("Series Title 001 (2012) (Digital).cbz");
            group.Files[0].Year = 2012;
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Series Title", Language.English, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { _primarySeries, new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Series Title", Year = 2012 } });

            Subject.Identify(group, Language.English, "Series Title");

            group.Decision.Should().Be(IdentificationDecision.NeedsReview);
            Mocker.GetMock<IProvideSeriesInfo>().Verify(s => s.GetSeriesInfo(It.IsAny<Guid>(), Language.English), Times.Once());
        }

        [Test]
        public void should_not_be_automatic_when_works_for_cover_years_cannot_be_loaded()
        {
            var group = Group("Series Title 001 (2012) (Digital).cbz");
            group.Files[0].Year = 2012;
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_primarySeries.ForeignSeriesId, Language.English))
                  .Throws(new HttpException(new HttpRequest("https://gutter.test"), new HttpResponse(new HttpRequest("https://gutter.test"), new HttpHeader(), "", HttpStatusCode.ServiceUnavailable)));

            Subject.Identify(group, Language.English, "Series Title");

            group.Decision.Should().Be(IdentificationDecision.NeedsReview);
        }

        [Test]
        public void should_search_titles_within_allowed_content_ratings()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.MaxContentRating).Returns(ContentRatingLevel.Suggestive);

            Subject.Identify(Group("Series Title 001.cbz"), Language.English, "Series Title");

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(s => s.SearchForNewSeries("Series Title", Language.English, It.Is<IReadOnlyCollection<string>>(r => r.SequenceEqual(new[] { "safe", "suggestive" }))), Times.Once());
        }

        [Test]
        public void should_keep_search_result_when_work_lookup_times_out()
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_primarySeries.ForeignSeriesId, Language.English))
                  .Throws(new WebException("timed out", WebExceptionStatus.Timeout));

            var group = Group("Series Title 001.cbz", 44);
            Subject.Identify(group, Language.English, "Series Title");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
        }

        [Test]
        public void should_prefer_file_ids_over_stale_folder_ids()
        {
            var other = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Other Series", Year = 2015 };
            var fileLink = new ExternalLink { Name = "Metron", ExternalId = "1" };
            var folderLink = new ExternalLink { Name = "ComicVine", ExternalId = "2" };
            var group = Group("Series Title 001.cbz");
            group.Files[0].Links.Add(fileLink);
            group.FolderLinks.Add(folderLink);

            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(fileLink, Language.English)).Returns(_primarySeries);
            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(folderLink, Language.English)).Returns(other);

            Subject.Identify(group, Language.English, "Series Title");

            group.Mixed.Should().BeFalse();
            group.Candidate.Series.Should().BeSameAs(_primarySeries);
        }

        [Test]
        public void should_keep_a_title_search_after_unknown_isbns()
        {
            var group = new LocalSeriesGroup("/library/Folder", Enumerable.Range(1, 3).Select(i =>
            {
                var file = new LocalWorkEvidence { Path = $"/library/Folder/{i:D2}.cbz", SeriesTitle = "Series Title", Sources = EvidenceSources.Tags };
                file.Isbns.Add($"978000000000{i}");
                return file;
            }).ToList());

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeriesByWorkId("isbn", It.IsAny<string>(), It.IsAny<Language>()))
                  .Returns(new List<Series>());

            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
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
