using NzbDrone.Core.Notifications;
using Ocularr.Api.V1.Provider;

namespace Ocularr.Api.V1.Connections;

public class ConnectionBulkResource : ProviderBulkResource<ConnectionBulkResource>
{
}

public class ConnectionBulkResourceMapper : ProviderBulkResourceMapper<ConnectionBulkResource, NotificationDefinition>
{
}
