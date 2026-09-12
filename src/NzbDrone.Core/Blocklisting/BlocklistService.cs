using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Blocklisting
{
    public interface IBlocklistService
    {
        bool Blocklisted(int seriesId, ReleaseInfo release);
        bool BlocklistedTorrentHash(int seriesId, string hash);
        PagingSpec<Blocklist> Paged(PagingSpec<Blocklist> pagingSpec);
        void Block(RemoteWork remoteWork, string message, string source);
        void Delete(int id);
        void Delete(List<int> ids);
    }

    public class BlocklistService : IBlocklistService,
                                    IExecute<ClearBlocklistCommand>,
                                    IHandle<DownloadFailedEvent>,
                                    IHandleAsync<SeriesDeletedEvent>
    {
        private readonly IBlocklistRepository _blocklistRepository;
        private readonly List<IBlocklistForProtocol> _protocolBlocklists;

        public BlocklistService(IBlocklistRepository blocklistRepository,
                                IEnumerable<IBlocklistForProtocol> protocolBlocklists)
        {
            _blocklistRepository = blocklistRepository;
            _protocolBlocklists = protocolBlocklists.ToList();
        }

        public bool Blocklisted(int seriesId, ReleaseInfo release)
        {
            var protocol = release.DownloadProtocol == DownloadProtocol.Unknown ? DownloadProtocol.Usenet : release.DownloadProtocol;

            return GetProtocolBlocklist(protocol)?.IsBlocklisted(seriesId, release) ??
                   BlocklistMatcher.IsBlocklisted(_blocklistRepository, seriesId, release, protocol, BlocklistMatcher.IsSameRelease);
        }

        public bool BlocklistedTorrentHash(int seriesId, string hash)
        {
            return _blocklistRepository.BlocklistedByTorrentInfoHash(seriesId, hash).Any(b =>
                b.TorrentInfoHash.Equals(hash, StringComparison.InvariantCultureIgnoreCase));
        }

        public PagingSpec<Blocklist> Paged(PagingSpec<Blocklist> pagingSpec)
        {
            return _blocklistRepository.GetPaged(pagingSpec);
        }

        public void Block(RemoteWork remoteWork, string message, string source)
        {
            var blocklist = new Blocklist
                            {
                                SeriesId = remoteWork.Series.Id,
                                ChapterIds = remoteWork.Works.Select(e => e.Id).ToList(),
                                SourceTitle =  remoteWork.Release.Title,
                                Quality = remoteWork.ParsedWorkInfo.Quality,
                                Date = DateTime.UtcNow,
                                PublishedDate = remoteWork.Release.PublishDate,
                                Size = remoteWork.Release.Size,
                                Indexer = remoteWork.Release.Indexer,
                                Protocol = remoteWork.Release.DownloadProtocol,
                                Message = message,
                                Source = source,
                                Languages = remoteWork.ParsedWorkInfo.Languages
                            };

            GetProtocolBlocklist(blocklist.Protocol)?.Enrich(blocklist, remoteWork.Release);

            _blocklistRepository.Insert(blocklist);
        }

        public void Delete(int id)
        {
            _blocklistRepository.Delete(id);
        }

        public void Delete(List<int> ids)
        {
            _blocklistRepository.DeleteMany(ids);
        }

        private IBlocklistForProtocol GetProtocolBlocklist(DownloadProtocol protocol)
        {
            return _protocolBlocklists.FirstOrDefault(b => b.Protocol == protocol);
        }

        public void Execute(ClearBlocklistCommand message)
        {
            _blocklistRepository.Purge();
        }

        public void Handle(DownloadFailedEvent message)
        {
            var blocklist = new Blocklist
            {
                SeriesId = message.SeriesId,
                ChapterIds = message.ChapterIds,
                SourceTitle = message.SourceTitle,
                Quality = message.Quality,
                Date = DateTime.UtcNow,
                PublishedDate = DateTime.Parse(message.Data.GetValueOrDefault("publishedDate")),
                Size = long.Parse(message.Data.GetValueOrDefault("size", "0")),
                Indexer = message.Data.GetValueOrDefault("indexer"),
                Protocol = DownloadProtocol.TryParse(message.Data.GetValueOrDefault("protocol"), out var protocol) ? protocol : DownloadProtocol.Unknown,
                Message = message.Message,
                Source = message.Source,
                Languages = message.Languages,
                TorrentInfoHash = message.TrackedDownload?.Protocol == DownloadProtocol.Torrent
                    ? message.TrackedDownload.DownloadItem.DownloadId
                    : message.Data.GetValueOrDefault("torrentInfoHash", null)
            };

            if (Enum.TryParse(message.Data.GetValueOrDefault("indexerFlags"), true, out IndexerFlags flags))
            {
                blocklist.IndexerFlags = flags;
            }

            if (Enum.TryParse(message.Data.GetValueOrDefault("releaseType"), true, out ReleaseType releaseType))
            {
                blocklist.ReleaseType = releaseType;
            }

            _blocklistRepository.Insert(blocklist);
        }

        public void HandleAsync(SeriesDeletedEvent message)
        {
            _blocklistRepository.DeleteForSeriesIds(message.Series.Select(m => m.Id).ToList());
        }
    }
}
