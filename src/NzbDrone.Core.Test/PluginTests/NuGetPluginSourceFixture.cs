using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Http;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Plugins.Sources.NuGet;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class NuGetPluginSourceFixture : CoreTest<NuGetPluginSource>
    {
        private const string Feed = "https://feed.example.com/v3/index.json";
        private const string Registration = "https://feed.example.com/v3/registration/";
        private const string Flat = "https://feed.example.com/v3/flat/";

        private Dictionary<string, string> _responses;
        private string _framework;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenRealDisk();
            Mocker.GetMock<IPlatformInfo>().SetupGet(p => p.Version).Returns(Environment.Version);
            Mocker.SetConstant<ICacheManager>(new CacheManager());
            Mocker.SetConstant<IPluginSourceCache>(Mocker.Resolve<PluginSourceCache>());
            _framework = $"net{Environment.Version.Major}.0";

            _responses = new Dictionary<string, string>
            {
                [Feed] = $"{{\"version\":\"3.0.0\",\"resources\":[{{\"@id\":\"{Registration}\",\"@type\":\"RegistrationsBaseUrl/3.6.0\"}},{{\"@id\":\"{Flat}\",\"@type\":\"PackageBaseAddress/3.0.0\"}}]}}"
            };

            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => _responses.TryGetValue(r.Url.FullUri, out var body)
                      ? new HttpResponse(r, new HttpHeader(), body)
                      : new HttpResponse(r, new HttpHeader(), string.Empty, HttpStatusCode.NotFound));

            GivenSettings();
        }

        private void GivenSettings(bool prerelease = false, string username = null, string password = null)
        {
            Subject.Definition = new PluginSourceDefinition
            {
                Name = "Test",
                Implementation = nameof(NuGetPluginSource),
                Settings = new NuGetPluginSourceSettings
                {
                    FeedUrl = Feed,
                    PackageId = "Ocularr.Plugin.Sample",
                    IncludePrerelease = prerelease,
                    Username = username,
                    Password = password
                }
            };
        }

        private static string Leaf(string version, string framework = null, string notes = "", bool listed = true, string packageContent = null)
        {
            var groups = framework == null ? "[]" : $"[{{\"targetFramework\":\"{framework}\"}}]";
            var content = packageContent == null ? string.Empty : $",\"packageContent\":\"{packageContent}\"";

            return $"{{\"catalogEntry\":{{\"version\":\"{version}\",\"listed\":{listed.ToString().ToLowerInvariant()},\"releaseNotes\":\"{notes}\",\"dependencyGroups\":{groups}}}{content}}}";
        }

        private void GivenVersions(params string[] leaves)
        {
            _responses[$"{Registration}ocularr.plugin.sample/index.json"] = $"{{\"items\":[{{\"@id\":\"page1\",\"items\":[{string.Join(",", leaves)}]}}]}}";
        }

        [Test]
        public void should_use_package_id_as_plugin_key()
        {
            Subject.GetPluginKey().Should().Be(new PluginKey("nuget", "Ocularr.Plugin.Sample"));
        }

        [Test]
        public void should_pick_newest_stable_compatible_version()
        {
            GivenVersions(
                Leaf("1.0.0", _framework),
                Leaf("1.2.0", _framework),
                Leaf("1.3.0", "net48"),
                Leaf("1.4.0-beta.1", _framework),
                Leaf("1.5.0", _framework, listed: false),
                Leaf("1.6.0", _framework, "Minimum Ocularr Version: 999.0.0"));

            var release = Subject.GetLatestRelease();

            release.Version.ToString().Should().Be("1.2.0");
            release.PackageUrl.Should().Be($"{Flat}ocularr.plugin.sample/1.2.0/ocularr.plugin.sample.1.2.0.nupkg");
        }

        [Test]
        public void should_include_prereleases_when_enabled()
        {
            GivenSettings(prerelease: true);
            GivenVersions(Leaf("1.2.0", _framework), Leaf("1.4.0-beta.10", _framework), Leaf("1.4.0-beta.9", _framework));

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.4.0-beta.10");
        }

        [TestCase(".NETCoreApp")]
        [TestCase(".NETCoreApp,Version=v")]
        [TestCase("net")]
        public void should_match_framework_aliases(string framework)
        {
            GivenVersions(Leaf("1.0.0", $"{framework}{Environment.Version.Major}.0"));

            Subject.GetLatestRelease().Should().NotBeNull();
        }

        [Test]
        public void should_accept_packages_without_dependency_groups()
        {
            GivenVersions(Leaf("1.0.0"));

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.0.0");
        }

        [Test]
        public void should_use_package_content_when_given()
        {
            GivenVersions(Leaf("1.0.0", packageContent: "https://feed.example.com/download/sample.nupkg"));

            Subject.GetLatestRelease().PackageUrl.Should().Be("https://feed.example.com/download/sample.nupkg");
        }

        [Test]
        public void should_load_registration_pages_that_are_not_inlined()
        {
            _responses[$"{Registration}ocularr.plugin.sample/index.json"] = "{\"items\":[{\"@id\":\"https://feed.example.com/v3/registration/page/1.json\"},{\"@id\":\"https://feed.example.com/v3/registration/page/2.json\"}]}";
            _responses["https://feed.example.com/v3/registration/page/1.json"] = $"{{\"items\":[{Leaf("1.0.0")}]}}";
            _responses["https://feed.example.com/v3/registration/page/2.json"] = $"{{\"items\":[{Leaf("2.0.0")}]}}";

            Subject.GetLatestRelease().Version.ToString().Should().Be("2.0.0");
        }

        [Test]
        public void should_report_unknown_package()
        {
            Assert.Throws<PluginSourceException>(() => Subject.GetLatestRelease()).Message.Should().Contain("was not found");
        }

        [Test]
        public void should_treat_dependency_group_without_framework_as_any_framework()
        {
            _responses[$"{Registration}ocularr.plugin.sample/index.json"] = "{\"items\":[{\"@id\":\"page1\",\"items\":[{\"catalogEntry\":{\"version\":\"1.0.0\",\"dependencyGroups\":[{},{\"targetFramework\":\"net48\"}]}}]}]}";

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.0.0");
        }

        [Test]
        public void should_send_credentials_to_feed_host_only()
        {
            GivenSettings(username: "user", password: "token");
            GivenVersions(Leaf("1.0.0", packageContent: "https://cdn.example.com/sample.nupkg"));

            var release = Subject.GetLatestRelease();

            _responses[release.PackageUrl] = "package";
            Subject.DownloadPackage(release, Path.Combine(TempFolder, "sample.nupkg"));

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.Is<HttpRequest>(r => r.Url.Host == "feed.example.com" && r.Credentials != null)), Times.Exactly(2));
            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(It.Is<HttpRequest>(r => r.Url.Host == "cdn.example.com" && r.Credentials == null)), Times.Once());
        }

        [Test]
        public void should_extract_only_matching_framework_folder()
        {
            var package = Path.Combine(TempFolder, "sample.nupkg");
            var destination = Path.Combine(TempFolder, "out");

            using (var zip = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                zip.CreateEntry($"lib/{_framework}/Ocularr.Plugin.Sample.dll");
                zip.CreateEntry("lib/net6.0/Ocularr.Plugin.Sample.dll");
                zip.CreateEntry("Ocularr.Plugin.Sample.nuspec");
            }

            Subject.ExtractPackage(package, destination);

            Directory.GetFiles(destination, "*", SearchOption.AllDirectories).Should().BeEquivalentTo(new[] { Path.Combine(destination, "Ocularr.Plugin.Sample.dll") });
        }

        [Test]
        public void should_accept_older_compatible_frameworks()
        {
            GivenVersions(Leaf("1.0.0", "net6.0"), Leaf("1.1.0", "netstandard2.0"), Leaf("1.2.0", $"net{Environment.Version.Major + 1}.0"));

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.1.0");
        }

        [TestCase("1.0", "1.0.0")]
        [TestCase("1.0.0.0", "1.0.0")]
        [TestCase("01.2.3", "1.2.3")]
        [TestCase("1.0.0+build.5", "1.0.0")]
        [TestCase("1.0.0-Beta", "1.0.0-beta")]
        public void should_use_normalized_lower_case_version_in_package_url(string version, string normalized)
        {
            GivenSettings(prerelease: true);
            GivenVersions(Leaf(version));

            Subject.GetLatestRelease().PackageUrl.Should().Be($"{Flat}ocularr.plugin.sample/{normalized}/ocularr.plugin.sample.{normalized}.nupkg");
        }

        [Test]
        public void should_order_semver2_prereleases_by_nuget_rules()
        {
            GivenSettings(prerelease: true);
            GivenVersions(Leaf("2.0.0-alpha.2"), Leaf("2.0.0-alpha.10"), Leaf("2.0.0-alpha"));

            Subject.GetLatestRelease().Version.ToString().Should().Be("2.0.0-alpha.10");
        }

        [Test]
        public void should_not_offer_prerelease_when_disabled_even_if_newer()
        {
            GivenVersions(Leaf("1.0.0"), Leaf("2.0.0-beta.2"));

            Subject.GetLatestRelease().Version.ToString().Should().Be("1.0.0");
        }

        [Test]
        public void should_identify_artifact_by_feed_package_and_version()
        {
            GivenVersions(Leaf("1.0"));

            var release = Subject.GetLatestRelease();

            release.SourceKey.Should().Be($"{Feed}|ocularr.plugin.sample");
            release.ArtifactKey.Should().Be($"{Feed}|ocularr.plugin.sample@1.0.0");
        }

        [Test]
        public void should_mark_release_incomplete_when_registration_pages_are_cut()
        {
            var pages = new List<string> { $"{{\"@id\":\"p0\",\"items\":[{Leaf("0.1.0")}]}}" };

            for (var i = 1; i <= 200; i++)
            {
                pages.Add($"{{\"@id\":\"p{i}\",\"items\":[]}}");
            }

            pages[^1] = $"{{\"@id\":\"p200\",\"items\":[{Leaf("9.0.0")}]}}";

            _responses[$"{Registration}ocularr.plugin.sample/index.json"] = $"{{\"items\":[{string.Join(",", pages)}]}}";

            var release = Subject.GetLatestRelease();

            release.IsIncomplete.Should().BeTrue();
            release.Version.ToString().Should().Be("9.0.0");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_extract_nearest_compatible_framework_folder()
        {
            var package = Path.Combine(TempFolder, "sample.nupkg");
            var destination = Path.Combine(TempFolder, "out");

            using (var zip = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                zip.CreateEntry("lib/net8.0/Ocularr.Plugin.Sample.dll");
                zip.CreateEntry("lib/netstandard2.0/Ocularr.Plugin.Old.dll");
                zip.CreateEntry($"lib/net{Environment.Version.Major + 1}.0/Ocularr.Plugin.Future.dll");
                zip.CreateEntry("ref/net8.0/Ocularr.Plugin.Ref.dll");
            }

            Subject.ExtractPackage(package, destination);

            Directory.GetFiles(destination, "*", SearchOption.AllDirectories).Should().BeEquivalentTo(new[] { Path.Combine(destination, "Ocularr.Plugin.Sample.dll") });
        }

        [Test]
        public void should_fail_extract_without_compatible_library()
        {
            var package = Path.Combine(TempFolder, "sample.nupkg");

            using (var zip = ZipFile.Open(package, ZipArchiveMode.Create))
            {
                zip.CreateEntry($"lib/{_framework}/_._");
                zip.CreateEntry("lib/net48/Ocularr.Plugin.Sample.dll");
            }

            Assert.Throws<InvalidDataException>(() => Subject.ExtractPackage(package, Path.Combine(TempFolder, "out")));
        }

        [Test]
        public void should_not_fall_back_past_empty_nearest_framework()
        {
            var entries = new[] { $"lib/{_framework}/_._", "lib/netstandard2.0/Ocularr.Plugin.Sample.dll" };

            NuGetPluginSource.GetNearestLibFolder(entries, NuGet.Frameworks.NuGetFramework.Parse(_framework)).Should().BeNull();
        }

        [Test]
        public void should_ignore_unknown_framework_folders()
        {
            var entries = new[] { "lib/unknownA/a.dll", "lib/unknownB/b.dll", $"lib/{_framework}/Ocularr.Plugin.Sample.dll" };

            NuGetPluginSource.GetNearestLibFolder(entries, NuGet.Frameworks.NuGetFramework.Parse(_framework)).Should().Be($"lib/{_framework}");
        }

        [TestCase("https://FEED.example.com/V3/index.json", "https://feed.example.com/V3/index.json")]
        [TestCase("https://feed.example.com:8443/v3/index.json/", "https://feed.example.com:8443/v3/index.json")]
        [TestCase(" https://feed.example.com/Feed/index.json ", "https://feed.example.com/Feed/index.json")]
        public void should_keep_feed_path_case_in_source_key(string feed, string key)
        {
            PluginReleaseRules.GetEndpointKey(feed).Should().Be(key);
        }
    }
}
