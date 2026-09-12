using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Plugins.Events
{
    public class PluginSettingsUpdatedEvent : IEvent
    {
        public PluginDefinition Definition { get; }

        public PluginSettingsUpdatedEvent(PluginDefinition definition)
        {
            Definition = definition;
        }
    }
}
