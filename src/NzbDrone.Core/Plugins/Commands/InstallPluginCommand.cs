using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.Plugins.Commands
{
    public class InstallPluginCommand : Command
    {
        public int? PluginId { get; set; }
        public int? SourceId { get; set; }
        public string GithubUrl { get; set; }
        public bool Restart { get; set; } = true;

        public override bool SendUpdatesToClient => true;
        public override bool IsExclusive => true;
    }
}
