using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.Plugins.Commands
{
    public class UninstallPluginCommand : Command
    {
        public int? PluginId { get; set; }
        public string GithubUrl { get; set; }
        public bool Restart { get; set; } = true;

        public override bool SendUpdatesToClient => true;
        public override bool IsExclusive => true;
    }
}
