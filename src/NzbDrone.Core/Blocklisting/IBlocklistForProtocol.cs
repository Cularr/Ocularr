using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Blocklisting
{
    public interface IBlocklistForProtocol
    {
        DownloadProtocol Protocol { get; }
        bool IsBlocklisted(int seriesId, ReleaseInfo release);
        void Enrich(Blocklist blocklist, ReleaseInfo release);
    }
}
