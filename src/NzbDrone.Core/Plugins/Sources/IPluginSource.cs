using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Plugins.Sources
{
    public interface IPluginSource : IProvider
    {
        PluginKey GetPluginKey();
        string GetSourceKey();
        RemotePlugin GetLatestRelease(bool refresh = false);
        PluginUpdateDecision Evaluate(InstalledPlugin installed, RemotePlugin latest);
        void DownloadPackage(RemotePlugin release, string packageFile);
        void ExtractPackage(string packageFile, string destination);
    }
}
