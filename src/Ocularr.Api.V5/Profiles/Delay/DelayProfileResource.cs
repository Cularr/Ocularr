using NzbDrone.Core.Indexers;
using NzbDrone.Core.Profiles.Delay;
using Ocularr.Http.REST;

namespace Ocularr.Api.V5.Profiles.Delay;

public class DelayProfileResource : RestResource
{
    public bool? EnableUsenet { get; set; }
    public bool? EnableTorrent { get; set; }
    public DownloadProtocol? PreferredProtocol { get; set; }
    public int? UsenetDelay { get; set; }
    public int? TorrentDelay { get; set; }
    public bool BypassIfHighestQuality { get; set; }
    public bool BypassIfAboveCustomFormatScore { get; set; }
    public int MinimumCustomFormatScore { get; set; }
    public int Order { get; set; }
    public HashSet<int> Tags { get; set; } = [];
    public List<DelayProfileProtocolItemResource> Items { get; set; } = [];
}

public class DelayProfileProtocolItemResource
{
    public DownloadProtocol Protocol { get; set; }
    public bool Allowed { get; set; }
    public int Delay { get; set; }
}

public static class DelayProfileResourceMapper
{
    public static DelayProfileResource ToResource(this DelayProfile model)
    {
        return new DelayProfileResource
        {
            Id = model.Id,
            EnableUsenet = model.EnableUsenet,
            EnableTorrent = model.EnableTorrent,
            PreferredProtocol = model.PreferredProtocol,
            UsenetDelay = model.UsenetDelay,
            TorrentDelay = model.TorrentDelay,
            BypassIfHighestQuality = model.BypassIfHighestQuality,
            BypassIfAboveCustomFormatScore = model.BypassIfAboveCustomFormatScore,
            MinimumCustomFormatScore = model.MinimumCustomFormatScore,
            Order = model.Order,
            Tags = new HashSet<int>(model.Tags),
            Items = model.Items.Select(i => new DelayProfileProtocolItemResource { Protocol = i.Protocol, Allowed = i.Allowed, Delay = i.Delay }).ToList()
        };
    }

    public static DelayProfile ToModel(this DelayProfileResource resource, DelayProfile? existing = null, IEnumerable<DownloadProtocol>? registeredProtocols = null)
    {
        var model = new DelayProfile
        {
            Id = resource.Id,
            BypassIfHighestQuality = resource.BypassIfHighestQuality,
            BypassIfAboveCustomFormatScore = resource.BypassIfAboveCustomFormatScore,
            MinimumCustomFormatScore = resource.MinimumCustomFormatScore,
            Order = resource.Order,
            Tags = new HashSet<int>(resource.Tags)
        };

        if (resource.Items is { Count: > 0 })
        {
            model.Items = resource.Items.Select(i => new DelayProfileProtocolItem { Protocol = i.Protocol, Allowed = i.Allowed, Delay = i.Delay }).ToList();
        }
        else if (existing != null)
        {
            model.Items = existing.Items.Select(i => new DelayProfileProtocolItem { Protocol = i.Protocol, Allowed = i.Allowed, Delay = i.Delay }).ToList();
        }
        else
        {
            model.Items.ForEach(i => i.Allowed = false);
        }

        if (resource.EnableUsenet is { } enableUsenet)
        {
            model.EnableUsenet = enableUsenet;
        }

        if (resource.EnableTorrent is { } enableTorrent)
        {
            model.EnableTorrent = enableTorrent;
        }

        if (resource.UsenetDelay is { } usenetDelay)
        {
            model.UsenetDelay = usenetDelay;
        }

        if (resource.TorrentDelay is { } torrentDelay)
        {
            model.TorrentDelay = torrentDelay;
        }

        if (resource.PreferredProtocol is { } preferredProtocol)
        {
            PreferBuiltInProtocol(model, preferredProtocol);
        }

        if (existing == null && registeredProtocols != null)
        {
            model.Items.AddRange(registeredProtocols.Where(p => !model.HasProtocol(p)).Select(p => new DelayProfileProtocolItem { Protocol = p }));
        }

        return model;
    }

    private static void PreferBuiltInProtocol(DelayProfile model, DownloadProtocol preferred)
    {
        var other = preferred == DownloadProtocol.Usenet ? DownloadProtocol.Torrent : preferred == DownloadProtocol.Torrent ? DownloadProtocol.Usenet : DownloadProtocol.Unknown;
        var preferredIndex = model.Items.FindIndex(i => i.Protocol == preferred);
        var otherIndex = model.Items.FindIndex(i => i.Protocol == other);

        if (other == DownloadProtocol.Unknown || preferredIndex < 0 || otherIndex < 0 || preferredIndex < otherIndex)
        {
            return;
        }

        (model.Items[preferredIndex], model.Items[otherIndex]) = (model.Items[otherIndex], model.Items[preferredIndex]);
    }

    public static List<DelayProfileResource> ToResource(this IEnumerable<DelayProfile> models)
    {
        return models.Select(m => m.ToResource()).ToList();
    }
}
