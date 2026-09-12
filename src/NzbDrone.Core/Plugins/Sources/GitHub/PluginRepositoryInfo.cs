namespace NzbDrone.Core.Plugins.Sources.GitHub
{
    public readonly record struct PluginRepositoryInfo(string Owner, string Name, string Tree);
}
