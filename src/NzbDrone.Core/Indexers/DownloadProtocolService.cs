using System.Collections.Generic;
using System.Linq;
using NLog;

namespace NzbDrone.Core.Indexers
{
    public interface IDownloadProtocolService
    {
        IEnumerable<DownloadProtocol> All();
        DownloadProtocolKind GetKind(DownloadProtocol protocol);
    }

    public class DownloadProtocolService : IDownloadProtocolService
    {
        private readonly List<DownloadProtocol> _protocols = new();
        private readonly Dictionary<DownloadProtocol, DownloadProtocolKind> _kinds = new();

        public DownloadProtocolService(IEnumerable<IDownloadProtocol> downloadProtocols, Logger logger)
        {
            var builtIn = new[] { DownloadProtocol.Usenet, DownloadProtocol.Torrent };
            var registrations = downloadProtocols.Select(p => new ProtocolRegistration(p.Protocol, p.Kind, p.GetType()));

            foreach (var registration in registrations.OrderBy(r => builtIn.Contains(r.Protocol) ? System.Array.IndexOf(builtIn, r.Protocol) : builtIn.Length).ThenBy(r => r.Protocol.Name))
            {
                if (registration.Protocol == DownloadProtocol.Unknown)
                {
                    logger.Error("Download protocol {0} uses the reserved name {1}, ignoring it", registration.Type.FullName, registration.Protocol);
                    continue;
                }

                if (_protocols.Contains(registration.Protocol))
                {
                    logger.Error("Download protocol {0} from {1} is already registered, ignoring it", registration.Protocol, registration.Type.FullName);
                    continue;
                }

                _protocols.Add(registration.Protocol);
                _kinds[registration.Protocol] = registration.Kind;
                DownloadProtocol.RegisterName(registration.Protocol);
            }
        }

        public IEnumerable<DownloadProtocol> All()
        {
            return _protocols;
        }

        public DownloadProtocolKind GetKind(DownloadProtocol protocol)
        {
            return _kinds.GetValueOrDefault(protocol, DownloadProtocolKind.Other);
        }

        private sealed record ProtocolRegistration(DownloadProtocol Protocol, DownloadProtocolKind Kind, System.Type Type);
    }
}
