using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NuGet.Versioning;
using NUnit.Framework;
using NzbDrone.Common.Composition;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Lifecycle.Commands;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Plugins.Sources.GitHub;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.PluginTests
{
    public abstract class InstallPluginServiceFixtureBase : CoreTest<InstallPluginService>
    {
        protected string _appData;
        protected string _destination;
        protected PluginSourceDefinition _source;
        protected Mock<IPluginSource> _sourceInstance;
        protected string[] _packageFiles;

        protected static readonly byte[] NewAssembly = File.ReadAllBytes(typeof(Mock).Assembly.Location);
        protected static readonly byte[] OldAssembly = File.ReadAllBytes(typeof(Assert).Assembly.Location);

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IPluginSettingsStore>(Mocker.Resolve<PluginSettingsStore>());
            Mocker.SetConstant<IPluginSourceMatcher>(Mocker.Resolve<PluginSourceMatcher>());
            Mocker.SetConstant<IPluginFolderReader>(Mocker.Resolve<PluginFolderReader>());
            _appData = Path.Combine(TempFolder, "appdata");
            _destination = Path.Combine(_appData, "plugins", "owner", "Repo");
            _packageFiles = new[] { "Ocularr.Plugin.Repo.dll" };

            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.AppDataFolder).Returns(_appData);
            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.TempFolder).Returns(Path.Combine(TempFolder, "temp"));

            Mocker.GivenRealDisk();

            Mocker.SetConstant<IPluginFolderService>(Mocker.Resolve<PluginFolderService>());
            Mocker.SetConstant<IPluginUpdateService>(Mocker.Resolve<PluginUpdateService>());

            _source = new PluginSourceDefinition { Id = 7, Name = "owner/Repo" };
            _sourceInstance = new Mock<IPluginSource>();
            _sourceInstance.Setup(s => s.GetPluginKey()).Returns(new PluginKey("owner", "Repo"));
            _sourceInstance.Setup(s => s.GetLatestRelease(It.IsAny<bool>())).Returns(new RemotePlugin { Owner = "owner", Name = "Repo", Version = new NuGetVersion(1, 0, 0), SourceKey = "github/owner/repo", ArtifactKey = "a1" });
            _sourceInstance.Setup(s => s.DownloadPackage(It.IsAny<RemotePlugin>(), It.IsAny<string>())).Callback<RemotePlugin, string>((_, f) => File.WriteAllText(f, "package"));
            _sourceInstance.Setup(s => s.ExtractPackage(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>((_, d) =>
            {
                Directory.CreateDirectory(d);
                _packageFiles.ToList().ForEach(f => File.WriteAllBytes(Path.Combine(d, f), NewAssembly));
            });

            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.Find(7)).Returns(_source);
            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.All()).Returns(() => new List<PluginSourceDefinition> { _source });
            Mocker.GetMock<IPluginSourceFactory>().Setup(f => f.GetInstance(It.IsAny<PluginSourceDefinition>())).Returns(_sourceInstance.Object);
            Mocker.GetMock<IPluginService>().Setup(s => s.GetInstalledPlugins()).Returns(new List<IPlugin>());
        }

        protected void Activate()
        {
            PluginActivator.ActivatePending(Path.Combine(_appData, "plugins"));
        }

        protected void GivenInstalled(string owner = "owner", string name = "Repo")
        {
            var folder = Path.Combine(_appData, "plugins", owner, name);
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "Ocularr.Plugin.Repo.dll"), OldAssembly);
        }

        protected PluginDefinition GivenStoredPlugin(PluginState state, bool autoUpdate = true)
        {
            var definition = new PluginDefinition { Id = 5, Owner = "owner", Name = "Repo", SourceId = 7, AutoUpdate = autoUpdate };

            if (state != PluginState.Missing)
            {
                GivenInstalled();
            }

            Mocker.GetMock<IPluginService>().Setup(s => s.GetStoredDefinitions()).Returns(new List<PluginDefinition> { definition });
            Mocker.GetMock<IPluginService>().Setup(s => s.FindDefinition(5)).Returns(definition);
            Mocker.GetMock<IPluginService>().Setup(s => s.GetState(definition)).Returns(state);
            Mocker.GetMock<IPluginService>().Setup(s => s.GetSource(definition)).Returns(_source);

            return definition;
        }

        protected RemotePlugin GivenDecision(PluginUpdateKind kind, bool stale = false)
        {
            var latest = new RemotePlugin { Owner = "owner", Name = "Repo", Version = new NuGetVersion(1, 1, 0), SourceKey = "github/owner/repo", ArtifactKey = "a2", IsStale = stale };

            _sourceInstance.Setup(s => s.GetLatestRelease(It.IsAny<bool>())).Returns(latest);
            _sourceInstance.Setup(s => s.Evaluate(It.IsAny<InstalledPlugin>(), latest)).Returns(new PluginUpdateDecision(kind, latest, kind.ToString()));

            return latest;
        }

        protected void VerifyRestarts(int times)
        {
            Mocker.GetMock<IManageCommandQueue>().Verify(q => q.Push(It.IsAny<RestartCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Exactly(times));
        }

        protected void VerifyNoDownload()
        {
            _sourceInstance.Verify(s => s.DownloadPackage(It.IsAny<RemotePlugin>(), It.IsAny<string>()), Times.Never());
            VerifyRestarts(0);
        }

        protected Func<int?> GivenStoredSource(int? sourceId)
        {
            Mocker.GetMock<IPluginService>().Setup(s => s.SetSource("owner", "Repo", It.IsAny<int?>())).Returns<string, string, int?>((_, _, id) =>
            {
                var previous = sourceId;
                sourceId = id;
                return previous;
            });

            return () => sourceId;
        }

        protected static bool IsBranchSource(PluginSourceDefinition definition)
        {
            var settings = (GitHubPluginSourceSettings)definition.Settings;

            return definition.Name == "owner/Repo#feature-x" &&
                   settings.RepositoryUrl == "https://github.com/owner/Repo" &&
                   settings.Branch == "feature-x";
        }

        protected static bool IsGitHubSource(PluginSourceDefinition definition)
        {
            return definition.Name == "owner/Repo" &&
                   definition.Implementation == nameof(GitHubPluginSource) &&
                   ((GitHubPluginSourceSettings)definition.Settings).RepositoryUrl == "https://github.com/owner/Repo";
        }
    }
}
