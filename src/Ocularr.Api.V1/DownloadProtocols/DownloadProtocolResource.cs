using NzbDrone.Core.Indexers;

namespace Ocularr.Api.V1.DownloadProtocols
{
    public class DownloadProtocolResource
    {
        public DownloadProtocol Protocol { get; set; }
        public required string Name { get; set; }
        public DownloadProtocolKind Kind { get; set; }
    }
}
