using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Commands;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Plugins.Sources.GitHub;
using NzbDrone.Core.Plugins.Sources.NuGet;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.ThingiProvider.Events;
using NzbDrone.Test.Common;
using NzbDrone.Test.Common.Categories;

namespace NzbDrone.Core.Test.PluginTests.IntegrationTests
{
    [IntegrationTest]
    public class PluginSourceIntegrationFixture : DbTest
    {
        private FakePluginServer _server;
        private string _framework;
        private string _appData;
        private IPluginSourceFactory _sourceFactory;
        private IPluginRepository _pluginRepository;
        private InstallPluginService _installService;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IPluginFolderReader>(Mocker.Resolve<PluginFolderReader>());
            UseRealHttp();
            Mocker.GetMock<IPlatformInfo>().SetupGet(p => p.Version).Returns(Environment.Version);
            _framework = $"net{Environment.Version.Major}.0";

            _server = new FakePluginServer();
            _appData = Path.Combine(TempFolder, "appdata");

            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.AppDataFolder).Returns(_appData);
            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.TempFolder).Returns(Path.Combine(TempFolder, "temp"));

            var disk = Mocker.GetMock<IDiskProvider>();
            disk.Setup(d => d.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            disk.Setup(d => d.EnsureFolder(It.IsAny<string>())).Callback<string>(p => Directory.CreateDirectory(p));
            disk.Setup(d => d.DeleteFolder(It.IsAny<string>(), true)).Callback<string, bool>((p, _) => Directory.Delete(p, true));
            disk.Setup(d => d.MoveFolder(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>(Directory.Move);
            disk.Setup(d => d.GetDirectories(It.IsAny<string>())).Returns<string>(Directory.GetDirectories);
            disk.Setup(d => d.GetFiles(It.IsAny<string>(), false)).Returns<string, bool>((p, _) => Directory.GetFiles(p));

            Mocker.SetConstant<ICacheManager>(new CacheManager());
            Mocker.SetConstant<IPluginSourceCache>(Mocker.Resolve<PluginSourceCache>());
            Mocker.SetConstant<IPluginFolderService>(Mocker.Resolve<PluginFolderService>());
            Dapper.SqlMapper.AddTypeHandler(typeof(TestPluginSettings), new NzbDrone.Core.Datastore.Converters.ProviderSettingConverter());
            Mocker.SetConstant<IPluginSourceRepository>(Mocker.Resolve<PluginSourceRepository>());
            Mocker.SetConstant<IPluginRepository>(Mocker.Resolve<PluginRepository>());
            Mocker.SetConstant<IEnumerable<IPlugin>>(new IPlugin[] { new LoadedPlugin("Ocularr.Plugin.Moved"), new LoadedPlugin("Ocularr.Plugin.Gone"), new SettingsPlugin("Changed"), new SettingsPlugin("Broken"), new SettingsPlugin("Legacy"), new SettingsPlugin("Unreadable") });

            Mocker.GetMock<IServiceProvider>().Setup(s => s.GetService(typeof(GitHubPluginSource))).Returns(() => Mocker.Resolve<GitHubPluginSource>());
            Mocker.GetMock<IServiceProvider>().Setup(s => s.GetService(typeof(NuGetPluginSource))).Returns(() => Mocker.Resolve<NuGetPluginSource>());
            Mocker.SetConstant<IEnumerable<IPluginSource>>(new IPluginSource[] { Mocker.Resolve<GitHubPluginSource>(), Mocker.Resolve<NuGetPluginSource>() });

            Mocker.SetConstant<IPluginSourceFactory>(Mocker.Resolve<PluginSourceFactory>());
            Mocker.SetConstant<IPluginSettingsStore>(Mocker.Resolve<PluginSettingsStore>());
            Mocker.SetConstant<IPluginSourceMatcher>(Mocker.Resolve<PluginSourceMatcher>());
            Mocker.SetConstant<IPluginService>(Mocker.Resolve<PluginService>());
            Mocker.SetConstant<IPluginUpdateService>(Mocker.Resolve<PluginUpdateService>());

            _sourceFactory = Mocker.Resolve<IPluginSourceFactory>();
            _pluginRepository = Mocker.Resolve<IPluginRepository>();
            _installService = Mocker.Resolve<InstallPluginService>();
        }

        [TearDown]
        public void TearDownServer()
        {
            _server.Dispose();
        }

        private string PluginFolder(params string[] parts)
        {
            return Path.Combine(new[] { _appData, "plugins" }.Concat(parts).ToArray());
        }

        private void GivenGitHubRelease(string owner, string repo, string version, string downloadUrl, string body = "", int assetId = 1, byte[] package = null, string tree = "main")
        {
            var digest = package == null ? string.Empty : $"\"digest\":\"sha256:{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(package))}\",";

            _server.AddJson($"/api/repos/{owner}/{repo}/releases?per_page=100&page=1",
                $"[{{\"id\":{assetId},\"html_url\":\"https://github.com/{owner}/{repo}/releases/tag/v{version}\",\"tag_name\":\"v{version}\",\"target_commitish\":\"{tree}\",\"draft\":false,\"published_at\":\"2026-01-01T00:00:00Z\",\"body\":\"{body}\"," +
                $"\"assets\":[{{\"id\":{assetId},{digest}\"name\":\"Ocularr.Plugin.{repo}.{_framework}.zip\",\"state\":\"uploaded\",\"updated_at\":\"2026-01-0{assetId}T00:00:00Z\",\"url\":\"{_server.Url}/api/repos/{owner}/{repo}/releases/assets/{assetId}\",\"browser_download_url\":\"{downloadUrl}\"}}]}}]");
        }

        private void Activate()
        {
            NzbDrone.Common.Composition.PluginActivator.ActivatePending(PluginFolder());
        }

        private void GivenNuGetFeed(string feed, string packageId, string[] versions, bool requireAuth = false)
        {
            var id = packageId.ToLowerInvariant();

            Func<FakeResponse, Func<System.Net.HttpListenerRequest, FakeResponse>> secured = response => request =>
                !requireAuth || request.Headers["Authorization"] == "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("reader:secret"))
                    ? response
                    : new FakeResponse { StatusCode = 401 };

            _server.Add($"/{feed}/index.json", secured(FakeResponse.Json(
                $"{{\"version\":\"3.0.0\",\"resources\":[{{\"@id\":\"{_server.Url}/{feed}/registration/\",\"@type\":\"RegistrationsBaseUrl/3.6.0\"}},{{\"@id\":\"{_server.Url}/{feed}/flat/\",\"@type\":\"PackageBaseAddress/3.0.0\"}}]}}")));

            var pages = versions.Select((v, i) => $"{{\"@id\":\"{_server.Url}/{feed}/registration/{id}/page{i}.json\"}}");
            _server.Add($"/{feed}/registration/{id}/index.json", secured(FakeResponse.Json($"{{\"items\":[{string.Join(",", pages)}]}}")));

            for (var i = 0; i < versions.Length; i++)
            {
                var fullVersion = versions[i];
                var version = fullVersion.ToLowerInvariant();

                _server.Add($"/{feed}/registration/{id}/page{i}.json", secured(FakeResponse.Json(
                    $"{{\"items\":[{{\"catalogEntry\":{{\"version\":\"{fullVersion}\",\"dependencyGroups\":[{{\"targetFramework\":\"{_framework}\"}}]}}}}]}}")));

                _server.Add($"/{feed}/flat/{id}/{version}/{id}.{version}.nupkg", secured(FakeResponse.Redirect($"{_server.OtherOriginUrl}/packages/{id}.{version}.nupkg")));
                _server.Add($"/packages/{id}.{version}.nupkg", _ => new FakeResponse
                {
                    Body = FakePluginServer.CreatePackage($"lib/{_framework}/{packageId}.dll", $"lib/{_framework}/{fullVersion}.txt", "lib/net6.0/Old.dll", $"{packageId}.nuspec")
                });
            }
        }

        private PluginSourceDefinition AddGitHubSource(string name, string repository, string token = null)
        {
            var definition = new PluginSourceDefinition
            {
                Name = name,
                Implementation = nameof(GitHubPluginSource),
                Settings = new GitHubPluginSourceSettings { RepositoryUrl = repository, ApiUrl = $"{_server.Url}/api", Token = token }
            };

            _sourceFactory.Test(definition).IsValid.Should().BeTrue();

            return _sourceFactory.Create(definition);
        }

        private PluginSourceDefinition AddNuGetSource(string name, string feed, string packageId, string username = null, string password = null)
        {
            return _sourceFactory.Create(new PluginSourceDefinition
            {
                Name = name,
                Implementation = nameof(NuGetPluginSource),
                Settings = new NuGetPluginSourceSettings { FeedUrl = $"{_server.Url}/{feed}/index.json", PackageId = packageId, Username = username, Password = password }
            });
        }

        [Test]
        public void should_add_github_source_and_install_plugin()
        {
            _server.Add("/download/sample.zip", _ => new FakeResponse { Body = FakePluginServer.CreatePackage("Ocularr.Plugin.Sample.dll") });
            GivenGitHubRelease("owner", "Sample", "1.2.0", $"{_server.Url}/download/sample.zip");

            var source = AddGitHubSource("Sample", "https://github.com/owner/Sample");

            _installService.Execute(new InstallPluginCommand { SourceId = source.Id, Restart = false });
            Activate();

            File.Exists(PluginFolder("owner", "Sample", "Ocularr.Plugin.Sample.dll")).Should().BeTrue();
            Mocker.Resolve<IPluginService>().FindSource("owner", "sample").Id.Should().Be(source.Id);
            StoredPlugin("owner", "Sample").SourceId.Should().Be(source.Id);
            _sourceFactory.All().Should().ContainSingle(s => s.Name == "Sample" && s.Settings is GitHubPluginSourceSettings);
        }

        [Test]
        public void should_send_github_token_only_to_api_origin()
        {
            _server.Add("/api/repos/owner/Private/releases/assets/1", _ => FakeResponse.Redirect($"{_server.OtherOriginUrl}/objects/private.zip"));
            _server.Add("/objects/private.zip", _ => new FakeResponse { Body = FakePluginServer.CreatePackage("Ocularr.Plugin.Private.dll") });
            GivenGitHubRelease("owner", "Private", "1.0.0", $"{_server.Url}/unused.zip");

            var source = AddGitHubSource("Private", "https://github.com/owner/Private", "ghp_secret");

            _installService.Execute(new InstallPluginCommand { SourceId = source.Id, Restart = false });
            Activate();

            File.Exists(PluginFolder("owner", "Private", "Ocularr.Plugin.Private.dll")).Should().BeTrue();
            _server.Requests.Where(r => r.Url.StartsWith(_server.Url)).Should().OnlyContain(r => r.Authorization == "Bearer ghp_secret");
            _server.Requests.Where(r => r.Url.StartsWith(_server.OtherOriginUrl)).Should().OnlyContain(r => r.Authorization == null);

            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_stop_asking_github_while_rate_limited()
        {
            _server.Add("/api/repos/owner/Limited/releases?per_page=100&page=1", _ => new FakeResponse
            {
                StatusCode = 403,
                Headers = { ["X-RateLimit-Remaining"] = "0", ["X-RateLimit-Reset"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds().ToString() }
            });

            var definition = new PluginSourceDefinition
            {
                Name = "Limited",
                Implementation = nameof(GitHubPluginSource),
                Settings = new GitHubPluginSourceSettings { RepositoryUrl = "https://github.com/owner/Limited", ApiUrl = $"{_server.Url}/api" }
            };

            _sourceFactory.Test(definition).IsValid.Should().BeFalse();
            _sourceFactory.Test(definition).IsValid.Should().BeFalse();

            _server.Requests.Should().HaveCount(1);
            ExceptionVerification.IgnoreWarns();
        }

        [Test]
        public void should_add_nuget_source_and_install_newest_version()
        {
            GivenNuGetFeed("public", "Ocularr.Plugin.Feed", new[] { "1.0.0", "1.1.0", "2.0.0-beta.1" });

            var source = AddNuGetSource("Feed", "public", "Ocularr.Plugin.Feed");

            _sourceFactory.Test(source).IsValid.Should().BeTrue();
            _installService.Execute(new InstallPluginCommand { SourceId = source.Id, Restart = false });
            Activate();

            Directory.GetFiles(PluginFolder("nuget", "Ocularr.Plugin.Feed")).Select(Path.GetFileName)
                .Should().BeEquivalentTo("Ocularr.Plugin.Feed.dll", "1.1.0.txt", PluginReceipt.FileName);
            Mocker.Resolve<IPluginService>().FindSource("nuget", "Ocularr.Plugin.Feed").Id.Should().Be(source.Id);

            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_require_credentials_for_private_nuget_feed()
        {
            GivenNuGetFeed("private", "Ocularr.Plugin.Secret", new[] { "3.0.0" }, requireAuth: true);

            var anonymous = new PluginSourceDefinition
            {
                Name = "Anonymous",
                Implementation = nameof(NuGetPluginSource),
                Settings = new NuGetPluginSourceSettings { FeedUrl = $"{_server.Url}/private/index.json", PackageId = "Ocularr.Plugin.Secret" }
            };

            _sourceFactory.Test(anonymous).IsValid.Should().BeFalse();

            var source = AddNuGetSource("Secret", "private", "Ocularr.Plugin.Secret", "reader", "secret");
            _sourceFactory.Test(source).IsValid.Should().BeTrue();

            _installService.Execute(new InstallPluginCommand { SourceId = source.Id, Restart = false });
            Activate();

            File.Exists(PluginFolder("nuget", "Ocularr.Plugin.Secret", "Ocularr.Plugin.Secret.dll")).Should().BeTrue();
            _server.Requests.Where(r => r.Url.StartsWith(_server.OtherOriginUrl)).Should().OnlyContain(r => r.Authorization == null);

            ExceptionVerification.IgnoreWarns();
            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_switch_plugin_to_another_feed()
        {
            GivenNuGetFeed("first", "Ocularr.Plugin.Moved", new[] { "1.0.0" });
            GivenNuGetFeed("second", "Ocularr.Plugin.Moved", new[] { "1.5.0" });

            var first = AddNuGetSource("First", "first", "Ocularr.Plugin.Moved");
            Mocker.Resolve<IPluginService>().GetInstalledPlugins().ForEach(p => Mocker.Resolve<IPluginService>().GetDefinition(p));
            var second = AddNuGetSource("Second", "second", "Ocularr.Plugin.Moved");

            _installService.Execute(new InstallPluginCommand { SourceId = first.Id, Restart = false });
            _installService.Execute(new InstallPluginCommand { SourceId = second.Id, Restart = false });
            Activate();

            File.Exists(PluginFolder("nuget", "Ocularr.Plugin.Moved", "1.5.0.txt")).Should().BeTrue();
            File.Exists(PluginFolder("nuget", "Ocularr.Plugin.Moved", "1.0.0.txt")).Should().BeFalse();
            StoredPlugin("nuget", "Ocularr.Plugin.Moved").SourceId.Should().Be(second.Id);

            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_uninstall_plugin_and_forget_deleted_source()
        {
            GivenNuGetFeed("public", "Ocularr.Plugin.Gone", new[] { "1.0.0" });
            var source = AddNuGetSource("Gone", "public", "Ocularr.Plugin.Gone");
            _installService.Execute(new InstallPluginCommand { SourceId = source.Id, Restart = false });
            Activate();
            Mocker.Resolve<IPluginService>().GetInstalledPlugins().ForEach(p => Mocker.Resolve<IPluginService>().GetDefinition(p));
            StoredPlugin("nuget", "Ocularr.Plugin.Gone").SourceId.Should().Be(source.Id);

            _sourceFactory.Delete(source.Id);
            ((PluginService)Mocker.Resolve<IPluginService>()).Handle(new ProviderDeletedEvent<IPluginSource>(source.Id));

            var definition = StoredPlugin("nuget", "Ocularr.Plugin.Gone");
            definition.SourceId.Should().BeNull();

            _installService.Execute(new UninstallPluginCommand { PluginId = definition.Id, Restart = false });

            StoredPlugin("nuget", "Ocularr.Plugin.Gone").Should().NotBeNull();
            Mocker.Resolve<IPluginUpdateService>().GetStatus(StoredPlugin("nuget", "Ocularr.Plugin.Gone")).PendingRemoval.Should().BeTrue();

            Activate();
            ((PluginService)Mocker.Resolve<IPluginService>()).Handle(new Lifecycle.ApplicationStartedEvent());

            Directory.Exists(PluginFolder("nuget", "Ocularr.Plugin.Gone")).Should().BeFalse();
            StoredPlugin("nuget", "Ocularr.Plugin.Gone").Should().BeNull();

            ExceptionVerification.IgnoreWarns();
            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_request_restart_after_install()
        {
            GivenNuGetFeed("public", "Ocularr.Plugin.Restart", new[] { "1.0.0" });
            var source = AddNuGetSource("Restart", "public", "Ocularr.Plugin.Restart");

            _installService.Execute(new InstallPluginCommand { SourceId = source.Id });

            Mocker.GetMock<IManageCommandQueue>().Verify(q => q.Push(It.IsAny<Lifecycle.Commands.RestartCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());

            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_list_reinstall_and_delete_settings_of_unavailable_plugin()
        {
            GivenNuGetFeed("public", "Ocularr.Plugin.Stale", new[] { "1.0.0" });
            var source = AddNuGetSource("Stale", "public", "Ocularr.Plugin.Stale");

            var stale = new PluginDefinition { Owner = "nuget", Name = "Ocularr.Plugin.Stale", SourceId = source.Id, Settings = ThingiProvider.NullConfig.Instance };
            stale.ConfigContract = "StaleSettings";
            _pluginRepository.Insert(stale);

            var pluginService = Mocker.Resolve<IPluginService>();

            _pluginRepository.All().Should().NotContain(d => d.Id == stale.Id);
            pluginService.GetState(pluginService.FindDefinition(stale.Id)).Should().Be(PluginState.Missing);

            _installService.Execute(new InstallPluginCommand { PluginId = stale.Id, Restart = false });
            Activate();

            File.Exists(PluginFolder("nuget", "Ocularr.Plugin.Stale", "Ocularr.Plugin.Stale.dll")).Should().BeTrue();
            pluginService.GetState(pluginService.FindDefinition(stale.Id)).Should().Be(PluginState.FailedToLoad);

            pluginService.Delete(stale.Id);

            pluginService.FindDefinition(stale.Id).Should().BeNull();

            ExceptionVerification.IgnoreWarns();
            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_remember_chosen_source_on_first_install()
        {
            GivenNuGetFeed("first", "Ocularr.Plugin.Twice", new[] { "1.0.0" });
            GivenNuGetFeed("second", "Ocularr.Plugin.Twice", new[] { "1.0.0" });

            AddNuGetSource("First", "first", "Ocularr.Plugin.Twice");
            var second = AddNuGetSource("Second", "second", "Ocularr.Plugin.Twice");

            _installService.Execute(new InstallPluginCommand { SourceId = second.Id, Restart = false });

            var stored = StoredPlugin("nuget", "Ocularr.Plugin.Twice");
            stored.SourceId.Should().Be(second.Id);

            var pending = Mocker.Resolve<IPluginFolderService>().GetPending("nuget", "Ocularr.Plugin.Twice");
            pending.Version.ToString().Should().Be("1.0.0");
            pending.Receipt.SourceKey.Should().EndWith("/second/index.json|ocularr.plugin.twice");

            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_detect_and_install_rebuilt_github_release_of_same_version()
        {
            var first = FakePluginServer.CreatePackage("Ocularr.Plugin.Rebuilt.dll");
            var rebuilt = FakePluginServer.CreatePackage("Ocularr.Plugin.Rebuilt.dll", "rebuilt.txt");
            _server.Add("/download/first.zip", _ => new FakeResponse { Body = first });
            _server.Add("/download/rebuilt.zip", _ => new FakeResponse { Body = rebuilt });
            GivenGitHubRelease("owner", "Rebuilt", "1.0.0", $"{_server.Url}/download/first.zip", assetId: 1, package: first);

            var source = AddGitHubSource("Rebuilt", "https://github.com/owner/Rebuilt");
            _installService.Execute(new InstallPluginCommand { SourceId = source.Id, Restart = false });
            Activate();

            var pluginService = Mocker.Resolve<IPluginService>();
            var updateService = Mocker.Resolve<IPluginUpdateService>();
            var definition = StoredPlugin("owner", "Rebuilt");
            pluginService.SetAutoUpdate(definition.Id, true);

            updateService.GetStatus(StoredPlugin("owner", "Rebuilt"), true).Decision.Kind.Should().Be(PluginUpdateKind.None);

            GivenGitHubRelease("owner", "Rebuilt", "1.0.0", $"{_server.Url}/download/rebuilt.zip", assetId: 2, package: rebuilt);

            updateService.GetStatus(StoredPlugin("owner", "Rebuilt"), true).Decision.Kind.Should().Be(PluginUpdateKind.Rebuild);

            _installService.Execute(new CheckPluginUpdatesCommand { Restart = false });
            Activate();

            File.Exists(PluginFolder("owner", "Rebuilt", "rebuilt.txt")).Should().BeTrue();
            updateService.GetStatus(StoredPlugin("owner", "Rebuilt"), true).Decision.Kind.Should().Be(PluginUpdateKind.None);

            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_offer_branch_change_without_auto_installing_it()
        {
            _server.Add("/download/main.zip", _ => new FakeResponse { Body = FakePluginServer.CreatePackage("Ocularr.Plugin.Branchy.dll") });
            GivenGitHubRelease("owner", "Branchy", "2.0.0", $"{_server.Url}/download/main.zip");

            var source = AddGitHubSource("Branchy", "https://github.com/owner/Branchy");
            _installService.Execute(new InstallPluginCommand { SourceId = source.Id, Restart = false });
            Activate();
            Mocker.Resolve<IPluginService>().SetAutoUpdate(StoredPlugin("owner", "Branchy").Id, true);

            GivenGitHubRelease("owner", "Branchy", "1.0.0", $"{_server.Url}/download/develop.zip", tree: "develop");
            ((GitHubPluginSourceSettings)source.Settings).Branch = "develop";
            _sourceFactory.Update(source);

            Mocker.Resolve<IPluginUpdateService>().GetStatus(StoredPlugin("owner", "Branchy"), true).Decision.Kind.Should().Be(PluginUpdateKind.Switch);

            _installService.Execute(new CheckPluginUpdatesCommand { Restart = false });

            Mocker.Resolve<IPluginFolderService>().GetPending("owner", "Branchy").Should().BeNull();

            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_report_update_for_plugin_that_failed_to_load()
        {
            GivenNuGetFeed("public", "Ocularr.Plugin.Broken", new[] { "1.0.0" });
            var source = AddNuGetSource("Broken", "public", "Ocularr.Plugin.Broken");
            _installService.Execute(new InstallPluginCommand { SourceId = source.Id, Restart = false });
            Activate();

            GivenNuGetFeed("public", "Ocularr.Plugin.Broken", new[] { "1.0.0", "1.1.0" });

            var status = Mocker.Resolve<IPluginUpdateService>().GetStatus(StoredPlugin("nuget", "Ocularr.Plugin.Broken"), true);

            status.State.Should().Be(PluginState.FailedToLoad);
            status.Decision.Kind.Should().Be(PluginUpdateKind.Upgrade);
            status.Decision.Latest.Version.ToString().Should().Be("1.1.0");

            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_cancel_uninstall_before_restart()
        {
            GivenNuGetFeed("public", "Ocularr.Plugin.Kept", new[] { "1.0.0" });
            var source = AddNuGetSource("Kept", "public", "Ocularr.Plugin.Kept");
            _installService.Execute(new InstallPluginCommand { SourceId = source.Id, Restart = false });
            Activate();
            var definition = StoredPlugin("nuget", "Ocularr.Plugin.Kept");

            _installService.Execute(new UninstallPluginCommand { PluginId = definition.Id, Restart = false });
            _installService.Execute(new RollbackPluginCommand { PluginId = definition.Id, Restart = false });
            Activate();
            ((PluginService)Mocker.Resolve<IPluginService>()).Handle(new Lifecycle.ApplicationStartedEvent());

            File.Exists(PluginFolder("nuget", "Ocularr.Plugin.Kept", "Ocularr.Plugin.Kept.dll")).Should().BeTrue();
            StoredPlugin("nuget", "Ocularr.Plugin.Kept").Should().NotBeNull();

            ExceptionVerification.IgnoreWarns();
            ExceptionVerification.IgnoreErrors();
        }

        [Test]
        public void should_restore_source_when_cancelling_switch_to_another_feed()
        {
            GivenNuGetFeed("first", "Ocularr.Plugin.Switched", new[] { "1.0.0" });
            GivenNuGetFeed("second", "Ocularr.Plugin.Switched", new[] { "2.0.0" });
            var first = AddNuGetSource("SwitchFirst", "first", "Ocularr.Plugin.Switched");
            var second = AddNuGetSource("SwitchSecond", "second", "Ocularr.Plugin.Switched");
            _installService.Execute(new InstallPluginCommand { SourceId = first.Id, Restart = false });
            Activate();

            _installService.Execute(new InstallPluginCommand { SourceId = second.Id, Restart = false });
            StoredPlugin("nuget", "Ocularr.Plugin.Switched").SourceId.Should().Be(second.Id);

            _installService.Execute(new RollbackPluginCommand { PluginId = StoredPlugin("nuget", "Ocularr.Plugin.Switched").Id, Restart = false });

            StoredPlugin("nuget", "Ocularr.Plugin.Switched").SourceId.Should().Be(first.Id);
            Mocker.Resolve<IPluginFolderService>().GetPending("nuget", "Ocularr.Plugin.Switched").Should().BeNull();

            ExceptionVerification.IgnoreErrors();
        }

        private int GivenStoredSettings(string name, string configContract, string json)
        {
            var stored = new PluginDefinition { Owner = "owner", Name = name, Settings = ThingiProvider.NullConfig.Instance };
            _pluginRepository.Insert(stored);

            using var conn = Mocker.Resolve<NzbDrone.Core.Datastore.IMainDatabase>().OpenConnection();
            Dapper.SqlMapper.Execute(conn, "UPDATE \"Plugins\" SET \"Settings\" = @json, \"ConfigContract\" = @configContract WHERE \"Id\" = @id", new { json, configContract, id = stored.Id });

            return stored.Id;
        }

        private (string Settings, string ConfigContract) GetStoredRow(int id)
        {
            using var conn = Mocker.Resolve<NzbDrone.Core.Datastore.IMainDatabase>().OpenConnection();

            return Dapper.SqlMapper.QuerySingle<(string, string)>(conn, "SELECT \"Settings\", \"ConfigContract\" FROM \"Plugins\" WHERE \"Id\" = @id", new { id });
        }

        [Test]
        public void should_migrate_settings_stored_under_another_known_type()
        {
            var id = GivenStoredSettings("Changed", "NewznabSettings", "{\"limit\": 7, \"baseUrl\": \"http://old\"}");

            var definition = Mocker.Resolve<IPluginService>().GetDefinition(new SettingsPlugin("Changed"));

            ((TestPluginSettings)definition.Settings).Limit.Should().Be(7);
            GetStoredRow(id).ConfigContract.Should().Be(nameof(TestPluginSettings));
            ((TestPluginSettings)_pluginRepository.ReadSettings(id, typeof(TestPluginSettings))).Limit.Should().Be(7);

            ExceptionVerification.IgnoreWarns();
        }

        [Test]
        public void should_migrate_settings_the_old_known_type_cannot_read()
        {
            var id = GivenStoredSettings("Legacy", "NewznabSettings", "{\"limit\": 7, \"categories\": \"legacy\"}");

            var definition = Mocker.Resolve<IPluginService>().GetDefinition(new SettingsPlugin("Legacy"));

            ((TestPluginSettings)definition.Settings).Limit.Should().Be(7);
            GetStoredRow(id).ConfigContract.Should().Be(nameof(TestPluginSettings));

            ExceptionVerification.IgnoreWarns();
        }

        [Test]
        public void should_keep_original_settings_when_known_old_type_and_new_type_cannot_read_them()
        {
            const string json = "{\"limit\": \"x\", \"categories\": \"legacy\"}";
            var id = GivenStoredSettings("Unreadable", "NewznabSettings", json);

            ((TestPluginSettings)Mocker.Resolve<IPluginService>().GetDefinition(new SettingsPlugin("Unreadable")).Settings).Limit.Should().Be(5);
            GetStoredRow(id).Should().Be((json, "NewznabSettings"));

            ExceptionVerification.IgnoreWarns();
        }

        [Test]
        public void should_keep_original_settings_when_they_cannot_be_migrated()
        {
            const string json = "{\"limit\": \"not a number\", \"token\": \"secret\"}";
            var id = GivenStoredSettings("Broken", "OldSettings", json);

            var definition = Mocker.Resolve<IPluginService>().GetDefinition(new SettingsPlugin("Broken"));

            ((TestPluginSettings)definition.Settings).Limit.Should().Be(5);
            GetStoredRow(id).Should().Be((json, "OldSettings"));

            ExceptionVerification.IgnoreWarns();
        }

        private PluginDefinition StoredPlugin(string owner, string name)
        {
            return Mocker.Resolve<IPluginService>().GetStoredDefinitions()
                .FirstOrDefault(d => d.Owner.Equals(owner, StringComparison.OrdinalIgnoreCase) && d.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        private class SettingsPlugin : Plugin<TestPluginSettings>
        {
            private readonly string _name;

            public SettingsPlugin(string name)
            {
                _name = name;
            }

            public override string Name => _name;
            public override string Owner => "owner";
        }

        private class LoadedPlugin : Plugin
        {
            private readonly string _name;

            public LoadedPlugin(string name)
            {
                _name = name;
            }

            public override string Name => _name;
            public override string Owner => NuGetPluginSource.Owner;
        }
    }
}
