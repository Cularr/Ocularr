using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.Plugins.Commands
{
    public class CheckPluginUpdatesCommand : Command
    {
        public bool Restart { get; set; } = true;

        public override bool SendUpdatesToClient => true;
        public override bool IsExclusive => true;
    }
}
