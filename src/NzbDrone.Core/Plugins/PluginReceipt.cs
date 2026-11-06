using System;
using System.Collections.Generic;
using NuGet.Versioning;

namespace NzbDrone.Core.Plugins
{
    public class PluginReceipt
    {
        public const string FileName = ".ocularr-receipt.json";
        public const int CurrentSchema = 1;

        public int Schema { get; set; } = CurrentSchema;
        public string SourceKind { get; set; }
        public string SourceKey { get; set; }
        public string Channel { get; set; }
        public string Version { get; set; }
        public string Tag { get; set; }
        public long? ReleaseId { get; set; }
        public long? AssetId { get; set; }
        public string AssetName { get; set; }
        public DateTime? AssetUpdatedAt { get; set; }
        public string Digest { get; set; }
        public string PackageSha256 { get; set; }
        public DateTime? PublishedAt { get; set; }
        public DateTime InstalledAt { get; set; }
        public string ArtifactKey { get; set; }
        public Dictionary<string, string> Files { get; set; } = new();
        public List<string> Rejected { get; set; } = new();
        public string RollbackReason { get; set; }

        public NuGetVersion GetVersion()
        {
            return NuGetVersion.TryParse(Version, out var version) ? version : null;
        }
    }
}
