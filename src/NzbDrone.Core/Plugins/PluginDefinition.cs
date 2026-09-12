using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Plugins
{
    public class PluginDefinition : ProviderDefinition
    {
        public string Owner { get; set; }
        public int? SourceId { get; set; }
        public bool AutoUpdate { get; set; }

        public override bool Enable
        {
            get => true;
            set
            {
            }
        }
    }
}
