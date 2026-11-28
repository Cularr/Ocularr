using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkExternalLinkServiceFixture : CoreTest<WorkExternalLinkService>
    {
        private static readonly Guid ForeignWorkId = new("00000000-0000-0000-0000-000000000010");

        private List<WorkExternalLink> _stored;

        [SetUp]
        public void Setup()
        {
            _stored = new List<WorkExternalLink>();

            Mocker.SetConstant<Lazy<ISeriesService>>(new Lazy<ISeriesService>(() => Mocker.GetMock<ISeriesService>().Object));

            Mocker.GetMock<IWorkExternalLinkRepository>()
                  .Setup(s => s.GetByWorkIds(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _stored.Where(l => ids.Contains(l.WorkId)).ToList());

            Mocker.GetMock<IWorkExternalLinkRepository>()
                  .Setup(s => s.FindByExternalId(It.IsAny<string>()))
                  .Returns<string>(id => _stored.Where(l => l.ExternalId == id).ToList());

            Mocker.GetMock<IWorkExternalLinkRepository>()
                  .Setup(s => s.FindByUrl(It.IsAny<string>()))
                  .Returns<string>(url => _stored.Where(l => l.Url == url).ToList());

            Mocker.GetMock<IWorkExternalLinkRepository>()
                  .Setup(s => s.FindWorkIdsByIsbn(It.IsAny<string>()))
                  .Returns(new List<int>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => ids.Select(id => new Series { Id = id }).ToList());
        }

        private static Work RemoteWork(params ExternalLink[] links)
        {
            return new Work { ForeignWorkId = ForeignWorkId, ExternalLinks = links.ToList() };
        }

        private static Work StoredWork()
        {
            return new Work { Id = 7, ForeignWorkId = ForeignWorkId };
        }

        private void GivenWorkInSeries(int workId, params int[] seriesIds)
        {
            Mocker.GetMock<IWorkLinkRepository>()
                  .Setup(s => s.GetByWorkIds(It.Is<List<int>>(ids => ids.Contains(workId))))
                  .Returns(seriesIds.Select(id => new WorkLink { WorkId = workId, SeriesId = id }).ToList());
        }

        [Test]
        public void should_insert_links_of_stored_work()
        {
            Subject.SyncLinks(new List<Work> { StoredWork() }, new List<Work> { RemoteWork(new ExternalLink { Name = "Comic Vine", ExternalId = "140529", Url = "https://comicvine.gamespot.com/issue/4000-140529/" }, new ExternalLink { Name = "OpenTome", ExternalId = "abc-1" }) });

            Mocker.GetMock<IWorkExternalLinkRepository>()
                  .Verify(v => v.InsertMany(It.Is<IList<WorkExternalLink>>(l => l.Count == 2 && l.All(w => w.WorkId == 7) && l.Any(w => w.Name == "OpenTome" && w.Url == null))), Times.Once());
        }

        [Test]
        public void should_update_changed_url_and_delete_missing_links()
        {
            _stored.Add(new WorkExternalLink { Id = 1, WorkId = 7, Name = "Comic Vine", ExternalId = "140529", Url = "https://comicvine.gamespot.com/old/4000-140529/" });
            _stored.Add(new WorkExternalLink { Id = 2, WorkId = 7, Name = "Metron", ExternalId = "1" });

            Subject.SyncLinks(new List<Work> { StoredWork() }, new List<Work> { RemoteWork(new ExternalLink { Name = "Comic Vine", ExternalId = "140529", Url = "https://comicvine.gamespot.com/new/4000-140529/" }) });

            Mocker.GetMock<IWorkExternalLinkRepository>()
                  .Verify(v => v.UpdateMany(It.Is<IList<WorkExternalLink>>(l => l.Count == 1 && l[0].Id == 1 && l[0].Url == "https://comicvine.gamespot.com/new/4000-140529/")), Times.Once());

            Mocker.GetMock<IWorkExternalLinkRepository>()
                  .Verify(v => v.DeleteMany(It.Is<List<int>>(l => l.SequenceEqual(new[] { 2 }))), Times.Once());
        }

        [Test]
        public void should_keep_links_of_works_missing_from_remote()
        {
            _stored.Add(new WorkExternalLink { Id = 1, WorkId = 7, Name = "Metron", ExternalId = "1" });

            Subject.SyncLinks(new List<Work> { StoredWork() }, new List<Work>());

            Mocker.GetMock<IWorkExternalLinkRepository>().Verify(v => v.DeleteMany(It.Is<List<int>>(l => l.Any())), Times.Never());
        }

        [TestCase("Comic Vine")]
        [TestCase("ComicVine")]
        [TestCase("comicvine")]
        public void should_find_series_by_name_and_id(string name)
        {
            _stored.Add(new WorkExternalLink { WorkId = 7, Name = "Comic Vine", ExternalId = "140529" });
            GivenWorkInSeries(7, 1, 2);

            Subject.FindSeriesByLink(new ExternalLink { Name = name, ExternalId = "140529" }).Select(s => s.Id).Should().BeEquivalentTo(new[] { 1, 2 });
        }

        [Test]
        public void should_not_find_series_by_id_of_other_source()
        {
            _stored.Add(new WorkExternalLink { WorkId = 7, Name = "Comic Vine", ExternalId = "140529" });
            GivenWorkInSeries(7, 1);

            Subject.FindSeriesByLink(new ExternalLink { Name = "Metron", ExternalId = "140529" }).Should().BeEmpty();
        }

        [Test]
        public void should_find_series_by_exact_url()
        {
            _stored.Add(new WorkExternalLink { WorkId = 7, Name = "Metron", ExternalId = "1", Url = "https://metron.cloud/issue/saga-2012-1/" });
            GivenWorkInSeries(7, 1);

            Subject.FindSeriesByLink(new ExternalLink { Url = "https://metron.cloud/issue/saga-2012-1/" }).Select(s => s.Id).Should().Equal(1);
        }

        [Test]
        public void should_find_series_by_comicvine_issue_url_with_other_slug()
        {
            _stored.Add(new WorkExternalLink { WorkId = 7, Name = "Comic Vine", ExternalId = "140529", Url = "https://comicvine.gamespot.com/cory-doctorows-futuristic-tales-of-the-here-and-no/4000-140529/" });
            GivenWorkInSeries(7, 1);

            Subject.FindSeriesByLink(new ExternalLink { Url = "https://comicvine.gamespot.com/issue/4000-140529/" }).Select(s => s.Id).Should().Equal(1);
        }

        [Test]
        public void should_find_series_by_isbn()
        {
            Mocker.GetMock<IWorkExternalLinkRepository>()
                  .Setup(s => s.FindWorkIdsByIsbn("9784088725093"))
                  .Returns(new List<int> { 7 });
            GivenWorkInSeries(7, 1, 2);

            Subject.FindSeriesByIsbn("9784088725093").Select(s => s.Id).Should().BeEquivalentTo(new[] { 1, 2 });
        }

        [Test]
        public void should_return_nothing_for_unknown_isbn()
        {
            Subject.FindSeriesByIsbn("9784088725093").Should().BeEmpty();
        }

        [Test]
        public void should_return_nothing_for_unknown_link()
        {
            Subject.FindSeriesByLink(new ExternalLink { Name = "Comic Vine", ExternalId = "1" }).Should().BeEmpty();
        }
    }
}
