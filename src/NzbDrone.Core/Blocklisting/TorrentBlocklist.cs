using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Blocklisting
{
    public class TorrentBlocklist : BaseBlocklist<TorrentDownloadProtocol>
    {
        public TorrentBlocklist(IBlocklistRepository blocklistRepository)
            : base(blocklistRepository)
        {
        }

        public override bool IsBlocklisted(int seriesId, ReleaseInfo release)
        {
            if (release is not TorrentInfo torrentInfo)
            {
                return false;
            }

            if (torrentInfo.InfoHash.IsNotNullOrWhiteSpace())
            {
                return _blocklistRepository.BlocklistedByTorrentInfoHash(seriesId, torrentInfo.InfoHash)
                    .Any(b => IsSame(b, torrentInfo));
            }

            return base.IsBlocklisted(seriesId, release);
        }

        public override void Enrich(Blocklist blocklist, ReleaseInfo release)
        {
            if (release is TorrentInfo torrentRelease)
            {
                blocklist.TorrentInfoHash = torrentRelease.InfoHash;
            }
        }

        protected override bool IsSame(Blocklist item, ReleaseInfo release)
        {
            return release is TorrentInfo torrentInfo && ReleaseComparer.SameTorrent(new ReleaseComparerModel(item), torrentInfo);
        }
    }
}
