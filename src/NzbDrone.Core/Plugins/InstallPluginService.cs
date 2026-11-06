using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Core.Lifecycle.Commands;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Plugins.Commands;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Plugins.Sources.GitHub;

namespace NzbDrone.Core.Plugins
{
    public class InstallPluginService : IExecute<InstallPluginCommand>, IExecute<UninstallPluginCommand>, IExecute<CheckPluginUpdatesCommand>, IExecute<RollbackPluginCommand>
    {
        private readonly IPluginService _pluginService;
        private readonly IPluginUpdateService _updateService;
        private readonly IPluginSourceFactory _sourceFactory;
        private readonly IPluginFolderService _folderService;
        private readonly IDiskProvider _diskProvider;
        private readonly IAppFolderInfo _appFolderInfo;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public InstallPluginService(IPluginService pluginService,
                                    IPluginUpdateService updateService,
                                    IPluginSourceFactory sourceFactory,
                                    IPluginFolderService folderService,
                                    IDiskProvider diskProvider,
                                    IAppFolderInfo appFolderInfo,
                                    IManageCommandQueue commandQueueManager,
                                    Logger logger)
        {
            _pluginService = pluginService;
            _updateService = updateService;
            _sourceFactory = sourceFactory;
            _folderService = folderService;
            _diskProvider = diskProvider;
            _appFolderInfo = appFolderInfo;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        public void Execute(InstallPluginCommand message)
        {
            Handle(message);
        }

        public void Execute(UninstallPluginCommand message)
        {
            lock (_folderService.SyncRoot)
            {
                Handle(message);
            }
        }

        public void Execute(CheckPluginUpdatesCommand message)
        {
            Handle(message);
        }

        public void Execute(RollbackPluginCommand message)
        {
            try
            {
                lock (_folderService.SyncRoot)
                {
                    Handle(message);
                }
            }
            finally
            {
                if (message.Reason != null)
                {
                    RequestRestart(message.Restart);
                }
            }
        }

        private void Handle(InstallPluginCommand message)
        {
            var definition = message switch
            {
                { SourceId: { } sourceId } => _sourceFactory.Find(sourceId) ?? throw new CommandFailedException($"Plugin source {sourceId} does not exist"),
                { PluginId: { } pluginId } => GetPluginSource(pluginId),
                _ => GetOrAddGitHubSource(message.GithubUrl)
            };

            var source = _sourceFactory.GetInstance(definition);
            RemotePlugin release;

            try
            {
                release = source.GetLatestRelease(true);
            }
            catch (PluginSourceException ex)
            {
                throw new CommandFailedException($"Unable to reach plugin source {definition.Name}: {ex.Message}", ex);
            }

            if (release == null)
            {
                throw new CommandFailedException($"No compatible release found for {definition.Name}");
            }

            if (release.IsStale)
            {
                throw new CommandFailedException($"Unable to reach plugin source {definition.Name}, try again later");
            }

            lock (_folderService.SyncRoot)
            {
                InstallPlugin(source, definition, release);
            }

            RequestRestart(message.Restart);
        }

        private void Handle(UninstallPluginCommand message)
        {
            var (owner, name) = GetUninstallKey(message);

            if (owner == null)
            {
                throw new CommandFailedException("Plugin to uninstall was not found");
            }

            var installed = _folderService.GetInstalled(owner, name);

            _logger.ProgressInfo("Uninstalling plugin [{0}/{1}]", owner, name);

            var removalPending = _folderService.FindInstalledFolder(owner, name) != null;

            if (removalPending)
            {
                _folderService.QueueRemoval(owner, name);
            }
            else
            {
                _folderService.CancelPending(owner, name);
            }

            _pluginService.Remove(owner, name, removalPending);

            _logger.ProgressInfo(installed?.Version != null
                ? $"Plugin [{owner}/{name}] v{installed.Version.ToNormalizedString()} uninstalled"
                : $"Plugin [{owner}/{name}] uninstalled");

            RequestRestart(message.Restart);
        }

        private void Handle(CheckPluginUpdatesCommand message)
        {
            var updated = false;

            var statuses = _pluginService.GetStoredDefinitions()
                .Where(d => d.AutoUpdate)
                .Select(d => _updateService.GetStatus(d, true))
                .Where(s => s.Decision?.CanAutoInstall == true)
                .ToList();

            foreach (var status in statuses)
            {
                try
                {
                    lock (_folderService.SyncRoot)
                    {
                        if (_pluginService.FindDefinition(status.Definition.Id) is not { AutoUpdate: true })
                        {
                            continue;
                        }

                        InstallPlugin(_sourceFactory.GetInstance(status.Source), status.Source, status.Decision.Latest);
                    }

                    updated = true;
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Unable to update plugin {0}/{1}", status.Definition.Owner, status.Definition.Name);
                }
            }

            if (updated)
            {
                RequestRestart(message.Restart);
            }
        }

        private void Handle(RollbackPluginCommand message)
        {
            var definition = _pluginService.FindDefinition(message.PluginId) ?? throw new CommandFailedException($"Plugin {message.PluginId} does not exist");

            var state = _folderService.GetState(definition.Owner, definition.Name);

            if (message.Reason == null && (state.Pending != null || state.PendingRemoval))
            {
                _logger.ProgressInfo("Cancelling pending change of plugin [{0}/{1}]", definition.Owner, definition.Name);
                _folderService.CancelPending(definition.Owner, definition.Name);
                _pluginService.CancelRemoval(definition.Owner, definition.Name);
                _pluginService.RestoreSource(definition, state.Active?.Receipt);

                return;
            }

            if (!state.CanRollback)
            {
                throw new CommandFailedException($"Plugin {definition.Owner}/{definition.Name} has no previous version");
            }

            _logger.ProgressInfo("Rolling back plugin [{0}/{1}]", definition.Owner, definition.Name);

            try
            {
                _folderService.QueueRollback(definition.Owner, definition.Name, message.Reason);
            }
            catch (InvalidOperationException ex)
            {
                throw new CommandFailedException(ex.Message, ex);
            }

            if (message.Reason == null)
            {
                RequestRestart(message.Restart);
            }
        }

        private void InstallPlugin(IPluginSource source, PluginSourceDefinition definition, RemotePlugin release)
        {
            var (owner, name) = source.GetPluginKey();

            if (!PluginReleaseRules.IsSafeName(owner) || !PluginReleaseRules.IsSafeName(name))
            {
                throw new CommandFailedException($"Plugin source {definition.Name} does not name a valid plugin");
            }

            (owner, name) = _folderService.GetFolderKey(owner, name);

            var title = $"{owner}/{name} v{release.Version.ToNormalizedString()}";
            var tempFolder = Path.Combine(_appFolderInfo.TempFolder, "plugins");
            var packageFile = Path.Combine(tempFolder, $"{name}.package");
            var staging = _folderService.CreateStagingFolder(owner, name);
            string packageHash;

            DeleteFolder(tempFolder);
            _diskProvider.EnsureFolder(tempFolder);

            try
            {
                _logger.ProgressInfo("Downloading plugin [{0}]", title);
                source.DownloadPackage(release, packageFile);
                packageHash = HashFile(packageFile);

                _logger.ProgressInfo("Extracting plugin [{0}]", title);
                source.ExtractPackage(packageFile, staging);
            }
            catch (Exception ex) when (ex is not CommandFailedException)
            {
                DeleteFolder(staging);
                throw new CommandFailedException($"Unable to install plugin {title}: {ex.Message}", ex);
            }
            finally
            {
                DeleteFolder(tempFolder);
            }

            try
            {
                Validate(staging, title, owner, name);

                var current = _folderService.GetInstalled(owner, name);

                _folderService.WriteReceipt(staging, new PluginReceipt
                {
                    SourceKind = release.SourceKind,
                    SourceKey = release.SourceKey,
                    Channel = release.Tree,
                    Version = release.Version.ToFullString(),
                    Tag = release.Tag,
                    ReleaseId = release.ReleaseId,
                    AssetId = release.AssetId,
                    AssetName = release.AssetName,
                    AssetUpdatedAt = release.AssetUpdatedAt,
                    Digest = release.Digest,
                    PackageSha256 = packageHash,
                    PublishedAt = release.PublishedAt,
                    InstalledAt = DateTime.UtcNow,
                    ArtifactKey = release.ArtifactKey,
                    Rejected = (current?.Rejected ?? Array.Empty<string>()).Where(k => k != release.ArtifactKey).ToList()
                });

                var previousSourceId = _pluginService.SetSource(owner, name, definition.Id);

                try
                {
                    _folderService.CommitPending(owner, name, staging);
                }
                catch when (previousSourceId != definition.Id)
                {
                    _pluginService.SetSource(owner, name, previousSourceId);
                    throw;
                }
            }
            catch
            {
                DeleteFolder(staging);
                throw;
            }

            _logger.ProgressInfo("Plugin [{0}] installed", title);
        }

        private void Validate(string staging, string title, string owner, string name)
        {
            if (!PluginPackage.ContainsPluginAssembly(staging))
            {
                throw new CommandFailedException($"Plugin package {title} contains no Ocularr plugin");
            }

            try
            {
                PluginPackage.ValidatePluginAssemblies(staging);
            }
            catch (InvalidDataException ex)
            {
                throw new CommandFailedException($"Plugin package {title} is invalid: {ex.Message}", ex);
            }

            foreach (var assembly in PluginPackage.GetPluginAssemblies(staging))
            {
                if (_folderService.FindFolderWithAssembly(assembly, owner, name) is { } duplicate)
                {
                    throw new CommandFailedException($"{assembly} is already installed in {duplicate}, uninstall that plugin first");
                }
            }
        }

        private static string HashFile(string path)
        {
            using var stream = File.OpenRead(path);

            return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        }

        private PluginSourceDefinition GetPluginSource(int pluginId)
        {
            var plugin = _pluginService.FindDefinition(pluginId) ?? throw new CommandFailedException($"Plugin {pluginId} does not exist");

            return _pluginService.GetSource(plugin) ??
                   throw new CommandFailedException($"Plugin {plugin.Owner}/{plugin.Name} has no known source, add a plugin source for it first");
        }

        private PluginSourceDefinition GetOrAddGitHubSource(string githubUrl)
        {
            var (owner, name, tree) = GitHubPluginSource.ParseRepository(githubUrl);

            if (owner == null)
            {
                throw new CommandFailedException($"{githubUrl} is not a GitHub repository");
            }

            var existing = _sourceFactory.All().FirstOrDefault(s =>
                s.Settings is GitHubPluginSourceSettings settings &&
                GitHubPluginSource.ParseRepository(settings.RepositoryUrl) is var repo &&
                string.Equals(repo.Owner, owner, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(repo.Name, name, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(GitHubPluginSource.GetChannel(settings.Branch?.Trim()), GitHubPluginSource.GetChannel(tree), StringComparison.Ordinal));

            if (existing != null)
            {
                return existing;
            }

            var branch = GitHubPluginSource.GetChannel(tree);
            var sourceName = $"{owner}/{name}" + (branch != null ? $"#{branch}" : "");
            var names = _sourceFactory.All().Select(s => s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

            for (var i = 2; names.Contains(sourceName); i++)
            {
                sourceName = $"{owner}/{name} ({i})";
            }

            return _sourceFactory.Create(new PluginSourceDefinition
            {
                Name = sourceName,
                Implementation = nameof(GitHubPluginSource),
                Settings = new GitHubPluginSourceSettings { RepositoryUrl = $"https://github.com/{owner}/{name}", Branch = branch }
            });
        }

        private PluginKey GetUninstallKey(UninstallPluginCommand message)
        {
            if (message.PluginId is { } pluginId)
            {
                var definition = _pluginService.FindDefinition(pluginId);

                return definition == null ? default : new PluginKey(definition.Owner, definition.Name);
            }

            var (owner, name, _) = GitHubPluginSource.ParseRepository(message.GithubUrl);

            return new PluginKey(owner, name);
        }

        private void RequestRestart(bool restart)
        {
            if (restart)
            {
                _logger.ProgressInfo("Restarting Ocularr to apply plugin changes");
                _commandQueueManager.Push(new RestartCommand());
            }
            else
            {
                _logger.ProgressInfo("Restart Ocularr to apply plugin changes");
            }
        }

        private void DeleteFolder(string folder)
        {
            if (_diskProvider.FolderExists(folder))
            {
                _diskProvider.DeleteFolder(folder, true);
            }
        }
    }
}
