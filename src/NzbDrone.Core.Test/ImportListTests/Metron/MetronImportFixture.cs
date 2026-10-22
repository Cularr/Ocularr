using System;
using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Metron;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ImportListTests.Metron
{
    [TestFixture]
    public class MetronImportFixture : CoreTest<MetronImport>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Definition = new ImportListDefinition
            {
                Settings = new MetronSettings
                {
                    ApiToken = "secret",
                    ListType = (int)MetronListType.Collection
                }
            };
        }

        private void GivenPage(int page, int first, int count, int seriesId = 0, bool hasNext = true)
        {
            var next = hasNext && count >= MetronRequestGenerator.PageSize ? $"\"https://metron.cloud/api/collection/?page={page + 1}\"" : "null";
            var results = Enumerable.Range(first, count).Select(i => $"{{ \"id\": {i}, \"issue\": {{ \"id\": {i}, \"series\": {{ \"id\": {(seriesId > 0 ? seriesId : i)}, \"name\": \"Series {i}\", \"volume\": 1, \"year_began\": 2020 }}, \"number\": \"1\", \"cover_date\": \"2020-01-01\" }}, \"quantity\": 1 }}");

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => r.Url.FullUri.EndsWith($"/collection/?page={page}"))))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), $"{{ \"count\": 0, \"next\": {next}, \"previous\": null, \"results\": [{string.Join(",", results)}] }}"));
        }

        [Test]
        public void should_send_at_most_twenty_requests_per_minute()
        {
            GivenPage(1, 1, 5);

            Subject.Fetch();

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => r.RateLimit >= TimeSpan.FromMinutes(1) / 20)), Times.Once());
        }

        [Test]
        public void should_stop_after_short_page()
        {
            GivenPage(1, 1, 100);
            GivenPage(2, 101, 5);

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(105);

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => r.Url.FullUri.EndsWith("?page=3"))), Times.Never());
        }

        [Test]
        public void should_fetch_next_page_when_issues_of_one_series_fill_a_page()
        {
            GivenPage(1, 1, 100, seriesId: 7);
            GivenPage(2, 101, 1);

            var result = Subject.Fetch();

            result.Series.Select(s => s.ExternalLinks.Single().ExternalId).Should().Equal("7", "101");
        }

        [Test]
        public void should_remove_series_repeated_across_pages()
        {
            GivenPage(1, 1, 100, seriesId: 7);
            GivenPage(2, 101, 1, seriesId: 7);

            var result = Subject.Fetch();

            result.Series.Should().ContainSingle().Which.ExternalLinks.Single().ExternalId.Should().Be("7");
        }

        [Test]
        public void should_fetch_series_after_a_thousand_issues_of_the_same_series()
        {
            for (var page = 1; page <= 10; page++)
            {
                GivenPage(page, 1, 100);
            }

            GivenPage(11, 1001, 1);

            var result = Subject.Fetch();

            result.Series.Should().HaveCount(101);
            result.Series.Last().ExternalLinks.Single().ExternalId.Should().Be("1001");
        }

        [Test]
        public void should_not_request_past_a_full_last_page()
        {
            GivenPage(1, 1, 100, hasNext: false);

            var result = Subject.Fetch();

            result.AnyFailure.Should().BeFalse();
            result.Series.Should().HaveCount(100);

            Mocker.GetMock<IHttpClient>()
                  .Verify(v => v.Execute(It.Is<HttpRequest>(r => r.Url.FullUri.EndsWith("?page=2"))), Times.Never());
        }

        private void GivenWeeklyReleases(string publisher, params int[] seriesIds)
        {
            var results = seriesIds.Select(id => $"{{ \"id\": {id * 10}, \"series\": {{ \"id\": {id}, \"name\": \"Series {id}\", \"volume\": 1, \"year_began\": 2020 }}, \"number\": \"1\", \"issue\": \"Series {id} #1\", \"cover_date\": \"2026-01-01\", \"store_date\": \"2025-11-19\" }}");

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.Is<HttpRequest>(r => r.Url.FullUri.Contains($"publisher_name={publisher}&page=1"))))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), $"{{ \"count\": {seriesIds.Length}, \"next\": null, \"previous\": null, \"results\": [{string.Join(",", results)}] }}"));
        }

        [Test]
        public void should_fetch_weekly_releases_of_every_publisher_once()
        {
            var settings = (MetronSettings)Subject.Definition.Settings;
            settings.ListType = (int)MetronListType.WeeklyReleases;
            settings.Publishers = new[] { "Marvel", "Image" };

            GivenWeeklyReleases("Marvel", 1, 2);
            GivenWeeklyReleases("Image", 3, 2);

            var result = Subject.Fetch();

            result.AnyFailure.Should().BeFalse();
            result.Series.Select(s => s.ExternalLinks.Single().ExternalId).Should().BeEquivalentTo("1", "2", "3");
        }

        [Test]
        public void should_fail_fetch_for_rejected_token()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => throw new HttpException(new HttpResponse(r, new HttpHeader(), "{ \"detail\": \"Invalid token.\" }", HttpStatusCode.Unauthorized)));

            var result = Subject.Fetch();

            result.AnyFailure.Should().BeTrue();
            result.Series.Should().BeEmpty();
            ExceptionVerification.IgnoreWarns();
        }
    }
}
