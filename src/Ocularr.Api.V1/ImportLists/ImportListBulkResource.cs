using FluentValidation;
using FluentValidation.Results;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using Ocularr.Api.V1.Provider;

namespace Ocularr.Api.V1.ImportLists;

public class ImportListBulkResource : ProviderBulkResource<ImportListBulkResource>
{
    public bool? EnableAutomaticAdd { get; set; }
    public string? RootFolderPath { get; set; }
    public int? QualityProfileId { get; set; }
    public int? EditionProfileId { get; set; }
    public Language? Language { get; set; }
    public TagExistingType? TagExisting { get; set; }
}

public class ImportListBulkResourceMapper : ProviderBulkResourceMapper<ImportListBulkResource, ImportListDefinition>
{
    public override List<ImportListDefinition> UpdateModel(ImportListBulkResource resource, List<ImportListDefinition> existingDefinitions)
    {
        if (resource.Language != null && IsoLanguages.Get(resource.Language) == null)
        {
            throw new ValidationException(new[] { new ValidationFailure(nameof(resource.Language), "Invalid Language value") });
        }

        existingDefinitions.ForEach(existing =>
        {
            existing.EnableAutomaticAdd = resource.EnableAutomaticAdd ?? existing.EnableAutomaticAdd;
            existing.RootFolderPath = resource.RootFolderPath ?? existing.RootFolderPath;
            existing.QualityProfileId = resource.QualityProfileId ?? existing.QualityProfileId;
            existing.EditionProfileId = resource.EditionProfileId ?? existing.EditionProfileId;
            existing.Language = resource.Language ?? existing.Language;
            existing.TagExisting = resource.TagExisting ?? existing.TagExisting;
        });

        return existingDefinitions;
    }
}
