using NzbDrone.Core.Plugins.Commands;

namespace NzbDrone.Core.Plugins
{
    public interface IInstallPluginService
    {
        void Install(InstallPluginCommand message);
    }
}
