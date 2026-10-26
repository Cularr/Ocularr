using NzbDrone.Core.Notifications;
using Ocularr.Api.V1.Provider;

namespace Ocularr.Api.V1.Connections;

public class ConnectionResource : ProviderResource<ConnectionResource>
{
    public string? Link { get; set; }
    public bool OnGrab { get; set; }
    public bool OnDownload { get; set; }
    public bool OnUpgrade { get; set; }
    public bool OnImportComplete { get; set; }
    public bool OnRename { get; set; }
    public bool OnSeriesAdd { get; set; }
    public bool OnSeriesDelete { get; set; }
    public bool OnWorkFileDelete { get; set; }
    public bool OnWorkFileDeleteForUpgrade { get; set; }
    public bool OnHealthIssue { get; set; }
    public bool IncludeHealthWarnings { get; set; }
    public bool OnHealthRestored { get; set; }
    public bool OnApplicationUpdate { get; set; }
    public bool OnManualInteractionRequired { get; set; }
    public bool OnChapterRetag { get; set; }
    public bool SupportsOnGrab { get; set; }
    public bool SupportsOnDownload { get; set; }
    public bool SupportsOnUpgrade { get; set; }
    public bool SupportsOnImportComplete { get; set; }
    public bool SupportsOnRename { get; set; }
    public bool SupportsOnSeriesAdd { get; set; }
    public bool SupportsOnSeriesDelete { get; set; }
    public bool SupportsOnWorkFileDelete { get; set; }
    public bool SupportsOnWorkFileDeleteForUpgrade { get; set; }
    public bool SupportsOnHealthIssue { get; set; }
    public bool SupportsOnHealthRestored { get; set; }
    public bool SupportsOnApplicationUpdate { get; set; }
    public bool SupportsOnManualInteractionRequired { get; set; }
    public bool SupportsOnChapterRetag { get; set; }
    public string? TestCommand { get; set; }
}

public class ConnectionResourceMapper : ProviderResourceMapper<ConnectionResource, NotificationDefinition>
{
    public override ConnectionResource ToResource(NotificationDefinition definition)
    {
        var resource = base.ToResource(definition);

        resource.OnGrab = definition.OnGrab;
        resource.OnDownload = definition.OnDownload;
        resource.OnUpgrade = definition.OnUpgrade;
        resource.OnImportComplete = definition.OnImportComplete;
        resource.OnRename = definition.OnRename;
        resource.OnSeriesAdd = definition.OnSeriesAdd;
        resource.OnSeriesDelete = definition.OnSeriesDelete;
        resource.OnWorkFileDelete = definition.OnWorkFileDelete;
        resource.OnWorkFileDeleteForUpgrade = definition.OnWorkFileDeleteForUpgrade;
        resource.OnHealthIssue = definition.OnHealthIssue;
        resource.IncludeHealthWarnings = definition.IncludeHealthWarnings;
        resource.OnHealthRestored = definition.OnHealthRestored;
        resource.OnApplicationUpdate = definition.OnApplicationUpdate;
        resource.OnManualInteractionRequired = definition.OnManualInteractionRequired;
        resource.OnChapterRetag = definition.OnChapterRetag;
        resource.SupportsOnGrab = definition.SupportsOnGrab;
        resource.SupportsOnDownload = definition.SupportsOnDownload;
        resource.SupportsOnUpgrade = definition.SupportsOnUpgrade;
        resource.SupportsOnImportComplete = definition.SupportsOnImportComplete;
        resource.SupportsOnRename = definition.SupportsOnRename;
        resource.SupportsOnSeriesAdd = definition.SupportsOnSeriesAdd;
        resource.SupportsOnSeriesDelete = definition.SupportsOnSeriesDelete;
        resource.SupportsOnWorkFileDelete = definition.SupportsOnWorkFileDelete;
        resource.SupportsOnWorkFileDeleteForUpgrade = definition.SupportsOnWorkFileDeleteForUpgrade;
        resource.SupportsOnHealthIssue = definition.SupportsOnHealthIssue;
        resource.SupportsOnHealthRestored = definition.SupportsOnHealthRestored;
        resource.SupportsOnApplicationUpdate = definition.SupportsOnApplicationUpdate;
        resource.SupportsOnManualInteractionRequired = definition.SupportsOnManualInteractionRequired;
        resource.SupportsOnChapterRetag = definition.SupportsOnChapterRetag;

        return resource;
    }

    public override NotificationDefinition ToModel(ConnectionResource resource, NotificationDefinition? existingDefinition)
    {
        var definition = base.ToModel(resource, existingDefinition);

        definition.OnGrab = resource.OnGrab;
        definition.OnDownload = resource.OnDownload;
        definition.OnUpgrade = resource.OnUpgrade;
        definition.OnImportComplete = resource.OnImportComplete;
        definition.OnRename = resource.OnRename;
        definition.OnSeriesAdd = resource.OnSeriesAdd;
        definition.OnSeriesDelete = resource.OnSeriesDelete;
        definition.OnWorkFileDelete = resource.OnWorkFileDelete;
        definition.OnWorkFileDeleteForUpgrade = resource.OnWorkFileDeleteForUpgrade;
        definition.OnHealthIssue = resource.OnHealthIssue;
        definition.IncludeHealthWarnings = resource.IncludeHealthWarnings;
        definition.OnHealthRestored = resource.OnHealthRestored;
        definition.OnApplicationUpdate = resource.OnApplicationUpdate;
        definition.OnManualInteractionRequired = resource.OnManualInteractionRequired;
        definition.OnChapterRetag = resource.OnChapterRetag;
        definition.SupportsOnGrab = resource.SupportsOnGrab;
        definition.SupportsOnDownload = resource.SupportsOnDownload;
        definition.SupportsOnUpgrade = resource.SupportsOnUpgrade;
        definition.SupportsOnImportComplete = resource.SupportsOnImportComplete;
        definition.SupportsOnRename = resource.SupportsOnRename;
        definition.SupportsOnSeriesAdd = resource.SupportsOnSeriesAdd;
        definition.SupportsOnSeriesDelete = resource.SupportsOnSeriesDelete;
        definition.SupportsOnWorkFileDelete = resource.SupportsOnWorkFileDelete;
        definition.SupportsOnWorkFileDeleteForUpgrade = resource.SupportsOnWorkFileDeleteForUpgrade;
        definition.SupportsOnHealthIssue = resource.SupportsOnHealthIssue;
        definition.SupportsOnHealthRestored = resource.SupportsOnHealthRestored;
        definition.SupportsOnApplicationUpdate = resource.SupportsOnApplicationUpdate;
        definition.SupportsOnManualInteractionRequired = resource.SupportsOnManualInteractionRequired;
        definition.SupportsOnChapterRetag = resource.SupportsOnChapterRetag;

        return definition;
    }
}
