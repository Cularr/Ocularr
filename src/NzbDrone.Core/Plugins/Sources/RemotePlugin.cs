using System;
using NuGet.Versioning;

namespace NzbDrone.Core.Plugins.Sources
{
    public class RemotePlugin
    {
        public string Name { get; set; }
        public string Owner { get; set; }
        public string Url { get; set; }
        public NuGetVersion Version { get; set; }
        public string PackageUrl { get; set; }
        public string Sha256 { get; set; }
        public string Tree { get; set; }
        public string SourceKind { get; set; }
        public string SourceKey { get; set; }
        public string Tag { get; set; }
        public long? ReleaseId { get; set; }
        public long? AssetId { get; set; }
        public string AssetName { get; set; }
        public DateTime? AssetUpdatedAt { get; set; }
        public DateTime? PublishedAt { get; set; }
        public string ArtifactKey { get; set; }
        public bool IsStale { get; set; }
        public bool IsIncomplete { get; set; }

        public string Digest => Sha256 == null ? null : $"sha256:{Sha256.ToLowerInvariant()}";
    }
}
