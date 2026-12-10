namespace Ocularr.Api.V1.WorkFiles;

public class WorkFileEditionResource
{
    public required List<int> WorkFileIds { get; set; }
    public int CollectionId { get; set; }
}
