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

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class RemoteSeriesCandidateIssueLinkFixture : CoreTest<RemoteSeriesCandidateService>
    {
        private Series _saga;

        [SetUp]
        public void Setup()
        {
            _saga = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Saga", Year = 2012 };

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries(It.IsAny<string>(), It.IsAny<Language>(), It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series>());

            Mocker.SetConstant<ISeriesIdentificationService>(Mocker.Resolve<SeriesIdentificationService>());
        }

        private static LocalWorkEvidence IssueFile(int issue, int issueId)
        {
            var name = $"Saga {issue:D3}.cbz";
            var file = new LocalWorkEvidence { Path = "/library/Folder/" + name, FolderTitle = "Folder", FileInfo = Parser.Parser.ParsePath(name) };
            file.Links.Add(new ExternalLink { Url = $"https://comicvine.gamespot.com/saga-{issue}/4000-{issueId}/" });

            return file;
        }

        [Test]
        public void should_resolve_folder_ids_before_comicvine_issue_links()
        {
            var link = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };
            var group = new LocalSeriesGroup("/library/Folder", new[] { IssueFile(1, 350000), IssueFile(2, 350001), IssueFile(3, 350002) }.ToList());
            group.FolderLinks.Add(link);

            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(link, Language.English)).Returns(_saga);

            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_saga);
        }

        [Test]
        public void should_resolve_series_from_comicvine_issue_links_without_other_ids()
        {
            var group = new LocalSeriesGroup("/library/Folder", new[] { IssueFile(1, 350000), IssueFile(2, 350001) }.ToList());

            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(It.Is<ExternalLink>(l => l.Url.Contains("4000-350000")), Language.English)).Returns(_saga);

            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_saga);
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
