using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Http;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Plugins.Sources.GitHub;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class GitHubPluginSourceFixture : CoreTest<GitHubPluginSource>
    {
        private string _framework;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IPlatformInfo>().SetupGet(p => p.Version).Returns(Environment.Version);
            Mocker.SetConstant<ICacheManager>(new CacheManager());
            Mocker.SetConstant<IPluginSourceCache>(Mocker.Resolve<PluginSourceCache>());
            _framework = $"net{Environment.Version.Major}.0";

            GivenRepository("https://github.com/owner/repo");
        }

        private void GivenRepository(string url, string branch = null, string token = null)
        {
            Subject.Definition = new PluginSourceDefinition
            {
                Name = "Test",
                Implementation = nameof(GitHubPluginSource),
                Settings = new GitHubPluginSourceSettings { RepositoryUrl = url, Branch = branch, Token = token }
            };
        }

        private void GivenReleases(string json)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), json));
        }

        private void GivenResponse(HttpHeader headers, HttpStatusCode statusCode)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, headers, "{}", statusCode));
        }

        private string Release(string tag, string tree, string published, string asset, string body = "", bool draft = false, bool prerelease = false, long id = 1)
        {
            return $"{{\"id\":{id},\"html_url\":\"https://github.com/owner/repo/releases/tag/{tag}\",\"tag_name\":\"{tag}\",\"target_commitish\":\"{tree}\",\"draft\":{draft.ToString().ToLowerInvariant()},\"prerelease\":{prerelease.ToString().ToLowerInvariant()},\"published_at\":\"{published}\",\"body\":\"{body}\",\"assets\":[{{\"id\":{id},\"name\":\"{asset}\",\"state\":\"uploaded\",\"updated_at\":\"{published}\",\"url\":\"https://api.github.com/repos/owner/repo/releases/assets/{id}\",\"browser_download_url\":\"https://example.com/{asset}\"}}]}}";
        }

        private void GivenReleaseList(params string[] releases)
        {
            GivenReleases("[" + string.Join(",", releases) + "]");
        }

        [TestCase("https://github.com/owner/repo", "owner", "repo", null)]
        [TestCase("https://github.com/owner/repo.git", "owner", "repo", null)]
        [TestCase("https://github.com/owner/repo/tree/develop", "owner", "repo", "develop")]
        [TestCase("repo@owner", "owner", "repo", null)]
        [TestCase("repo@owner#develop", "owner", "repo", "develop")]
        [TestCase("https://github.com/owner/repo/tree/feature/foo", "owner", "repo", "feature/foo")]
        [TestCase("repo@owner#feature/foo", "owner", "repo", "feature/foo")]
        public void should_parse_repository_input(string input, string owner, string name, string tree)
        {
            GitHubPluginSource.ParseRepository(input).Should().Be(new PluginRepositoryInfo(owner, name, tree));
        }

        [TestCase("https://github.com/../repo")]
        [TestCase("https://github.com/owner/..")]
        [TestCase("../..@owner")]
        [TestCase("repo@..")]
        public void should_reject_unsafe_repository_names(string input)
        {
            GitHubPluginSource.ParseRepository(input).Should().Be(default(PluginRepositoryInfo));
        }

        [Test]
        public void should_use_repository_as_plugin_key()
        {
            Subject.GetPluginKey().Should().Be(new PluginKey("owner", "repo"));
        }

        [Test]
        public void should_pick_newest_compatible_release_on_default_tree()
        {
            GivenReleases("[" + string.Join(",",
                Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip"),
                Release("v1.1.0", "main", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip"),
                Release("v2.0.0", "main", "2026-03-01T00:00:00Z", "Plugin.net6.0.zip"),
                Release("v1.2.0", "develop", "2026-04-01T00:00:00Z", $"Plugin.{_framework}.zip"),
                Release("v1.3.0", "main", "2026-05-01T00:00:00Z", $"Plugin.{_framework}.zip", draft: true)) + "]");

            var plugin = Subject.GetLatestRelease();

            plugin.Version.ToString().Should().Be("1.1.0");
            plugin.PackageUrl.Should().Be($"https://example.com/Plugin.{_framework}.zip");
            plugin.Tree.Should().BeNull();
        }

        [Test]
        public void should_pick_release_from_selected_branch()
        {
            GivenRepository("repo@owner", "develop");
            GivenReleases("[" + string.Join(",",
                Release("v1.1.0", "main", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip"),
                Release("v1.2.0", "develop", "2026-04-01T00:00:00Z", $"Plugin.{_framework}.zip")) + "]");

            var plugin = Subject.GetLatestRelease();

            plugin.Version.ToString().Should().Be("1.2.0");
            plugin.Tree.Should().Be("develop");
            plugin.Url.Should().Be("https://github.com/owner/repo/tree/develop");
        }

        [Test]
        public void should_ignore_branch_in_repository_url()
        {
            GivenRepository("https://github.com/owner/repo/tree/develop");
            GivenReleases("[" + string.Join(",",
                Release("v1.1.0", "main", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip"),
                Release("v1.2.0", "develop", "2026-04-01T00:00:00Z", $"Plugin.{_framework}.zip")) + "]");

            Subject.GetLatestRelease().Tree.Should().BeNull();
        }

        [TestCase("https://github.com/owner/repo", true)]
        [TestCase("repo@owner", true)]
        [TestCase("https://github.com/owner/repo/tree/develop", false)]
        [TestCase("repo@owner#develop", false)]
        public void should_only_accept_repository_without_branch(string url, bool valid)
        {
            new GitHubPluginSourceSettings { RepositoryUrl = url }.Validate().IsValid.Should().Be(valid);
        }

        [Test]
        public void should_list_default_channel_and_branches_with_compatible_releases()
        {
            GivenReleaseList(Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1),
                             Release("v1.1.0-beta.1", "Master", "2026-01-02T00:00:00Z", $"Plugin.{_framework}.zip", id: 2),
                             Release("v2.0.0", "feature-x", "2026-01-03T00:00:00Z", $"Plugin.{_framework}.zip", prerelease: true, id: 3),
                             Release("v2.1.0", "feature-x", "2026-01-04T00:00:00Z", $"Plugin.{_framework}.zip", prerelease: true, id: 4),
                             Release("v3.0.0", "develop", "2026-01-05T00:00:00Z", $"Plugin.{_framework}.zip", id: 5),
                             Release("v4.0.0", "old", "2026-01-06T00:00:00Z", "Plugin.net6.0.zip", id: 6),
                             Release("v5.0.0", "0123456789abcdef0123456789abcdef01234567", "2026-01-07T00:00:00Z", $"Plugin.{_framework}.zip", id: 7),
                             Release("v6.0.0", "draft-branch", "2026-01-08T00:00:00Z", $"Plugin.{_framework}.zip", draft: true, id: 8));

            var options = Newtonsoft.Json.Linq.JObject.Parse(Subject.RequestAction("getBranches", new Dictionary<string, string>()).ToJson())["options"]
                .Select(o => ((string)o["value"], (string)o["hint"]))
                .ToList();

            options.Should().Equal(("", "(1.0.0)"), ("develop", "(3.0.0)"), ("feature-x", "(2.1.0)"));
        }

        [Test]
        public void should_show_default_prerelease_in_branch_list_when_enabled()
        {
            ((GitHubPluginSourceSettings)Subject.Definition.Settings).IncludePrerelease = true;
            GivenReleaseList(Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1),
                             Release("v1.1.0-beta.1", "main", "2026-01-02T00:00:00Z", $"Plugin.{_framework}.zip", id: 2));

            var options = Newtonsoft.Json.Linq.JObject.Parse(Subject.RequestAction("getBranches", new Dictionary<string, string>()).ToJson())["options"];

            ((string)options[0]["hint"]).Should().Be("(1.1.0-beta.1)");
        }

        [Test]
        public void should_list_only_default_channel_when_source_is_unreachable()
        {
            GivenResponse(new HttpHeader(), HttpStatusCode.Unauthorized);

            var options = Newtonsoft.Json.Linq.JObject.Parse(Subject.RequestAction("getBranches", new Dictionary<string, string>()).ToJson())["options"];

            options.Should().ContainSingle();
            ((string)options[0]["value"]).Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_skip_releases_needing_newer_ocularr()
        {
            GivenReleases("[" + string.Join(",",
                Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip"),
                Release("v1.1.0", "main", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip", "Minimum Ocularr Version: 999.0.0")) + "]");

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.0.0");
        }

        [Test]
        public void should_cache_releases_between_update_checks()
        {
            GivenReleases("[" + Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip") + "]");

            Subject.GetLatestRelease();
            Subject.GetLatestRelease();

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.IsAny<HttpRequest>()), Times.Once());
        }

        [Test]
        public void should_refresh_releases_when_installing()
        {
            GivenReleases("[" + Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip") + "]");

            Subject.GetLatestRelease();
            Subject.GetLatestRelease(true);

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.IsAny<HttpRequest>()), Times.Exactly(2));
        }

        [Test]
        public void should_send_token_only_to_api_host_and_download_private_assets()
        {
            GivenRepository("https://github.com/owner/repo", token: "secret");
            GivenReleases("[" + Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip") + "]");

            var plugin = Subject.GetLatestRelease();

            plugin.PackageUrl.Should().Be("https://api.github.com/repos/owner/repo/releases/assets/1");
            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.Is<HttpRequest>(r => r.Headers.GetSingleValue("Authorization") == "Bearer secret")), Times.Once());
        }

        [Test]
        public void should_read_sha256_digest_of_asset()
        {
            GivenReleases("[" + Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip").Replace("\"browser_download_url\"", $"\"digest\":\"sha256:{new string('A', 64)}\",\"browser_download_url\"") + "]");

            Subject.GetLatestRelease().Sha256.Should().Be(new string('a', 64));
        }

        [Test]
        public void should_not_request_plain_http_api_url()
        {
            ((GitHubPluginSourceSettings)Subject.Definition.Settings).ApiUrl = "http://example.com/api/";
            GivenReleases("[]");

            try
            {
                Subject.GetLatestRelease();
            }
            catch (InvalidOperationException)
            {
            }

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.IsAny<HttpRequest>()), Times.Never());
            ExceptionVerification.IgnoreWarns();
        }

        [Test]
        public void should_reject_download_redirected_to_plain_http()
        {
            var headers = new HttpHeader();
            headers["Location"] = "http://example.com/plugin.zip";
            GivenResponse(headers, HttpStatusCode.Found);

            var file = Path.Combine(TempFolder, "plugin.package");

            Assert.Throws<InvalidOperationException>(() => Subject.DownloadPackage(new RemotePlugin { PackageUrl = "https://example.com/plugin.zip" }, file));

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.IsAny<HttpRequest>()), Times.Once());
        }

        [Test]
        public void should_reject_package_not_matching_digest()
        {
            GivenResponse(new HttpHeader(), HttpStatusCode.OK);

            var file = Path.Combine(TempFolder, "plugin.package");

            Assert.Throws<InvalidDataException>(() => Subject.DownloadPackage(new RemotePlugin { PackageUrl = "https://example.com/plugin.zip", Sha256 = "00" }, file));
        }

        [Test]
        public void should_accept_package_matching_digest()
        {
            GivenResponse(new HttpHeader(), HttpStatusCode.OK);

            var file = Path.Combine(TempFolder, "plugin.package");
            var emptySha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Array.Empty<byte>()));

            Subject.DownloadPackage(new RemotePlugin { PackageUrl = "https://example.com/plugin.zip", Sha256 = emptySha256.ToLowerInvariant() }, file);
        }

        [TestCase("https://api.nuget.org/v3/index.json", true)]
        [TestCase("http://localhost:5000/v3/index.json", true)]
        [TestCase("http://127.0.0.1:5000/v3/index.json", true)]
        [TestCase("http://example.com/v3/index.json", false)]
        public void should_only_accept_secure_or_local_source_urls(string url, bool valid)
        {
            PluginReleaseRules.IsSecureUrl(url).Should().Be(valid);
        }

        [Test]
        public void should_use_custom_api_url()
        {
            GivenRepository("https://github.com/owner/repo");
            ((GitHubPluginSourceSettings)Subject.Definition.Settings).ApiUrl = "http://localhost:1234/api/";
            GivenReleases("[]");

            Subject.GetLatestRelease().Should().BeNull();

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.Is<HttpRequest>(r => r.Url.FullUri == "http://localhost:1234/api/repos/owner/repo/releases?per_page=100&page=1")), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_pause_github_requests_when_rate_limited()
        {
            var headers = new HttpHeader();
            headers["X-RateLimit-Remaining"] = "0";
            headers["X-RateLimit-Reset"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds().ToString();
            GivenResponse(headers, HttpStatusCode.Forbidden);

            Assert.Throws<PluginSourceException>(() => Subject.GetLatestRelease());
            GivenRepository("https://github.com/owner/other");
            Assert.Throws<PluginSourceException>(() => Subject.GetLatestRelease(true));

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.IsAny<HttpRequest>()), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_last_known_releases_while_rate_limited()
        {
            GivenReleases("[" + Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip") + "]");
            Subject.GetLatestRelease();

            var headers = new HttpHeader();
            headers["Retry-After"] = "600";
            GivenResponse(headers, HttpStatusCode.TooManyRequests);

            var release = Subject.GetLatestRelease(true);

            release.Version.ToString().Should().Be("1.0.0");
            release.IsStale.Should().BeTrue();
            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_report_unreachable_source_instead_of_missing_release()
        {
            GivenResponse(new HttpHeader(), HttpStatusCode.Unauthorized);

            Assert.Throws<PluginSourceException>(() => Subject.GetLatestRelease()).Message.Should().Contain("401");
        }

        [Test]
        public void should_follow_link_header_and_not_mark_exactly_full_listing_incomplete()
        {
            var full = "[" + string.Join(",", Enumerable.Range(1, 100).Select(i => Release($"v1.0.{i}", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: i))) + "]";

            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r =>
                  {
                      var page = int.Parse(r.Url.FullUri.Split("page=")[^1]);
                      var headers = new HttpHeader();

                      if (page < 10)
                      {
                          headers["Link"] = $"<https://api.github.com/repositories/1/releases?per_page=100&page={page + 1}>; rel=\"next\"";
                      }

                      return new HttpResponse(r, headers, full);
                  });

            Subject.GetLatestRelease().IsIncomplete.Should().BeFalse();
            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.IsAny<HttpRequest>()), Times.Exactly(10));
        }

        [Test]
        public void should_keep_compound_main_label_as_prerelease()
        {
            GivenReleaseList(Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1),
                             Release("v2.0.0-main.beta.1", "main", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 2));

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.0.0");
        }

        [Test]
        public void should_fail_test_without_compatible_release()
        {
            GivenReleases("[" + Release("v1.0.0", "main", "2026-01-01T00:00:00Z", "Plugin.net6.0.zip") + "]");

            Subject.Test().IsValid.Should().BeFalse();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_fail_test_when_source_breaks_after_a_successful_lookup()
        {
            GivenReleases("[" + Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip") + "]");
            Subject.GetLatestRelease().Should().NotBeNull();

            GivenResponse(new HttpHeader(), HttpStatusCode.Unauthorized);

            Subject.Test().IsValid.Should().BeFalse();
            Subject.GetLatestRelease(true).Should().NotBeNull();
            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_not_share_cached_releases_between_tokens()
        {
            GivenRepository("https://github.com/owner/repo", token: "first");
            GivenReleases("[" + Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip") + "]");
            Subject.GetLatestRelease();

            GivenRepository("https://github.com/owner/repo", token: "second");
            Subject.GetLatestRelease();

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.IsAny<HttpRequest>()), Times.Exactly(2));
        }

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
            GivenReleaseList(Release("main", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 1),
                          Release("v2.0.0", "0123456789abcdef0123456789abcdef01234567", "2026-02-01T00:00:00Z", $"Plugin.{_framework}.zip", id: 2));

            Subject.GetLatestRelease().Should().BeNull();
            ExceptionVerification.ExpectedWarns(1);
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

        [Test]
        public void should_reject_https_download_redirected_to_local_http()
        {
            var headers = new HttpHeader();
            headers["Location"] = "http://localhost/plugin.zip";
            GivenResponse(headers, HttpStatusCode.Found);

            var file = Path.Combine(TempFolder, "plugin.package");

            Assert.Throws<InvalidOperationException>(() => Subject.DownloadPackage(new RemotePlugin { PackageUrl = "https://example.com/plugin.zip" }, file));
        }

        [Test]
        public void should_not_let_anonymous_rate_limit_block_token()
        {
            var headers = new HttpHeader();
            headers["X-RateLimit-Remaining"] = "0";
            headers["X-RateLimit-Reset"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds().ToString();
            GivenResponse(headers, HttpStatusCode.Forbidden);
            Assert.Throws<PluginSourceException>(() => Subject.GetLatestRelease());

            GivenRepository("https://github.com/owner/repo", token: "secret");
            GivenReleaseList(Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip"));

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.0.0");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_use_last_known_releases_when_request_times_out()
        {
            GivenReleaseList(Release("v1.0.0", "main", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip"));
            Subject.GetLatestRelease();

            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Throws(new WebException("The operation has timed out", WebExceptionStatus.Timeout));

            Subject.GetLatestRelease(true).IsStale.Should().BeTrue();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_list_default_branch_when_request_times_out()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Throws(new WebException("The operation has timed out", WebExceptionStatus.Timeout));

            var options = Newtonsoft.Json.Linq.JObject.Parse(Subject.RequestAction("getBranches", new Dictionary<string, string>()).ToJson())["options"];

            options.Should().ContainSingle();
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
