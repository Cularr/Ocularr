using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class RemoteSeriesCandidateIssueLinkFixture : CoreTest<RemoteSeriesCandidateService>
    {
        private Series _primarySeries;

        [SetUp]
        public void Setup()
        {
            _primarySeries = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Series Title", Year = 2012 };

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries(It.IsAny<string>(), It.IsAny<Language>(), It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series>());

            Mocker.SetConstant<ISeriesIdentificationService>(Mocker.Resolve<SeriesIdentificationService>());
        }

        private static LocalWorkEvidence IssueFile(int issue, int issueId)
        {
            var name = $"Series Title {issue:D3}.cbz";
            var file = new LocalWorkEvidence { Path = "/library/Folder/" + name, FolderTitle = "Folder", FileInfo = Parser.Parser.ParsePath(name) };
            file.Links.Add(new ExternalLink { Url = $"https://comicvine.gamespot.com/series-title-{issue}/4000-{issueId}/" });

            return file;
        }

        [Test]
        public void should_resolve_folder_ids_before_comicvine_issue_links()
        {
            var link = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };
            var group = new LocalSeriesGroup("/library/Folder", new[] { IssueFile(1, 350000), IssueFile(2, 350001), IssueFile(3, 350002) }.ToList());
            group.FolderLinks.Add(link);

            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(link, Language.English)).Returns(_primarySeries);

            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
        }

        [Test]
        public void should_resolve_series_from_comicvine_issue_links_without_other_ids()
        {
            var group = new LocalSeriesGroup("/library/Folder", new[] { IssueFile(1, 350000), IssueFile(2, 350001) }.ToList());

            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(It.Is<ExternalLink>(l => l.Url.Contains("4000-350000")), Language.English)).Returns(_primarySeries);

            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
        }

        [Test]
        public void should_use_library_series_of_known_work_link_without_gutter_call()
        {
            var group = new LocalSeriesGroup("/library/Folder", new[] { IssueFile(1, 350000) }.ToList());

            Mocker.GetMock<IWorkExternalLinkService>()
                  .Setup(s => s.FindSeriesByLink(It.IsAny<ExternalLink>()))
                  .Returns(new List<Series> { _primarySeries });

            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
            Mocker.GetMock<IExternalLinkResolver>().Verify(s => s.Resolve(It.IsAny<ExternalLink>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_score_every_library_series_holding_a_shared_work()
        {
            var otherSeries = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Other Series", Year = 2015 };
            var file = new LocalWorkEvidence { Path = "/library/Folder/Other Series 001.cbz", FolderTitle = "Folder", SeriesTitle = "Other Series", Sources = EvidenceSources.Tags, FileInfo = Parser.Parser.ParsePath("Other Series 001.cbz") };
            file.Links.Add(new ExternalLink { Url = "https://comicvine.gamespot.com/other-series-1/4000-350000/" });

            Mocker.GetMock<IWorkExternalLinkService>()
                  .Setup(s => s.FindSeriesByLink(It.IsAny<ExternalLink>()))
                  .Returns(new List<Series> { _primarySeries, otherSeries });

            var group = new LocalSeriesGroup("/library/Folder", new List<LocalWorkEvidence> { file });
            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(otherSeries);
            Mocker.GetMock<IExternalLinkResolver>().Verify(s => s.Resolve(It.IsAny<ExternalLink>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_use_library_series_of_known_isbn_without_gutter_call()
        {
            var file = IssueFile(1, 350000);
            file.Links.Clear();
            file.Isbns.Add("9781607066019");

            Mocker.GetMock<IWorkExternalLinkService>()
                  .Setup(s => s.FindSeriesByIsbn("9781607066019"))
                  .Returns(new List<Series> { _primarySeries });

            var group = new LocalSeriesGroup("/library/Folder", new List<LocalWorkEvidence> { file });
            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
            group.Candidate.IsbnMatch.Should().BeTrue();
            Mocker.GetMock<ISearchForNewSeries>().Verify(s => s.SearchForNewSeriesByWorkId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_finish_local_lookups_before_calling_gutter()
        {
            var file = IssueFile(1, 350000);
            file.Links.Clear();
            file.Links.Add(new ExternalLink { Url = "https://metron.cloud/issue/series-title-2012-1/" });
            file.Isbns.Add("9781607066019");

            Mocker.GetMock<IWorkExternalLinkService>()
                  .Setup(s => s.FindSeriesByIsbn("9781607066019"))
                  .Returns(new List<Series> { _primarySeries });

            var group = new LocalSeriesGroup("/library/Folder", new List<LocalWorkEvidence> { file });
            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
            Mocker.GetMock<IExternalLinkResolver>().Verify(s => s.Resolve(It.IsAny<ExternalLink>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_use_local_issue_link_before_remote_isbn()
        {
            var file = IssueFile(1, 350000);
            file.Isbns.Add("9781607066019");

            Mocker.GetMock<IWorkExternalLinkService>()
                  .Setup(s => s.FindSeriesByLink(It.IsAny<ExternalLink>()))
                  .Returns(new List<Series> { _primarySeries });

            var group = new LocalSeriesGroup("/library/Folder", new List<LocalWorkEvidence> { file });
            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
            Mocker.GetMock<ISearchForNewSeries>().Verify(s => s.SearchForNewSeriesByWorkId(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_look_up_only_one_comicvine_issue_link()
        {
            var group = new LocalSeriesGroup("/library/Folder", new[] { IssueFile(1, 350000), IssueFile(2, 350001), IssueFile(3, 350002) }.ToList());

            Subject.Identify(group, Language.English, "Folder");

            Mocker.GetMock<IExternalLinkResolver>().Verify(s => s.Resolve(It.IsAny<ExternalLink>(), It.IsAny<Language>()), Times.Once());
        }
    }
}
