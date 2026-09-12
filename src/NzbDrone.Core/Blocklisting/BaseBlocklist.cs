using System;
using System.Linq;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Blocklisting
{
    public abstract class BaseBlocklist<TProtocol> : IBlocklistForProtocol
        where TProtocol : IDownloadProtocol, new()
    {
        protected readonly IBlocklistRepository _blocklistRepository;

        protected BaseBlocklist(IBlocklistRepository blocklistRepository)
        {
            _blocklistRepository = blocklistRepository;
        }

        public DownloadProtocol Protocol { get; } = new TProtocol().Protocol;

        public virtual bool IsBlocklisted(int seriesId, ReleaseInfo release)
        {
            return BlocklistMatcher.IsBlocklisted(_blocklistRepository, seriesId, release, Protocol, IsSame);
        }

        public virtual void Enrich(Blocklist blocklist, ReleaseInfo release)
        {
        }

        protected virtual bool IsSame(Blocklist item, ReleaseInfo release)
        {
            return BlocklistMatcher.IsSameRelease(item, release);
        }
    }

    public static class BlocklistMatcher
    {
        public static bool IsBlocklisted(IBlocklistRepository blocklistRepository, int seriesId, ReleaseInfo release, DownloadProtocol protocol, Func<Blocklist, ReleaseInfo, bool> isSame)
        {
            return blocklistRepository.BlocklistedByTitle(seriesId, release.Title)
                .Where(b => b.Protocol == protocol)
                .Any(b => isSame(b, release));
        }

        public static bool IsSameRelease(Blocklist item, ReleaseInfo release)
        {
            return ReleaseComparer.SameNzb(new ReleaseComparerModel(item), release);
        }
    }
}
