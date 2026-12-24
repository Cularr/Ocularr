using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using DryIoc.ImTools;
using FluentAssertions;
using Moq;
using NLog;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.IndexerTests.NewznabTests
{
    [TestFixture]
    public class NewznabFixture : CoreTest<Newznab>
    {
        private NewznabCapabilities _caps;

        [SetUp]
        public void Setup()
        {
            Subject.Definition = new IndexerDefinition()
            {
                Id = 5,
                Name = "Newznab",
                Settings = new NewznabSettings()
                {
                    BaseUrl = "http://indexer.local/",
                    Categories = new int[] { 1 }
                }
            };

            _caps = new NewznabCapabilities();
            Mocker.GetMock<INewznabCapabilitiesProvider>()
                .Setup(v => v.GetCapabilities(It.IsAny<NewznabSettings>()))
                .Returns(_caps);
        }

        [Test]
        public async Task should_parse_recent_feed_from_newznab_nzb_su()
        {
            var recentFeed = ReadAllText(@"Files/Indexers/Newznab/newznab_nzb_su.xml");

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.Is<HttpRequest>(v => v.Method == HttpMethod.Get)))
                .ReturnsAsync((HttpRequest r, CancellationToken _) => new HttpResponse(r, new HttpHeader(), recentFeed));

            var releases = await Subject.FetchRecent();

            releases.Should().HaveCount(100);

            var releaseInfo = releases.First();

            releaseInfo.Title.Should().Be("Series.Title.S03E05.720p.HDTV.X264-DIMENSION");
            releaseInfo.DownloadProtocol.Should().Be(DownloadProtocol.Usenet);
            releaseInfo.DownloadUrl.Should().Be("http://nzb.su/getnzb/24967ef4c2e26296c65d3bbfa97aa8fe.nzb&i=37292&r=xxx");
            releaseInfo.InfoUrl.Should().Be("http://nzb.su/details/24967ef4c2e26296c65d3bbfa97aa8fe");
            releaseInfo.CommentUrl.Should().Be("http://nzb.su/details/24967ef4c2e26296c65d3bbfa97aa8fe#comments");
            releaseInfo.IndexerId.Should().Be(Subject.Definition.Id);
            releaseInfo.Indexer.Should().Be(Subject.Definition.Name);
            releaseInfo.PublishDate.Should().Be(DateTime.Parse("2012/02/27 16:09:39"));
            releaseInfo.Size.Should().Be(1183105773);
        }

        [Test]
        public async Task should_parse_recent_feed_from_newznab_animetosho()
        {
            var recentFeed = ReadAllText(@"Files/Indexers/Torznab/torznab_animetosho.xml");

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.Is<HttpRequest>(v => v.Method == HttpMethod.Get)))
                .ReturnsAsync((HttpRequest r, CancellationToken _) => new HttpResponse(r, new HttpHeader(), recentFeed));

            var releases = await Subject.FetchRecent();

            releases.Should().HaveCount(1);

            releases.First().Should().BeOfType<ReleaseInfo>();
            var releaseInfo = releases.First();

            releaseInfo.Title.Should().Be("[HorribleSubs] Series Title - 07 [720p].mkv");
            releaseInfo.DownloadProtocol.Should().Be(DownloadProtocol.Usenet);
            releaseInfo.DownloadUrl.Should().Be("http://storage.localhost/nzb/123452.nzb");
            releaseInfo.InfoUrl.Should().Be("https://localhost/view/horriblesubs-series-title-07-720p-mkv.123452");
            releaseInfo.CommentUrl.Should().Be("https://localhost/view/horriblesubs-series-title-07-720p-mkv.123452");
            releaseInfo.Indexer.Should().Be(Subject.Definition.Name);
            releaseInfo.PublishDate.Should().Be(DateTime.Parse("Mon, 15 May 2017 19:15:56 +0000").ToUniversalTime());
            releaseInfo.Size.Should().Be(473987489);
            releaseInfo.ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000000"));
        }

        [Test]
        public void should_use_best_pagesize_reported_by_caps()
        {
            _caps.MaxPageSize = 30;
            _caps.DefaultPageSize = 25;

            Subject.PageSize.Should().Be(30);
        }

        [Test]
        public void should_not_use_pagesize_over_100_even_if_reported_in_caps()
        {
            _caps.MaxPageSize = 250;
            _caps.DefaultPageSize = 25;

            Subject.PageSize.Should().Be(100);
        }

        [Test]
        public void should_use_pagesize_over_100_if_reported_in_caps()
        {
            _caps.MaxPageSize = 250;
            _caps.DefaultPageSize = 200;

            Subject.PageSize.Should().Be(200);
        }

        [Test]
        public async Task should_record_indexer_failure_if_caps_throw()
        {
            var request = new HttpRequest("http://my.indexer.com");
            var response = new HttpResponse(request, new HttpHeader(), Array.Empty<byte>(), (HttpStatusCode)429);
            response.Headers["Retry-After"] = "300";

            Mocker.GetMock<INewznabCapabilitiesProvider>()
                .Setup(v => v.GetCapabilities(It.IsAny<NewznabSettings>()))
                .Throws(new TooManyRequestsException(request, response));

            _caps.MaxPageSize = 30;
            _caps.DefaultPageSize = 25;

            var releases = await Subject.FetchRecent();

            releases.Should().BeEmpty();

            Mocker.GetMock<IIndexerStatusService>()
                  .Verify(v => v.RecordFailure(It.IsAny<int>(), TimeSpan.FromMinutes(5.0), true), Times.Once());

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public async Task should_parse_languages()
        {
            var recentFeed = ReadAllText(@"Files/Indexers/Newznab/newznab_language.xml");

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.Is<HttpRequest>(v => v.Method == HttpMethod.Get)))
                .ReturnsAsync((HttpRequest r, CancellationToken _) => new HttpResponse(r, new HttpHeader(), recentFeed));

            var releases = await Subject.FetchRecent();

            releases.Should().HaveCount(100);

            releases[0].Languages.Should().BeEquivalentTo(new[] { Language.English, Language.Japanese });
            releases[1].Languages.Should().BeEquivalentTo(new[] { Language.English, Language.Spanish });
            releases[2].Languages.Should().BeEquivalentTo(new[] { Language.French });
            releases[3].Languages.Should().BeEquivalentTo(new[] { Language.PortugueseBrazil, Language.Norwegian });
            releases[4].Languages.Should().BeEquivalentTo(new[] { Language.PortugueseBrazil, Language.Norwegian });
        }

        [TestCase("no custom attributes")]
        [TestCase("prematch=1 attribute", IndexerFlags.Scene)]
        [TestCase("haspretime=1 attribute", IndexerFlags.Scene)]
        [TestCase("prematch=0 attribute")]
        [TestCase("haspretime=0 attribute")]
        [TestCase("nuked=1 attribute", IndexerFlags.Nuked)]
        [TestCase("nuked=0 attribute")]
        [TestCase("prematch=1 and nuked=1 attributes", IndexerFlags.Scene, IndexerFlags.Nuked)]
        [TestCase("haspretime=0 and nuked=0 attributes")]
        [TestCase("subs=eng")]
        [TestCase("subs=''")]
        [TestCase("tag=scene attribute", IndexerFlags.Scene)]
        public async Task should_parse_indexer_flags(string releaseGuid, params IndexerFlags[] indexerFlags)
        {
            var feed = ReadAllText(@"Files/Indexers/Newznab/newznab_indexerflags.xml");

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.Is<HttpRequest>(v => v.Method == HttpMethod.Get)))
                .ReturnsAsync((HttpRequest r, CancellationToken _) => new HttpResponse(r, new HttpHeader(), feed));

            var releases = await Subject.FetchRecent();

            var release = releases.Should().ContainSingle(r => r.Guid == releaseGuid).Subject;

            indexerFlags.ForEach(f => release.IndexerFlags.Should().HaveFlag(f));
        }

        [Test]
        public async Task should_not_flag_subtitles()
        {
            var feed = ReadAllText(@"Files/Indexers/Newznab/newznab_indexerflags.xml");

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.Is<HttpRequest>(v => v.Method == HttpMethod.Get)))
                .ReturnsAsync((HttpRequest r, CancellationToken _) => new HttpResponse(r, new HttpHeader(), feed));

            var releases = await Subject.FetchRecent();

            releases.Should().ContainSingle(r => r.Guid == "subs=eng").Subject.IndexerFlags.Should().Be((IndexerFlags)0);
        }

        private SpecialChapterSearchCriteria GivenTitleSearch(string feedFile)
        {
            _caps.SupportedComicSearchParameters = new[] { "q", "season", "ep" };

            var feed = ReadAllText(feedFile);

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.Is<HttpRequest>(v => v.Method == HttpMethod.Get)))
                .ReturnsAsync((HttpRequest r, CancellationToken _) => new HttpResponse(r, new HttpHeader(), feed));

            return new SpecialChapterSearchCriteria
            {
                Series = new Series { Title = "Title" },
                SceneTitles = new List<string> { "Title" },
                ChapterQueryTitles = new[] { "Title" },
                Works = new List<Work>(),
                SinglePage = true
            };
        }

        [Test]
        public async Task should_mark_title_search_complete_when_page_is_not_full()
        {
            var criteria = GivenTitleSearch(@"Files/Indexers/Newznab/newznab_indexerflags.xml");

            await Subject.Fetch(criteria);

            criteria.CompleteIndexerIds.Keys.Should().Equal(Subject.Definition.Id);
        }

        [Test]
        public async Task should_not_mark_title_search_complete_when_page_is_full()
        {
            var criteria = GivenTitleSearch(@"Files/Indexers/Newznab/newznab_nzb_su.xml");

            await Subject.Fetch(criteria);

            criteria.CompleteIndexerIds.Should().BeEmpty();
            Mocker.GetMock<IHttpClient>().Verify(o => o.ExecuteAsync(It.IsAny<HttpRequest>()), Times.Once());
        }

        [Test]
        public async Task should_not_mark_title_search_complete_when_request_fails()
        {
            var criteria = GivenTitleSearch(@"Files/Indexers/Newznab/newznab_indexerflags.xml");

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.IsAny<HttpRequest>()))
                .ThrowsAsync(new WebException("boom", WebExceptionStatus.ConnectFailure));

            await Subject.Fetch(criteria);

            criteria.CompleteIndexerIds.Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public async Task should_not_mark_title_search_complete_when_full_page_has_unparsable_items()
        {
            var criteria = GivenTitleSearch(@"Files/Indexers/Newznab/newznab_nzb_su.xml");
            var feed = ReadAllText(@"Files/Indexers/Newznab/newznab_nzb_su.xml");
            var start = feed.IndexOf("<pubDate>", StringComparison.Ordinal);
            var end = feed.IndexOf("</pubDate>", start, StringComparison.Ordinal);
            feed = string.Concat(feed.AsSpan(0, start), "<pubDate>not a date", feed.AsSpan(end));

            Mocker.GetMock<IHttpClient>()
                .Setup(o => o.ExecuteAsync(It.Is<HttpRequest>(v => v.Method == HttpMethod.Get)))
                .ReturnsAsync((HttpRequest r, CancellationToken _) => new HttpResponse(r, new HttpHeader(), feed));

            var releases = await Subject.Fetch(criteria);

            releases.Should().HaveCount(99);
            criteria.CompleteIndexerIds.Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public async Task should_route_title_search_through_fetch_override()
        {
            var criteria = GivenTitleSearch(@"Files/Indexers/Newznab/newznab_indexerflags.xml");

            var subject = Mocker.Resolve<CountingNewznab>();
            subject.Definition = Subject.Definition;

            await subject.Fetch(criteria);

            subject.FetchCount.Should().Be(1);
            criteria.CompleteIndexerIds.Keys.Should().Equal(Subject.Definition.Id);
        }

        [Test]
        public async Task should_not_mark_paged_title_search_complete()
        {
            var criteria = GivenTitleSearch(@"Files/Indexers/Newznab/newznab_indexerflags.xml");
            criteria.SinglePage = false;

            await Subject.Fetch(criteria);

            criteria.CompleteIndexerIds.Should().BeEmpty();
        }
    }

    public class CountingNewznab : Newznab
    {
        public CountingNewznab(INewznabCapabilitiesProvider capabilitiesProvider,
            IHttpClient httpClient,
            IIndexerStatusService indexerStatusService,
            IConfigService configService,
            IParsingService parsingService,
            ISeriesExternalLinkService seriesExternalLinkService,
            Logger logger,
            ILocalizationService localizationService)
            : base(capabilitiesProvider, httpClient, indexerStatusService, configService, parsingService, seriesExternalLinkService, logger, localizationService)
        {
        }

        public int FetchCount { get; private set; }

        protected override Task<IList<ReleaseInfo>> FetchReleases(Func<IIndexerRequestGenerator, IndexerPageableRequestChain> pageableRequestChainSelector, bool isRecent = false, Action allResultsFetched = null)
        {
            FetchCount++;

            return base.FetchReleases(pageableRequestChainSelector, isRecent, allResultsFetched);
        }
    }
}
