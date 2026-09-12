using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Indexers;

namespace NzbDrone.Core.Profiles.Delay
{
    public class DelayProfile : ModelBase
    {
        public List<DelayProfileProtocolItem> Items { get; set; }
        public int Order { get; set; }
        public bool BypassIfHighestQuality { get; set; }
        public bool BypassIfAboveCustomFormatScore { get; set; }
        public int MinimumCustomFormatScore { get; set; }
        public HashSet<int> Tags { get; set; }

        public DelayProfile()
        {
            Tags = new HashSet<int>();
            Items = new List<DelayProfileProtocolItem>
            {
                new DelayProfileProtocolItem { Protocol = DownloadProtocol.Usenet, Allowed = true },
                new DelayProfileProtocolItem { Protocol = DownloadProtocol.Torrent, Allowed = true }
            };
        }

        public bool EnableUsenet
        {
            get => IsAllowedProtocol(DownloadProtocol.Usenet);
            set => GetOrAddItem(DownloadProtocol.Usenet).Allowed = value;
        }

        public bool EnableTorrent
        {
            get => IsAllowedProtocol(DownloadProtocol.Torrent);
            set => GetOrAddItem(DownloadProtocol.Torrent).Allowed = value;
        }

        public int UsenetDelay
        {
            get => GetProtocolDelay(DownloadProtocol.Usenet);
            set => GetOrAddItem(DownloadProtocol.Usenet).Delay = value;
        }

        public int TorrentDelay
        {
            get => GetProtocolDelay(DownloadProtocol.Torrent);
            set => GetOrAddItem(DownloadProtocol.Torrent).Delay = value;
        }

        public DownloadProtocol PreferredProtocol
        {
            get => Items.FirstOrDefault()?.Protocol ?? DownloadProtocol.Usenet;
            set
            {
                var item = GetOrAddItem(value);
                Items.Remove(item);
                Items.Insert(0, item);
            }
        }

        public bool IsAllowedProtocol(DownloadProtocol protocol)
        {
            return GetItem(protocol)?.Allowed ?? false;
        }

        public int GetProtocolDelay(DownloadProtocol protocol)
        {
            return GetItem(protocol)?.Delay ?? 0;
        }

        public int GetProtocolRank(DownloadProtocol protocol)
        {
            var index = Items.FindIndex(i => i.Protocol == protocol);

            return index < 0 ? int.MaxValue : index;
        }

        public bool HasProtocol(DownloadProtocol protocol)
        {
            return GetItem(protocol) != null;
        }

        private DelayProfileProtocolItem GetItem(DownloadProtocol protocol)
        {
            return Items.FirstOrDefault(i => i.Protocol == protocol);
        }

        private DelayProfileProtocolItem GetOrAddItem(DownloadProtocol protocol)
        {
            var item = GetItem(protocol);

            if (item == null)
            {
                item = new DelayProfileProtocolItem { Protocol = protocol };
                Items.Add(item);
            }

            return item;
        }
    }
}
