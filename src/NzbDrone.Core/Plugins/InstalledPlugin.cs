using System.Collections.Generic;
using NuGet.Versioning;

namespace NzbDrone.Core.Plugins
{
    public class InstalledPlugin
    {
        public string Owner { get; set; }
        public string Name { get; set; }
        public string Folder { get; set; }
        public PluginReceipt Receipt { get; set; }
        public bool MatchesReceipt { get; set; }
        public string RawFileVersion { get; set; }
        public NuGetVersion FileVersion { get; set; }
        public bool IsPending { get; set; }

        public PluginReceipt TrustedReceipt => MatchesReceipt ? Receipt : null;

        public NuGetVersion Version => TrustedReceipt?.GetVersion() ?? FileVersion;

        public IReadOnlyCollection<string> Rejected => (IReadOnlyCollection<string>)Receipt?.Rejected ?? new List<string>();
    }
}
