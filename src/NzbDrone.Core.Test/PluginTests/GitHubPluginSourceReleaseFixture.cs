using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Plugins.Sources.GitHub;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class GitHubPluginSourceReleaseFixture : GitHubPluginSourceFixtureBase
    {
        [TestCase("main")]
        [TestCase("master")]
        [TestCase("Main")]
        [TestCase("MASTER")]
        public void should_treat_master_and_main_as_default_channel(string tree)
        {
            GivenReleaseList(Release("v1.0.0", tree, "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip"));

            Subject.GetLatestRelease().Tree.Should().BeNull();
        }

        [Test]
        public void should_not_treat_other_default_branch_as_default_channel()
        {
            GivenReleaseList(Release("v1.0.0", "develop", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip"));

            Subject.GetLatestRelease().Should().BeNull();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_treat_explicit_main_branch_as_default_channel()
        {
            GivenRepository("https://github.com/owner/repo", "main");
            GivenReleaseList(Release("v1.0.0", "master", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip"));

            Subject.GetLatestRelease().Tree.Should().BeNull();
        }

        [Test]
        public void should_not_match_branch_by_tag_name_or_commit_sha()
        {
            GivenRepository("https://github.com/owner/repo", "develop");
            GivenReleaseList(Release("develop", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1),
                          Release("v2.0.0", "0123456789abcdef0123456789abcdef01234567", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 2));

            Subject.GetLatestRelease().Should().BeNull();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_count_commit_releases_as_default_branch()
        {
            GivenReleaseList(Release("v1.0.0", "master", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1),
                          Release("v1.1.0", "0123456789abcdef0123456789abcdef01234567", "2026-01-02T00:00:00Z", $"Plugin.{_framework}.zip", id: 2));

            Subject.GetLatestRelease().Version.ToNormalizedString().Should().Be("1.1.0");
        }

        [Test]
        public void should_pick_highest_version_not_newest_release()
        {
            GivenReleaseList(Release("v2.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1),
                          Release("v1.9.1", "main", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 2));

            Subject.GetLatestRelease().Version.ToString().Should().Be("2.0.0");
        }

        [Test]
        public void should_pick_newest_release_of_same_version()
        {
            GivenReleaseList(Release("v2.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1),
                          Release("2.0.0", "main", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 2));

            Subject.GetLatestRelease().ReleaseId.Should().Be(2);
        }

        [Test]
        public void should_skip_prereleases_by_default()
        {
            GivenReleaseList(Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1),
                          Release("v1.1.0", "main", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip", prerelease: true, id: 2),
                          Release("v1.2.0-beta.1", "main", "2026-03-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 3));

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.0.0");
        }

        [Test]
        public void should_include_prereleases_when_enabled()
        {
            ((GitHubPluginSourceSettings)Subject.Definition.Settings).IncludePrerelease = true;
            GivenReleaseList(Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1),
                          Release("v1.2.0-beta.1", "main", "2026-03-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 3));

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.2.0-beta.1");
        }

        [Test]
        public void should_include_prereleases_of_selected_branch()
        {
            GivenRepository("https://github.com/owner/repo", "develop");
            GivenReleaseList(Release("v1.2.0", "develop", "2026-03-01T00:00:00Z", $"Plugin.{_framework}.zip", prerelease: true));

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.2.0");
        }

        [TestCase("v2.1.1-master")]
        [TestCase("2.1.1-main")]
        public void should_treat_default_branch_label_as_release(string tag)
        {
            GivenReleaseList(Release(tag, "main", "2026-03-01T00:00:00Z", $"Plugin.{_framework}.zip"));

            Subject.GetLatestRelease().Version.ToString().Should().Be("2.1.1");
        }

        [Test]
        public void should_skip_release_with_unparsable_tag()
        {
            GivenReleaseList(Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1),
                          Release("nightly", "main", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 2));

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.0.0");
        }

        [Test]
        public void should_skip_release_with_ambiguous_packages()
        {
            var ambiguous = Release("v2.0.0", "main", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 2)
                .Replace("\"assets\":[", $"\"assets\":[{{\"id\":9,\"name\":\"Other.{_framework}.zip\",\"state\":\"uploaded\",\"browser_download_url\":\"https://example.com/other.zip\"}},");

            GivenReleaseList(Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1), ambiguous);

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.0.0");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_read_all_release_pages()
        {
            var page = "[" + string.Join(",", Enumerable.Range(1, 100).Select(i => Release($"v1.0.{i}", "develop", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: i))) + "]";
            var last = "[" + Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 500) + "]";

            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), r.Url.FullUri.EndsWith("page=1") ? page : last));

            var plugin = Subject.GetLatestRelease();

            plugin.Version.ToString().Should().Be("1.0.0");
            plugin.IsIncomplete.Should().BeFalse();
        }

        [Test]
        public void should_mark_release_from_cut_off_listing_as_incomplete()
        {
            var page = "[" + string.Join(",", Enumerable.Range(1, 100).Select(i => Release($"v1.0.{i}", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: i))) + "]";
            GivenReleases(page);

            var plugin = Subject.GetLatestRelease();

            plugin.IsIncomplete.Should().BeTrue();
            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.IsAny<HttpRequest>()), Times.Exactly(10));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_mark_release_from_last_known_listing_as_stale()
        {
            GivenReleaseList(Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip"));
            Subject.GetLatestRelease().IsStale.Should().BeFalse();

            GivenResponse(new HttpHeader(), HttpStatusCode.InternalServerError);

            Subject.GetLatestRelease(true).IsStale.Should().BeTrue();
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
