using Ocularr.Http.REST;

namespace Ocularr.Api.V1.Settings;

public class NamingSettingsResource : RestResource
{
    public bool RenameChapters { get; set; }
    public bool ReplaceIllegalCharacters { get; set; }
    public int ColonReplacementFormat { get; set; }
    public string? CustomColonReplacementFormat { get; set; }
    public int MultiChapterStyle { get; set; }
    public string? HierarchicalChapterFormat { get; set; }
    public string? ChronologicalChapterFormat { get; set; }
    public string? SequentialChapterFormat { get; set; }
    public string? SeriesFolderFormat { get; set; }
    public string? EditionFolderFormat { get; set; }
    public string? VolumeFolderFormat { get; set; }
    public string? SpecialsFolderFormat { get; set; }
}
