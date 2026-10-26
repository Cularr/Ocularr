using NzbDrone.Core.Extras.Metadata;
using Ocularr.Api.V1.Provider;

namespace Ocularr.Api.V1.Metadata;

public class MetadataBulkResource : ProviderBulkResource<MetadataBulkResource>
{
}

public class MetadataBulkResourceMapper : ProviderBulkResourceMapper<MetadataBulkResource, MetadataDefinition>
{
}
