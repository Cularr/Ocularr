using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.RootFolders;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.RootFolders;

public class RootFolderResource : RestResource
{
    public string? Path { get; set; }
    public int DefaultQualityProfileId { get; set; }
    public int DefaultEditionProfileId { get; set; }
    public MonitorTypes DefaultMonitorOption { get; set; }
    public NewItemMonitorTypes DefaultNewItemMonitorOption { get; set; }
    public HashSet<int> DefaultTags { get; set; } = [];
    public bool Accessible { get; set; }
    public bool IsEmpty { get; set; }
    public long? FreeSpace { get; set; }
    public long? TotalSpace { get; set; }

    public List<UnmappedFolder> UnmappedFolders { get; set; } = [];
    public List<UnsortedItem> UnsortedItems { get; set; } = [];
}

public static class RootFolderResourceMapper
{
    public static RootFolderResource ToResource(this RootFolder model)
    {
        return new RootFolderResource
        {
            Id = model.Id,
            Path = model.Path.GetCleanPath(),
            DefaultQualityProfileId = model.DefaultQualityProfileId,
            DefaultEditionProfileId = model.DefaultEditionProfileId,
            DefaultMonitorOption = model.DefaultMonitorOption,
            DefaultNewItemMonitorOption = model.DefaultNewItemMonitorOption,
            DefaultTags = model.DefaultTags,
            Accessible = model.Accessible,
            IsEmpty = model.IsEmpty,
            FreeSpace = model.FreeSpace,
            TotalSpace = model.TotalSpace,
            UnmappedFolders = model.UnmappedFolders,
            UnsortedItems = model.UnsortedItems
        };
    }

    public static RootFolder ToModel(this RootFolderResource resource)
    {
        return new RootFolder
        {
            Id = resource.Id,

            Path = resource.Path,
            DefaultQualityProfileId = resource.DefaultQualityProfileId,
            DefaultEditionProfileId = resource.DefaultEditionProfileId,
            DefaultMonitorOption = resource.DefaultMonitorOption,
            DefaultNewItemMonitorOption = resource.DefaultNewItemMonitorOption,
            DefaultTags = resource.DefaultTags

            // Accessible
            // IsEmpty
            // FreeSpace
            // UnmappedFolders
        };
    }

    public static List<RootFolderResource> ToResource(this IEnumerable<RootFolder> models)
    {
        return models.Select(ToResource).ToList();
    }
}
