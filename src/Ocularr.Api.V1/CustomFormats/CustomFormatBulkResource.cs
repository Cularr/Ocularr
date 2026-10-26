namespace Ocularr.Api.V1.CustomFormats;

public class CustomFormatBulkResource
{
    public HashSet<int> Ids { get; set; } = [];
    public bool? IncludeCustomFormatWhenRenaming { get; set; }
}
