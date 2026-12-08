using NzbDrone.Core.Works;

namespace Ocularr.Api.V1.Series;

public class CollectionResource
{
    public int Id { get; set; }
    public WorkKind Kind { get; set; }
    public string? Language { get; set; }
    public string? Medium { get; set; }
    public string? Format { get; set; }
    public string? EditionName { get; set; }
    public bool Synthetic { get; set; }
    public bool Monitored { get; set; }
    public List<int> WorkIds { get; set; } = [];
}

public static class CollectionResourceMapper
{
    public static CollectionResource ToResource(this WorkCollection model, IEnumerable<WorkCollectionMember> members)
    {
        return new CollectionResource
        {
            Id = model.Id,
            Kind = model.Kind,
            Language = model.Language,
            Medium = model.Medium,
            Format = model.Format,
            EditionName = model.EditionName,
            Synthetic = model.Synthetic,
            Monitored = model.Monitored,
            WorkIds = members.Where(m => m.CollectionId == model.Id).OrderBy(m => m.Position).Select(m => m.WorkId).ToList()
        };
    }
}
