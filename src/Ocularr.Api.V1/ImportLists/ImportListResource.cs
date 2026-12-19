using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.Languages;
using Ocularr.Api.V1.Provider;

namespace Ocularr.Api.V1.ImportLists;

public class ImportListResource : ProviderResource<ImportListResource>
{
    public bool EnableAutomaticAdd { get; set; }
    public bool SearchForMissingChapters { get; set; }
    public MonitorTypes ShouldMonitor { get; set; }
    public NewItemMonitorTypes MonitorNewItems { get; set; }
    public string? RootFolderPath { get; set; }
    public int QualityProfileId { get; set; }
    public int EditionProfileId { get; set; }
    public Language? Language { get; set; }
    public bool VolumeFolder { get; set; }
    public ImportListType ListType { get; set; }
    public int ListOrder { get; set; }
    public TimeSpan MinRefreshInterval { get; set; }
    public TagExistingType TagExisting { get; set; }
}

public class ImportListResourceMapper : ProviderResourceMapper<ImportListResource, ImportListDefinition>
{
    public override ImportListResource ToResource(ImportListDefinition definition)
    {
        var resource = base.ToResource(definition);

        resource.EnableAutomaticAdd = definition.EnableAutomaticAdd;
        resource.SearchForMissingChapters = definition.SearchForMissingChapters;
        resource.ShouldMonitor = definition.ShouldMonitor;
        resource.MonitorNewItems = definition.MonitorNewItems;
        resource.RootFolderPath = definition.RootFolderPath;
        resource.QualityProfileId = definition.QualityProfileId;
        resource.EditionProfileId = definition.EditionProfileId;
        resource.Language = definition.Language;
        resource.VolumeFolder = definition.VolumeFolder;
        resource.ListType = definition.ListType;
        resource.ListOrder = (int)definition.ListType;
        resource.MinRefreshInterval = definition.MinRefreshInterval;
        resource.TagExisting = definition.TagExisting;

        return resource;
    }

    public override ImportListDefinition ToModel(ImportListResource resource, ImportListDefinition? existingDefinition)
    {
        var definition = base.ToModel(resource, existingDefinition);

        definition.EnableAutomaticAdd = resource.EnableAutomaticAdd;
        definition.SearchForMissingChapters = resource.SearchForMissingChapters;
        definition.ShouldMonitor = resource.ShouldMonitor;
        definition.MonitorNewItems = resource.MonitorNewItems;
        definition.RootFolderPath = resource.RootFolderPath;
        definition.QualityProfileId = resource.QualityProfileId;
        definition.EditionProfileId = resource.EditionProfileId;
        definition.Language = resource.Language ?? Language.English;
        definition.VolumeFolder = resource.VolumeFolder;
        definition.ListType = resource.ListType;
        definition.MinRefreshInterval = resource.MinRefreshInterval;
        definition.TagExisting = resource.TagExisting;

        return definition;
    }
}
