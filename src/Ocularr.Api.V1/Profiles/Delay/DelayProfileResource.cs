using NzbDrone.Core.Indexers;
using NzbDrone.Core.Profiles.Delay;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.Profiles.Delay;

public class DelayProfileResource : RestResource
{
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
    public string Name { get; set; } = string.Empty;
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
            BypassIfHighestQuality = model.BypassIfHighestQuality,
            BypassIfAboveCustomFormatScore = model.BypassIfAboveCustomFormatScore,
            MinimumCustomFormatScore = model.MinimumCustomFormatScore,
            Order = model.Order,
            Tags = new HashSet<int>(model.Tags),
            Items = model.Items.Select(i => new DelayProfileProtocolItemResource { Protocol = i.Protocol, Name = i.Protocol.Name, Allowed = i.Allowed, Delay = i.Delay }).ToList()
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

        if (existing == null && registeredProtocols != null)
        {
            model.Items.AddRange(registeredProtocols.Where(p => !model.HasProtocol(p)).Select(p => new DelayProfileProtocolItem { Protocol = p }));
        }

        return model;
    }

    public static List<DelayProfileResource> ToResource(this IEnumerable<DelayProfile> models)
    {
        return models.Select(m => m.ToResource()).ToList();
    }
}
