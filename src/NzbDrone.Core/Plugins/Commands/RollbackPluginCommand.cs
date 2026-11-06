using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.Plugins.Commands
{
    public class RollbackPluginCommand : Command
    {
        public int PluginId { get; set; }
        public bool Restart { get; set; } = true;
        public string Reason { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool IsExclusive => true;
    }
}
