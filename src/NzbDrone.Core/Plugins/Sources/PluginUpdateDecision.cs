namespace NzbDrone.Core.Plugins.Sources
{
    public enum PluginUpdateKind
    {
        None,
        Upgrade,
        Rebuild,
        Switch,
        Unknown
    }

    public class PluginUpdateDecision
    {
        public PluginUpdateDecision(PluginUpdateKind kind, RemotePlugin latest, string reason, bool tracked = true)
        {
            Kind = kind;
            Latest = latest;
            Reason = reason;
            Tracked = tracked;
        }

        public PluginUpdateKind Kind { get; }
        public RemotePlugin Latest { get; }
        public string Reason { get; }
        public bool Tracked { get; }

        public bool IsAvailable => Kind is PluginUpdateKind.Upgrade or PluginUpdateKind.Rebuild or PluginUpdateKind.Switch;

        public bool CanAutoInstall => Kind is PluginUpdateKind.Upgrade or PluginUpdateKind.Rebuild && Tracked && Latest is { IsStale: false, IsIncomplete: false };
    }
}
