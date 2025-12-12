using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Settings;

public class NamingSettingsResource : RestResource
{
    public bool RenameEpisodes { get; set; }
    public bool ReplaceIllegalCharacters { get; set; }
    public int ColonReplacementFormat { get; set; }
    public string? CustomColonReplacementFormat { get; set; }
    public int MultiEpisodeStyle { get; set; }
    public string? HierarchicalEpisodeFormat { get; set; }
    public string? ChronologicalEpisodeFormat { get; set; }
    public string? SequentialEpisodeFormat { get; set; }
    public string? SeriesFolderFormat { get; set; }
    public string? VolumeFolderFormat { get; set; }
    public string? SpecialsFolderFormat { get; set; }
}
