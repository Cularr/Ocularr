using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.Plugins.Sources.NuGet
{
    public class NuGetServiceIndex
    {
        public List<NuGetServiceResource> Resources { get; set; } = new();
    }

    public class NuGetServiceResource
    {
        [JsonProperty("@id")]
        public string Id { get; set; }

        [JsonProperty("@type")]
        public string Type { get; set; }
    }

    public class NuGetRegistrationIndex
    {
        public List<NuGetRegistrationPage> Items { get; set; } = new();
    }

    public class NuGetRegistrationPage
    {
        [JsonProperty("@id")]
        public string Id { get; set; }

        public List<NuGetRegistrationLeaf> Items { get; set; }
    }

    public class NuGetRegistrationLeaf
    {
        public NuGetCatalogEntry CatalogEntry { get; set; }
        public string PackageContent { get; set; }
    }

    public class NuGetCatalogEntry
    {
        public string Version { get; set; }
        public string Description { get; set; }
        public string ReleaseNotes { get; set; }
        public bool? Listed { get; set; }
        public string PackageContent { get; set; }
        public List<NuGetDependencyGroup> DependencyGroups { get; set; }
    }

    public class NuGetDependencyGroup
    {
        public string TargetFramework { get; set; }
    }

    public class NuGetPackageVersion
    {
        public string Version { get; set; }
        public bool Listed { get; set; }
        public string Description { get; set; }
        public string ReleaseNotes { get; set; }
        public string PackageContent { get; set; }
        public List<string> Frameworks { get; set; } = new();
    }

    public class NuGetPackageVersions
    {
        public List<NuGetPackageVersion> Versions { get; set; } = new();
        public string PackageBaseAddress { get; set; }
        public bool Incomplete { get; set; }
    }
}
