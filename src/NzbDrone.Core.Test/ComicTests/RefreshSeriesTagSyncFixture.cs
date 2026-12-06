using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class RefreshSeriesTagSyncFixture : CoreTest<RefreshSeriesService>
    {
        private Series _series;
        private List<Work> _works;
        private List<ExternalLink> _storedLinks;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"))
                                     .With(s => s.Status = SeriesStatusType.Ongoing)
                                     .With(s => s.Language = Language.English)
                                     .With(s => s.MainTitle = "Title1")
                                     .With(s => s.MainOverview = "Overview1")
                                     .Build();

            _works = new List<Work> { new() { Id = 1 }, new() { Id = 2 } };
            _storedLinks = new List<ExternalLink> { new() { Name = "AniList", Url = "https://anilist.co/manga/1", RelationshipType = RelationshipType.Source } };

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(_series.Id)).Returns(_series);
            Mocker.GetMock<IAutoTaggingService>().Setup(s => s.GetTagChanges(_series)).Returns(new AutoTaggingChanges());
            Mocker.GetMock<IRefreshWorkService>().Setup(s => s.RefreshWorks(It.IsAny<Series>(), It.IsAny<SeriesInfo>())).Returns(new List<Work>());
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksBySeries(_series.Id)).Returns(_works);
            Mocker.GetMock<ISeriesExternalLinkService>().Setup(s => s.GetBySeriesId(_series.Id)).Returns(() => _storedLinks);
        }

        private void GivenSeriesInfo(Series series, List<ExternalLink> links)
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_series.ForeignSeriesId, Language.English))
                  .Returns(new SeriesInfo { Series = series, ExternalLinks = links });
        }

        private void VerifyAllWorksSynced(Times times)
        {
            Mocker.GetMock<IComicTagService>()
                  .Verify(v => v.SyncTags(It.Is<List<Work>>(l => l.Select(w => w.Id).SequenceEqual(new[] { 1, 2 }))), times);
        }

        [Test]
        public void should_sync_tags_of_all_works_when_source_links_change()
        {
            GivenSeriesInfo(_series.JsonClone(), new List<ExternalLink> { new() { Name = "AniList", Url = "https://anilist.co/manga/2", RelationshipType = RelationshipType.Source } });

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            VerifyAllWorksSynced(Times.Once());
        }

        [Test]
        public void should_not_sync_tags_of_all_works_when_links_are_unchanged()
        {
            GivenSeriesInfo(_series.JsonClone(), _storedLinks.Select(l => new ExternalLink { Name = l.Name, Url = l.Url, RelationshipType = l.RelationshipType }).ToList());

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            VerifyAllWorksSynced(Times.Never());
        }

        [Test]
        public void should_store_links_before_syncing_tags()
        {
            var calls = new List<string>();
            var links = new List<ExternalLink> { new() { Name = "AniList", Url = "https://anilist.co/manga/2", RelationshipType = RelationshipType.Source } };

            GivenSeriesInfo(_series.JsonClone(), links);
            Mocker.GetMock<ISeriesExternalLinkService>().Setup(s => s.SyncExternalLinksForSeries(_series.Id, links)).Callback(() => calls.Add("links"));
            Mocker.GetMock<IComicTagService>().Setup(s => s.SyncTags(It.IsAny<List<Work>>())).Callback(() => calls.Add("tags"));

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            calls.Should().Equal("links", "tags");
        }

        [Test]
        public void should_sync_tags_of_all_works_when_rating_changes()
        {
            _series.Ratings = new Ratings { Value = 8.4m, Votes = 10 };
            var newSeriesInfo = _series.JsonClone();
            newSeriesInfo.Ratings = new Ratings { Value = 8.9m, Votes = 12 };

            GivenSeriesInfo(newSeriesInfo, _storedLinks);

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            VerifyAllWorksSynced(Times.Once());
        }

        [Test]
        public void should_sync_tags_of_all_works_when_alternative_names_change()
        {
            GivenSeriesInfo(_series.JsonClone(), _storedLinks.Select(l => new ExternalLink { Name = l.Name, Url = l.Url, RelationshipType = l.RelationshipType }).ToList());
            Mocker.GetMock<IComicTagTitleService>()
                  .SetupSequence(s => s.AlternativeNames(It.IsAny<Series>()))
                  .Returns(new List<ComicTagName> { new("オルタネートタイトル", "ja") })
                  .Returns(new List<ComicTagName> { new("オルタネートタイトル", "ja"), new("Alternate Title", "ja-Latn") });

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            VerifyAllWorksSynced(Times.Once());
        }

        [Test]
        public void should_localize_series_before_refreshing_works()
        {
            var info = new SeriesInfo { Series = _series.JsonClone(), ExternalLinks = _storedLinks, Translations = new List<SeriesTranslation> { new() { Language = Language.English, Title = "New Title" } } };
            Mocker.GetMock<IProvideSeriesInfo>().Setup(s => s.GetSeriesInfo(_series.ForeignSeriesId, Language.English)).Returns(info);

            string title = null;
            Mocker.GetMock<IRefreshWorkService>().Setup(s => s.RefreshWorks(It.IsAny<Series>(), It.IsAny<SeriesInfo>())).Callback<Series, SeriesInfo>((s, _) => title = s.Title).Returns(new List<Work>());

            Subject.Execute(new RefreshSeriesCommand(new List<int> { _series.Id }));

            title.Should().Be("New Title");
        }
    }
}
